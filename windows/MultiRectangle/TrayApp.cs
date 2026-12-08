// The tray icon, its menu, the keyboard shortcuts and the settings file.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MultiRectangle
{
    class TrayApp : ApplicationContext
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunValue = "Multi Rectangle";
        const string HelpUrl = "https://github.com/kompheak7711/multi-rectangle/tree/claude/epic-archimedes-a49lma/windows#readme";

        public static readonly string SettingsDir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Multi Rectangle");
        public static readonly string SettingsPath = Path.Combine(SettingsDir, "settings.ini");

        readonly NotifyIcon icon;
        readonly ContextMenuStrip menu;
        readonly HotkeyWindow hotkeys;
        readonly WindowMover mover = new WindowMover();
        readonly System.Windows.Forms.Timer settingsWatch = new System.Windows.Forms.Timer { Interval = 1000 };
        readonly Native.WinEventProc foregroundProc; // kept here so it isn't garbage collected
        readonly IntPtr foregroundHook;
        readonly SynchronizationContext ui;

        Settings settings;
        List<string> problems = new List<string>();
        DateTime settingsTime;
        IntPtr lastTarget; // the last app window that had focus, for clicks in the menu

        public TrayApp(EventWaitHandle showSignal)
        {
            menu = new ContextMenuStrip();
            ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

            icon = new NotifyIcon
            {
                Icon = LoadIcon(),
                Text = "Multi Rectangle",
                ContextMenuStrip = menu,
                Visible = true,
            };
            // Show the menu on a left click too.
            icon.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                    typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic)
                        ?.Invoke(icon, null);
            };

            mover.Refused += message => Notify(message, ToolTipIcon.Warning);

            hotkeys = new HotkeyWindow(OnHotkey);

            foregroundProc = (hook, evt, hwnd, idObject, idChild, thread, time) =>
            {
                IntPtr top = WindowMover.TopLevel(hwnd);
                if (mover.IsMovable(top))
                    lastTarget = top;
            };
            foregroundHook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND,
                IntPtr.Zero, foregroundProc, 0, 0, Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS);
            IntPtr fg = WindowMover.TopLevel(Native.GetForegroundWindow());
            if (mover.IsMovable(fg))
                lastTarget = fg;

            bool firstRun = !File.Exists(SettingsPath);
            LoadSettings();

            settingsWatch.Tick += (s, e) =>
            {
                if (File.Exists(SettingsPath) && File.GetLastWriteTimeUtc(SettingsPath) != settingsTime)
                    LoadSettings(announce: true);
            };
            settingsWatch.Start();

            // A second copy that starts tells this one to say hello instead.
            ThreadPool.RegisterWaitForSingleObject(showSignal, (state, timedOut) =>
                ui.Post(_ => Notify("Multi Rectangle is already running. Click its icon in the corner of the taskbar for the menu."), null),
                null, Timeout.Infinite, false);

            if (firstRun)
                Notify("Multi Rectangle is running. Click a window and press Ctrl+Alt+1 to put it in the first fifth. " +
                    "Click this icon in the corner of the taskbar for all layouts.");
            else if (problems.Count > 0)
                Notify(ProblemSummary(), ToolTipIcon.Warning);
        }

        static Icon LoadIcon()
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MultiRectangle.ico"))
                return s != null ? new Icon(s, SystemInformation.SmallIconSize) : SystemIcons.Application;
        }

        // Settings

        void LoadSettings(bool announce = false)
        {
            string text = null;
            try
            {
                if (!File.Exists(SettingsPath))
                {
                    Directory.CreateDirectory(SettingsDir);
                    File.WriteAllText(SettingsPath, Settings.DefaultFileText());
                }
                text = File.ReadAllText(SettingsPath);
                settingsTime = File.GetLastWriteTimeUtc(SettingsPath);
            }
            catch (IOException) when (announce)
            {
                return; // the editor is still saving; try again on the next tick
            }
            catch (Exception e)
            {
                settings = Settings.Defaults();
                settings.Problems.Add($"Couldn't read {SettingsPath}: {e.Message}. Using the default shortcuts.");
            }
            if (text != null)
                settings = Settings.Parse(text);

            mover.Gap = settings.Gap;
            problems = new List<string>(settings.Problems);
            problems.AddRange(hotkeys.RegisterAll(settings));
            BuildMenu();

            if (announce)
                Notify(problems.Count == 0 ? "Settings reloaded." : ProblemSummary(),
                    problems.Count == 0 ? ToolTipIcon.Info : ToolTipIcon.Warning);
        }

        string ProblemSummary()
        {
            string first = problems[0];
            return problems.Count == 1
                ? first
                : $"{first}\n…and {problems.Count - 1} more. See \"Problems\" in the menu.";
        }

        void OnHotkey(WindowAction action)
        {
            mover.Run(action, Native.GetForegroundWindow());
        }

        // Menu

        void BuildMenu()
        {
            menu.Items.Clear();
            menu.Items.Add(new ToolStripMenuItem("Multi Rectangle") { Enabled = false });
            menu.Items.Add(new ToolStripSeparator());

            foreach (string group in Actions.Groups)
            {
                var sub = new ToolStripMenuItem(group);
                foreach (var action in Actions.All.Where(a => a.Group == group))
                {
                    var keys = settings.KeysFor(action);
                    var item = new ToolStripMenuItem(action.Name)
                    {
                        ShortcutKeyDisplayString = keys.Count > 0 ? keys[0].ToString() : "",
                    };
                    var a = action;
                    item.Click += (s, e) =>
                    {
                        if (lastTarget == IntPtr.Zero || !Native.IsWindow(lastTarget))
                        {
                            Notify("Click the window you want to move first, then choose a layout here.");
                            return;
                        }
                        mover.Run(a, lastTarget);
                        Native.SetForegroundWindow(lastTarget);
                    };
                    sub.DropDownItems.Add(item);
                }
                menu.Items.Add(sub);
            }

            menu.Items.Add(new ToolStripSeparator());
            if (problems.Count > 0)
            {
                var p = new ToolStripMenuItem($"Problems ({problems.Count})…");
                p.Click += (s, e) => MessageBox.Show(string.Join("\n\n", problems), "Multi Rectangle",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                menu.Items.Add(p);
            }

            var edit = new ToolStripMenuItem("Change shortcuts…");
            edit.Click += (s, e) => Process.Start("notepad.exe", $"\"{SettingsPath}\"");
            menu.Items.Add(edit);

            var reload = new ToolStripMenuItem("Reload settings");
            reload.Click += (s, e) => LoadSettings(announce: true);
            menu.Items.Add(reload);

            var startup = new ToolStripMenuItem("Start with Windows") { Checked = StartsWithWindows() };
            startup.Click += (s, e) =>
            {
                SetStartsWithWindows(!startup.Checked);
                startup.Checked = StartsWithWindows();
            };
            menu.Items.Add(startup);

            var help = new ToolStripMenuItem("Help");
            help.Click += (s, e) => Process.Start(new ProcessStartInfo(HelpUrl) { UseShellExecute = true });
            menu.Items.Add(help);

            menu.Items.Add(new ToolStripSeparator());
            var quit = new ToolStripMenuItem("Quit Multi Rectangle");
            quit.Click += (s, e) => ExitThread();
            menu.Items.Add(quit);
        }

        static bool StartsWithWindows()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                return key?.GetValue(RunValue) is string;
        }

        static void SetStartsWithWindows(bool on)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on)
                    key.SetValue(RunValue, $"\"{Application.ExecutablePath}\"");
                else
                    key.DeleteValue(RunValue, false);
            }
        }

        void Notify(string text, ToolTipIcon kind = ToolTipIcon.Info)
        {
            icon.ShowBalloonTip(8000, "Multi Rectangle", text, kind);
        }

        protected override void ExitThreadCore()
        {
            settingsWatch.Stop();
            if (foregroundHook != IntPtr.Zero)
                Native.UnhookWinEvent(foregroundHook);
            hotkeys.Dispose();
            icon.Visible = false;
            icon.Dispose();
            base.ExitThreadCore();
        }
    }

    // A hidden window that receives the keyboard shortcuts.
    class HotkeyWindow : NativeWindow, IDisposable
    {
        readonly Action<WindowAction> onHotkey;
        readonly Dictionary<int, WindowAction> byId = new Dictionary<int, WindowAction>();
        int nextId = 1;

        public HotkeyWindow(Action<WindowAction> onHotkey)
        {
            this.onHotkey = onHotkey;
            CreateHandle(new CreateParams { Caption = "Multi Rectangle hotkeys" });
        }

        // Registers every shortcut and returns a message for each one that
        // another app (or Windows) already uses.
        public List<string> RegisterAll(Settings settings)
        {
            UnregisterAll();
            var failed = new List<string>();
            foreach (var action in Actions.All)
            {
                foreach (var sc in settings.KeysFor(action))
                {
                    int id = nextId++;
                    if (Native.RegisterHotKey(Handle, id, (uint)sc.Mods | Native.MOD_NOREPEAT, sc.Key))
                        byId[id] = action;
                    else
                        failed.Add($"{sc} ({action.Name}) is already used by another app or by Windows. " +
                            "Pick other keys under \"Change shortcuts…\".");
                }
            }
            return failed;
        }

        void UnregisterAll()
        {
            foreach (int id in byId.Keys)
                Native.UnregisterHotKey(Handle, id);
            byId.Clear();
            nextId = 1;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY && byId.TryGetValue(m.WParam.ToInt32(), out var action))
            {
                try
                {
                    onHotkey(action);
                }
                catch (Exception e)
                {
                    Trace.WriteLine($"Multi Rectangle: {action.Name} failed: {e}");
                }
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            UnregisterAll();
            DestroyHandle();
        }
    }
}
