# Multi Rectangle for Ubuntu (GNOME)

A GNOME Shell extension that brings Multi Rectangle's layouts to Ubuntu:
halves, corners, thirds, fourths, **fifths**, sixths, **sixths vertical**
(six full-height columns) and **twelfths wide** (6 x 2), with keyboard
shortcuts you can change.

It is made for a super-ultrawide screen. On a 5120 x 1440 monitor each fifth is
exactly 1024 px wide and the six vertical sixths are 853, 853, 854, 853, 853
and 854 px, so the columns tile the screen with no gaps or overlaps.

It works on Ubuntu 24.04 and newer (GNOME Shell 45 to 50). Ubuntu 22.04 uses
GNOME 42, which needs an older kind of extension, so it is not supported here.

## Install

You only need to do this once. Open the **Terminal** app (press Ctrl+Alt+T)
and paste these lines one at a time, pressing Enter after each.

1. Check your GNOME version. It should say 45 or higher.

   ```bash
   gnome-shell --version
   ```

2. Install git, which downloads the code.

   ```bash
   sudo apt install -y git
   ```

3. Download Multi Rectangle into a folder called `Development`.

   ```bash
   mkdir -p ~/Development && cd ~/Development
   git clone https://github.com/kompheak7711/multi-rectangle.git Multi-Rectangle
   cd Multi-Rectangle/gnome-extension
   ```

4. Install the extension.

   ```bash
   bash install.sh
   ```

5. Log out and log back in. GNOME only notices a new extension after that.

6. Turn it on.

   ```bash
   gnome-extensions enable multi-rectangle@kompheak7711.github.com
   ```

Try it: click any window and press **Ctrl+Alt+1**. The window should fill the
first fifth of the screen. Press Ctrl+Alt+1 again and it moves to the next
fifth.

## Shortcuts

| Layout | Keys |
| --- | --- |
| Left / Right / Top / Bottom Half | Ctrl+Alt+Arrow keys |
| Top Left, Top Right, Bottom Left, Bottom Right | Ctrl+Alt+U, I, J, K |
| First / Center / Last Third | Ctrl+Alt+D, F, G |
| First / Center / Last Two Thirds | Ctrl+Alt+E, R, Y |
| First to Last Fifth | Ctrl+Alt+1, 2, 3, 4, 5 |
| First to Last Sixth Vertical | Ctrl+Alt+Shift+1, 2, 3, 4, 5, 6 |
| Maximize | Ctrl+Alt+Enter |
| Maximize Height | Ctrl+Alt+Shift+Up |
| Make Larger / Smaller | Ctrl+Alt+= and Ctrl+Alt+- |
| Center | Ctrl+Alt+C |
| Restore (back to the size before) | Ctrl+Alt+Backspace |
| Next / Previous Display | Ctrl+Alt+Super+Right / Left |

Fourths, the 3 x 2 Sixths, Center Half and Twelfths Wide have no keys yet. Add
them in Preferences.

Repeated presses work like on the Mac:

- Left Half or Right Half again: 1/2, then 2/3, then 1/3 of the screen.
- First Fifth again: moves one column to the right each time and wraps around.
  Last Fifth moves to the left. The middle three stay put.
- First Sixth Vertical and Last Sixth Vertical cycle the same way.
- Top First Twelfth cycles forward through all twelve. Bottom Last Twelfth
  cycles backward.

Differences from the Mac version:

- Last Two Thirds is **Ctrl+Alt+Y**, because Ctrl+Alt+T opens the Terminal on
  Ubuntu.
- Restore is Ctrl+Alt+**Backspace**, because Ctrl+Alt+Delete logs you out.
- Ubuntu uses Ctrl+Alt+Left and Right to switch workspaces. While Multi
  Rectangle is on, it takes those keys for halves, and gives them back when you
  turn it off. Super+Page Up and Super+Page Down still switch workspaces. You
  can turn this off in Preferences, under General.

## Change shortcuts and the gap between windows

```bash
gnome-extensions prefs multi-rectangle@kompheak7711.github.com
```

Or install the **Extension Manager** app from App Center, find Multi Rectangle
and click the gear. Click any row, then press the new keys. Backspace removes
a shortcut, Esc cancels.

## Update to a newer version

```bash
cd ~/Development/Multi-Rectangle
git pull
cd gnome-extension
bash install.sh
```

Then log out and back in.

## Turn off or remove

```bash
gnome-extensions disable multi-rectangle@kompheak7711.github.com
rm -rf ~/.local/share/gnome-shell/extensions/multi-rectangle@kompheak7711.github.com
```

## If something doesn't work

- `gnome-extensions info multi-rectangle@kompheak7711.github.com` shows whether
  it's enabled, and its error if it has one.
- `journalctl --user -b | grep -i "multi rectangle"` shows its messages.

## For developers

The layouts live in `actions.js`, the math in `layout.js` and the window moving
in `extension.js`. After changing `actions.js`, regenerate the settings schema
and run the tests (needs Node.js):

```bash
node tools/gen-schema.mjs
npm test
```
