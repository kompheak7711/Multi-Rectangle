// Moves windows. The Windows counterpart of _run() in the GNOME extension.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace MultiRectangle
{
    class WindowMover
    {
        const int ResizeStep = 30;

        readonly Dictionary<IntPtr, LastMove> lastMove = new Dictionary<IntPtr, LastMove>();
        readonly Dictionary<IntPtr, Rect> restoreRects = new Dictionary<IntPtr, Rect>(); // before our first move
        readonly int ownPid = Process.GetCurrentProcess().Id;

        public int Gap;

        // Set when Windows refused to move a window, so the tray can say why.
        public event Action<string> Refused;

        static readonly HashSet<string> ShellClasses = new HashSet<string>
        {
            "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd",
            "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland",
            "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow",
        };

        // Whether this is a normal app window we should move.
        public bool IsMovable(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero || !Native.IsWindow(hWnd) || !Native.IsWindowVisible(hWnd))
                return false;
            if (hWnd == Native.GetShellWindow() || hWnd == Native.GetDesktopWindow())
                return false;
            Native.GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == ownPid)
                return false;
            if (ShellClasses.Contains(Native.ClassName(hWnd)))
                return false;
            long style = Native.GetWindowLong(hWnd, Native.GWL_STYLE);
            if ((style & Native.WS_CHILD) != 0)
                return false;
            if (Native.IsCloaked(hWnd))
                return false;
            return true;
        }

        // The window an action applies to: the top-level window that has focus.
        public static IntPtr TopLevel(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero)
                return hWnd;
            IntPtr root = Native.GetAncestor(hWnd, Native.GA_ROOT);
            return root == IntPtr.Zero ? hWnd : root;
        }

        public void Run(WindowAction action, IntPtr hWnd)
        {
            hWnd = TopLevel(hWnd);
            if (!IsMovable(hWnd))
                return;
            Forget();

            if (Native.IsIconic(hWnd))
                return; // minimized: nothing on screen to move

            Rect current = Native.VisibleRect(hWnd);
            IntPtr monitor = Native.MonitorFromWindow(hWnd, Native.MONITOR_DEFAULTTONEAREST);
            Rect area = Native.MonitorInfo(monitor).rcWork.ToRect();

            if (action.Special == "restore")
            {
                if (restoreRects.TryGetValue(hWnd, out Rect rect))
                {
                    restoreRects.Remove(hWnd);
                    lastMove.Remove(hWnd);
                    Apply(hWnd, rect);
                }
                return;
            }

            if (action.Special == "next-display" || action.Special == "previous-display")
            {
                var areas = WorkAreas();
                if (areas.Count < 2)
                    return;
                int here = areas.FindIndex(a => a.Equals(area));
                if (here < 0)
                    here = 0;
                int step = action.Special == "next-display" ? 1 : -1;
                Rect to = areas[(here + step + areas.Count) % areas.Count];
                Remember(hWnd, current);
                lastMove.Remove(hWnd);
                Apply(hWnd, Layout.MoveToArea(area, to, current));
                return;
            }

            Rect target;
            int index = 0;
            switch (action.Special)
            {
                case "almost-maximize": target = Layout.AlmostMaximizeRect(area, Gap); break;
                case "maximize-height": target = Layout.MaximizeHeightRect(area, current, Gap); break;
                case "larger": target = Layout.ResizeRect(area, current, ResizeStep); break;
                case "smaller": target = Layout.ResizeRect(area, current, -ResizeStep); break;
                case "center": target = Layout.CenterRect(area, current); break;
                default:
                    lastMove.TryGetValue(hWnd, out LastMove last);
                    index = Layout.NextCycleIndex(action, last, current);
                    target = Layout.ActionRect(action, area, index, Gap);
                    break;
            }

            Remember(hWnd, current);
            lastMove[hWnd] = new LastMove { ActionId = action.Id, Index = index, Rect = target };
            Apply(hWnd, target);
        }

        // Keep the window's first position, for Restore.
        void Remember(IntPtr hWnd, Rect current)
        {
            if (!restoreRects.ContainsKey(hWnd) && !lastMove.ContainsKey(hWnd))
                restoreRects[hWnd] = current;
        }

        // Drop windows that have closed.
        void Forget()
        {
            foreach (var h in lastMove.Keys.Where(h => !Native.IsWindow(h)).ToList())
                lastMove.Remove(h);
            foreach (var h in restoreRects.Keys.Where(h => !Native.IsWindow(h)).ToList())
                restoreRects.Remove(h);
        }

        // Every screen's work area (the screen minus the taskbar), left to right.
        static List<Rect> WorkAreas()
        {
            var list = new List<Rect>();
            Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr m, IntPtr dc, ref Native.RECT r, IntPtr d) =>
            {
                list.Add(Native.MonitorInfo(m).rcWork.ToRect());
                return true;
            }, IntPtr.Zero);
            return list.OrderBy(a => a.X).ThenBy(a => a.Y).ToList();
        }

        // Put the window's visible edges on `target`.
        void Apply(IntPtr hWnd, Rect target)
        {
            if (Native.IsZoomed(hWnd))
                Native.ShowWindow(hWnd, Native.SW_RESTORE);

            // Moving to a screen with different scaling can make the app resize
            // itself, and the invisible border can change size with it, so
            // check and set it a second time if needed.
            for (int attempt = 0; attempt < 2; attempt++)
            {
                Native.GetWindowRect(hWnd, out Native.RECT outer);
                Rect visible = Native.VisibleRect(hWnd);
                int left = visible.X - outer.Left, top = visible.Y - outer.Top;
                int right = outer.Right - visible.Right, bottom = outer.Bottom - visible.Bottom;

                bool ok = Native.SetWindowPos(hWnd, IntPtr.Zero,
                    target.X - left, target.Y - top,
                    target.Width + left + right, target.Height + top + bottom,
                    Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER);
                if (!ok)
                {
                    int err = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                    if (err == 5) // access denied
                        Refused?.Invoke("Windows didn't let Multi Rectangle move that window, because the app is running as administrator. " +
                            "Run Multi Rectangle as administrator too if you need to move it.");
                    return;
                }
                if (Layout.RoughlyEqual(Native.VisibleRect(hWnd), target, 1, 1))
                    return;
            }
        }
    }
}
