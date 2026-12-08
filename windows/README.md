# Multi Rectangle for Windows

A small tray app that brings Multi Rectangle's layouts to Windows 10 and 11:
halves, corners, thirds, fourths, **fifths**, sixths, **sixths vertical**
(six full-height columns) and **twelfths wide** (6 x 2). It has the same
keyboard shortcuts as the Mac and Ubuntu versions, and you can change them.

It is made for a super-ultrawide screen. On a 5120 x 1440 monitor each fifth is
exactly 1024 px wide and the six vertical sixths are 853, 853, 854, 853, 853
and 854 px, so the columns tile the screen with no gaps or overlaps.

Nothing else needs to be installed first. It uses .NET Framework 4.8, which
comes with Windows 10 and 11.

## Install

1. Download **[MultiRectangle-Setup.exe](https://github.com/kompheak7711/multi-rectangle/releases/download/windows-latest/MultiRectangle-Setup.exe)**.

   If your browser says the file "isn't commonly downloaded", click the **...**
   next to it and choose **Keep**, then **Keep anyway**.

2. Open the downloaded file.

   Windows will show a blue box that says **"Windows protected your PC"**. This
   happens because the app isn't signed with a paid certificate. Click
   **More info**, then **Run anyway**.

3. Leave **"Start Multi Rectangle when I sign in to Windows"** ticked, click
   **Install**, then **Finish**.

4. Multi Rectangle is now running. Its icon (six coloured columns) sits in the
   corner of the taskbar, next to the clock. On Windows 11 it may be hidden
   behind the **^** arrow. To keep it in view, drag it from there onto the
   taskbar.

Try it: click any window and press **Ctrl+Alt+1**. The window should fill the
first fifth of the screen. Press Ctrl+Alt+1 again and it moves to the next
fifth.

You don't need administrator rights. It installs just for you, in
`%LocalAppData%\Programs\Multi Rectangle`.

### Without installing

If you'd rather not install it, download
[MultiRectangle.exe](https://github.com/kompheak7711/multi-rectangle/releases/download/windows-latest/MultiRectangle.exe)
and double-click it. Put it in a folder you'll keep (not Downloads) before you
tick **Start with Windows** in its menu.

## Shortcuts

| Layout | Keys |
| --- | --- |
| Left / Right / Top / Bottom Half | Ctrl+Alt+Arrow keys |
| Top Left, Top Right, Bottom Left, Bottom Right | Ctrl+Alt+U, I, J, K |
| First / Center / Last Third | Ctrl+Alt+D, F, G |
| First / Center / Last Two Thirds | Ctrl+Alt+E, R, T |
| First to Last Fifth | Ctrl+Alt+1, 2, 3, 4, 5 |
| First to Last Sixth Vertical | Ctrl+Alt+Shift+1, 2, 3, 4, 5, 6 |
| Maximize | Ctrl+Alt+Enter |
| Maximize Height | Ctrl+Alt+Shift+Up |
| Make Larger / Smaller | Ctrl+Alt+= and Ctrl+Alt+- |
| Center | Ctrl+Alt+C |
| Restore (back to the size before) | Ctrl+Alt+Backspace |
| Next / Previous Display | Ctrl+Alt+Win+Right / Left |

Fourths, the 3 x 2 Sixths, Center Half, Almost Maximize and Twelfths Wide have
no keys yet. You can give them keys (see below), or use them from the menu.

Repeated presses work like on the Mac:

- Left Half or Right Half again: 1/2, then 2/3, then 1/3 of the screen.
- First Fifth again: moves one column to the right each time and wraps around.
  Last Fifth moves to the left. The middle three stay put.
- First Sixth Vertical and Last Sixth Vertical cycle the same way.
- Top First Twelfth cycles forward through all twelve. Bottom Last Twelfth
  cycles backward.

Differences from the other versions:

- Restore is Ctrl+Alt+**Backspace**, because Ctrl+Alt+Delete belongs to
  Windows. (Same as Ubuntu.)
- Last Two Thirds is Ctrl+Alt+**T**, like the Mac. Windows doesn't use those
  keys. (Ubuntu uses Y, because T opens the Terminal there.)
- None of the default shortcuts replace Windows' own. Win+Arrow keys still snap
  windows the Windows way, and Ctrl+Win+Left/Right still switch desktops.

## The tray menu

Click the icon for the menu. Every layout is there, grouped like on the Mac,
with its shortcut next to it. To use one, click the window you want to move,
then click the icon and pick the layout.

- **Change shortcuts…** opens the settings file in Notepad.
- **Reload settings** reads it again. (It also reloads by itself when you save.)
- **Start with Windows** turns starting at sign-in on or off.
- **Problems** appears only if a shortcut couldn't be set up, and says why.
- **Quit Multi Rectangle** stops it until you start it again from the Start
  menu.

## Change shortcuts and the gap between windows

Choose **Change shortcuts…** in the menu. Notepad opens a file that lists every
layout, like this:

```ini
[General]
Gap = 0

[Shortcuts]
First Fifth = Ctrl+Alt+1
Center Half =
```

- Change the keys after `=`, for example `Center Half = Ctrl+Alt+H`.
- Leave it empty for no shortcut.
- Two shortcuts for one layout: `Left Half = Ctrl+Alt+Left, Alt+Win+Left`.
- `Gap = 10` puts 10 pixels between windows and around the screen edge.

Save the file (Ctrl+S). Multi Rectangle picks up the change within a second
and shows a message. If something in the file is wrong, the message says which
line.

The file lives at `%AppData%\Multi Rectangle\settings.ini`. Uninstalling keeps
it, so your shortcuts survive a reinstall.

## If a shortcut does nothing

- **Another app already uses it.** Multi Rectangle shows a message when it
  starts, and lists the shortcut under **Problems** in the menu. Pick other
  keys, or change them in the other app.
- **Intel graphics.** Some older Intel graphics drivers use Ctrl+Alt+Arrow keys
  to rotate the screen. Turn off "hotkeys" in the Intel Graphics Command Center,
  or give the halves other keys.
- **Keyboards with an AltGr key** (German, French, Polish and others). Windows
  treats Ctrl+Alt as AltGr, so Ctrl+Alt+E might stop typing €. If that bothers
  you, change those layouts to use Win+Alt instead.
- **Apps running as administrator.** Windows doesn't let a normal app move
  them. Multi Rectangle tells you when this happens. Right-click Multi
  Rectangle in the Start menu and choose **Run as administrator** if you need
  to move those windows too.

## Update to a newer version

Download **MultiRectangle-Setup.exe** again from the link above and open it.
It closes the old version, installs the new one and starts it. Your shortcuts
are kept.

## Remove

Open **Settings > Apps > Installed apps**, find **Multi Rectangle**, click
**...** and choose **Uninstall**.

## For developers

The code is in C# for .NET Framework 4.8, with no other dependencies.

- `Actions.cs` lists the layouts (a port of the GNOME extension's
  `actions.js`; keep the two in step).
- `Layout.cs` does the math (a port of `layout.js`).
- `WindowMover.cs` moves windows. It lines up the *visible* edges of each
  window, leaving out the invisible resize border Windows 10 and 11 add, so
  columns touch exactly.
- `TrayApp.cs` has the tray icon, menu, shortcuts and settings file.
- `installer/MultiRectangle.iss` is the Inno Setup installer.

Build and test with the .NET SDK 8 or newer, on any OS:

```bash
dotnet test windows/Tests/Tests.csproj
dotnet build windows/MultiRectangle/MultiRectangle.csproj -c Release
```

The `Windows` GitHub Actions workflow runs the tests, builds the app and the
installer on Windows, and keeps them under **Artifacts** on each run's page.
Pushes to the main branch also update the `windows-latest` release that the
download links above point to.
