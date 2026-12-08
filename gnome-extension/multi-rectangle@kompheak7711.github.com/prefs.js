import Adw from 'gi://Adw';
import Gdk from 'gi://Gdk';
import Gio from 'gi://Gio';
import Gtk from 'gi://Gtk';

import {ExtensionPreferences} from 'resource:///org/gnome/Shell/Extensions/js/extensions/prefs.js';

import {ACTIONS, GROUPS} from './actions.js';

export default class MultiRectanglePreferences extends ExtensionPreferences {
    fillPreferencesWindow(window) {
        const settings = this.getSettings();
        window._settings = settings;
        window.set_default_size(640, 760);

        // General
        const general = new Adw.PreferencesPage({title: 'General', icon_name: 'preferences-system-symbolic'});
        const behavior = new Adw.PreferencesGroup({title: 'Behavior'});

        const gap = new Adw.SpinRow({
            title: 'Gap between windows',
            subtitle: 'In pixels. 0 makes the columns touch.',
            adjustment: new Gtk.Adjustment({lower: 0, upper: 100, step_increment: 1}),
        });
        settings.bind('window-gap', gap, 'value', Gio.SettingsBindFlags.DEFAULT);
        behavior.add(gap);

        const free = new Adw.SwitchRow({
            title: 'Free up keys that GNOME already uses',
            subtitle: 'For example, Ctrl+Alt+Left and Right normally switch workspaces. ' +
                'They are given back when you turn Multi Rectangle off.',
        });
        settings.bind('free-conflicting-shortcuts', free, 'active', Gio.SettingsBindFlags.DEFAULT);
        behavior.add(free);
        general.add(behavior);

        const help = new Adw.PreferencesGroup({
            title: 'Changing a shortcut',
            description: 'Open the Shortcuts page and click a row. Press the new keys, ' +
                'Backspace to remove the shortcut, or Esc to cancel.',
        });
        general.add(help);

        // Shortcuts
        const shortcuts = new Adw.PreferencesPage({title: 'Shortcuts', icon_name: 'input-keyboard-symbolic'});
        for (const groupName of GROUPS) {
            const group = new Adw.PreferencesGroup({title: groupName});
            for (const action of ACTIONS.filter(a => a.group === groupName))
                group.add(this._shortcutRow(window, settings, action));
            shortcuts.add(group);
        }

        const reset = new Adw.PreferencesGroup();
        const resetRow = new Adw.ActionRow({
            title: 'Reset all shortcuts',
            subtitle: 'Go back to the default keys.',
            activatable: true,
        });
        resetRow.add_suffix(new Gtk.Image({icon_name: 'edit-undo-symbolic'}));
        resetRow.connect('activated', () => {
            for (const action of ACTIONS)
                settings.reset(action.id);
        });
        reset.add(resetRow);
        shortcuts.add(reset);

        window.add(shortcuts);
        window.add(general);
    }

    _shortcutRow(window, settings, action) {
        const row = new Adw.ActionRow({title: action.name, activatable: true});
        const label = new Gtk.ShortcutLabel({
            disabled_text: 'Not set',
            valign: Gtk.Align.CENTER,
        });
        const update = () => {
            label.accelerator = settings.get_strv(action.id)[0] ?? '';
        };
        update();
        settings.connect(`changed::${action.id}`, update);
        row.add_suffix(label);
        row.connect('activated', () => this._capture(window, settings, action));
        return row;
    }

    // A small window that waits for a key press and saves it.
    _capture(parent, settings, action) {
        const dialog = new Adw.Window({
            modal: true,
            transient_for: parent,
            title: action.name,
            default_width: 420,
            default_height: 180,
        });
        const box = new Gtk.Box({
            orientation: Gtk.Orientation.VERTICAL,
            spacing: 12,
            margin_top: 24, margin_bottom: 24, margin_start: 24, margin_end: 24,
            valign: Gtk.Align.CENTER,
        });
        box.append(new Gtk.Label({label: `<b>${action.name}</b>`, use_markup: true}));
        box.append(new Gtk.Label({
            label: 'Press the new shortcut.\nBackspace removes it. Esc cancels.',
            justify: Gtk.Justification.CENTER,
        }));
        dialog.set_content(box);

        const keys = new Gtk.EventControllerKey();
        keys.connect('key-pressed', (_c, keyval, keycode, state) => {
            let mask = state & Gtk.accelerator_get_default_mod_mask();
            mask &= ~Gdk.ModifierType.LOCK_MASK;
            const key = Gdk.keyval_to_lower(keyval);

            if (!mask && key === Gdk.KEY_Escape) {
                dialog.close();
                return Gdk.EVENT_STOP;
            }
            if (!mask && key === Gdk.KEY_BackSpace) {
                settings.set_strv(action.id, []);
                dialog.close();
                return Gdk.EVENT_STOP;
            }
            if (isModifier(key) || !Gtk.accelerator_valid(key, mask))
                return Gdk.EVENT_STOP;

            // With Shift, GTK reports "exclam" for Shift+1. Use the unshifted
            // key, so the shortcut reads Ctrl+Alt+Shift+1.
            const base = keycode ? baseKeyval(dialog, keycode) ?? key : key;
            settings.set_strv(action.id, [Gtk.accelerator_name(base, mask)]);
            dialog.close();
            return Gdk.EVENT_STOP;
        });
        dialog.add_controller(keys);
        dialog.present();
    }
}

function isModifier(key) {
    return [
        Gdk.KEY_Control_L, Gdk.KEY_Control_R, Gdk.KEY_Shift_L, Gdk.KEY_Shift_R,
        Gdk.KEY_Alt_L, Gdk.KEY_Alt_R, Gdk.KEY_Super_L, Gdk.KEY_Super_R,
        Gdk.KEY_Meta_L, Gdk.KEY_Meta_R, Gdk.KEY_ISO_Level3_Shift,
    ].includes(key);
}

// The key's symbol with no modifiers held (level 0).
function baseKeyval(widget, keycode) {
    try {
        const [ok, , keyvals] = widget.get_display().map_keycode(keycode);
        if (ok && keyvals?.length)
            return Gdk.keyval_to_lower(keyvals[0]);
    } catch (e) {
        console.warn(`Multi Rectangle: could not look up key ${keycode}: ${e}`);
    }
    return null;
}
