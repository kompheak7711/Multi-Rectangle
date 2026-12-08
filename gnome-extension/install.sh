#!/usr/bin/env bash
# Installs Multi Rectangle for GNOME into your home folder.
# Run it from anywhere:  bash install.sh
set -euo pipefail

UUID="multi-rectangle@kompheak7711.github.com"
SRC="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/$UUID"
DEST="$HOME/.local/share/gnome-shell/extensions/$UUID"

if ! command -v gnome-shell >/dev/null; then
    echo "GNOME Shell was not found. Multi Rectangle only works on the GNOME desktop." >&2
    exit 1
fi

echo "Your GNOME Shell: $(gnome-shell --version)"
echo "Installing to $DEST"
mkdir -p "$DEST"
cp -r "$SRC"/. "$DEST"/
glib-compile-schemas "$DEST/schemas"

if gnome-extensions list 2>/dev/null | grep -qx "$UUID"; then
    gnome-extensions enable "$UUID"
    echo "Done. Multi Rectangle is on."
else
    echo
    echo "Installed. GNOME only notices a new extension after you log out and back in."
    echo "Log out, log back in, then run:"
    echo "    gnome-extensions enable $UUID"
fi
