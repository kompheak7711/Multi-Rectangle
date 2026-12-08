import GLib from 'gi://GLib';
import Gio from 'gi://Gio';
import Meta from 'gi://Meta';
import Shell from 'gi://Shell';

import * as Main from 'resource:///org/gnome/shell/ui/main.js';
import {Extension} from 'resource:///org/gnome/shell/extensions/extension.js';

import {ACTIONS} from './actions.js';
import * as Layout from './layout.js';

// GNOME's own shortcuts that may use the same keys as ours. When
// "free-conflicting-shortcuts" is on, the extension takes our keys out of
// these while it is enabled and puts them back when it is disabled.
const CONFLICT_SCHEMAS = [
    'org.gnome.desktop.wm.keybindings',
    'org.gnome.mutter.keybindings',
    'org.gnome.mutter.wayland.keybindings',
    'org.gnome.shell.keybindings',
];

const RESIZE_STEP = 30;

export default class MultiRectangleExtension extends Extension {
    enable() {
        this._settings = this.getSettings();
        this._lastMove = new Map();   // window -> {actionId, index, rect}
        this._restoreRects = new Map(); // window -> rect before our first move
        this._windowSignals = new Map();
        this._timeouts = new Set();

        this._restoreConflicts();
        this._freeConflicts();
        this._bindAll();

        this._settingsChangedId = this._settings.connect('changed', (_s, key) => {
            if (key === 'saved-conflicts' || key === 'window-gap')
                return;
            this._unbindAll();
            this._restoreConflicts();
            this._freeConflicts();
            this._bindAll();
        });
    }

    disable() {
        this._settings.disconnect(this._settingsChangedId);
        this._unbindAll();
        this._restoreConflicts();
        for (const id of this._timeouts)
            GLib.source_remove(id);
        for (const [win, id] of this._windowSignals)
            win.disconnect(id);
        this._timeouts = null;
        this._windowSignals = null;
        this._lastMove = null;
        this._restoreRects = null;
        this._settings = null;
    }

    // Keyboard shortcuts

    _bindAll() {
        for (const action of ACTIONS) {
            const result = Main.wm.addKeybinding(action.id, this._settings,
                Meta.KeyBindingFlags.NONE,
                Shell.ActionMode.NORMAL,
                () => this._run(action));
            if (result === Meta.KeyBindingAction.NONE)
                console.warn(`Multi Rectangle: could not set up the shortcut for ${action.name}`);
        }
    }

    _unbindAll() {
        for (const action of ACTIONS)
            Main.wm.removeKeybinding(action.id);
    }

    _ourAccelerators() {
        const set = new Set();
        for (const action of ACTIONS) {
            for (const accel of this._settings.get_strv(action.id))
                set.add(normalizeAccel(accel));
        }
        set.delete('');
        return set;
    }

    _freeConflicts() {
        if (!this._settings.get_boolean('free-conflicting-shortcuts'))
            return;
        const ours = this._ourAccelerators();
        const saved = {};
        const source = Gio.SettingsSchemaSource.get_default();
        for (const schemaId of CONFLICT_SCHEMAS) {
            const schema = source.lookup(schemaId, true);
            if (!schema)
                continue;
            const settings = new Gio.Settings({settings_schema: schema});
            for (const key of schema.list_keys()) {
                if (schema.get_key(key).get_value_type().dup_string() !== 'as')
                    continue;
                const value = settings.get_strv(key);
                const kept = value.filter(a => !ours.has(normalizeAccel(a)));
                if (kept.length === value.length)
                    continue;
                saved[schemaId] ??= {};
                saved[schemaId][key] = value;
                settings.set_strv(key, kept);
            }
        }
        this._settings.set_string('saved-conflicts', JSON.stringify(saved));
    }

    // Put back whatever _freeConflicts took away. This also runs on enable,
    // in case GNOME Shell stopped without disabling the extension.
    _restoreConflicts() {
        let saved = {};
        try {
            saved = JSON.parse(this._settings.get_string('saved-conflicts') || '{}');
        } catch (e) {
            console.warn(`Multi Rectangle: could not read saved shortcuts: ${e}`);
        }
        const source = Gio.SettingsSchemaSource.get_default();
        for (const [schemaId, keys] of Object.entries(saved)) {
            const schema = source.lookup(schemaId, true);
            if (!schema)
                continue;
            const settings = new Gio.Settings({settings_schema: schema});
            for (const [key, value] of Object.entries(keys)) {
                if (schema.has_key(key))
                    settings.set_strv(key, value);
            }
        }
        this._settings.set_string('saved-conflicts', '{}');
    }

    // Moving windows

    _run(action) {
        const win = global.display.get_focus_window();
        // GNOME says a maximized window can't be moved or resized, but we
        // unmaximize it first, so only check windows that aren't maximized.
        if (!win || (!isMaximized(win) && !win.allows_resize()))
            return;
        const type = win.get_window_type();
        if (type !== Meta.WindowType.NORMAL && type !== Meta.WindowType.DIALOG &&
            type !== Meta.WindowType.MODAL_DIALOG)
            return;

        const current = frameRect(win);
        const area = toRect(win.get_work_area_current_monitor());
        const gap = this._settings.get_int('window-gap');

        if (action.special === 'restore') {
            const rect = this._restoreRects.get(win);
            if (rect) {
                this._restoreRects.delete(win);
                this._lastMove.delete(win);
                this._apply(win, rect);
            }
            return;
        }

        if (action.special === 'next-display' || action.special === 'previous-display') {
            const count = global.display.get_n_monitors();
            if (count < 2)
                return;
            const step = action.special === 'next-display' ? 1 : -1;
            const target = (win.get_monitor() + step + count) % count;
            const to = toRect(win.get_work_area_for_monitor(target));
            this._remember(win, current);
            this._lastMove.delete(win);
            this._apply(win, Layout.moveToArea(area, to, current));
            return;
        }

        let rect, index = 0;
        switch (action.special) {
        case 'almost-maximize':
            rect = Layout.almostMaximizeRect(area, gap);
            break;
        case 'maximize-height':
            rect = Layout.maximizeHeightRect(area, current, gap);
            break;
        case 'larger':
            rect = Layout.resizeRect(area, current, RESIZE_STEP);
            break;
        case 'smaller':
            rect = Layout.resizeRect(area, current, -RESIZE_STEP);
            break;
        case 'center':
            rect = Layout.centerRect(area, current);
            break;
        default:
            index = Layout.nextCycleIndex(action, this._lastMove.get(win), current);
            rect = Layout.actionRect(action, area, index, gap);
        }

        this._remember(win, current);
        this._lastMove.set(win, {actionId: action.id, index, rect});
        this._apply(win, rect);
    }

    // Keep the window's first position, for Restore, and forget it when the
    // window closes.
    _remember(win, current) {
        if (!this._restoreRects.has(win) && !this._lastMove.has(win))
            this._restoreRects.set(win, current);
        if (!this._windowSignals.has(win)) {
            const id = win.connect('unmanaged', () => {
                this._windowSignals.delete(win);
                this._lastMove.delete(win);
                this._restoreRects.delete(win);
            });
            this._windowSignals.set(win, id);
        }
    }

    _apply(win, rect) {
        if (win.is_fullscreen())
            win.unmake_fullscreen();
        const wasMaximized = unmaximize(win);
        const move = () => {
            win.move_frame(true, rect.x, rect.y);
            win.move_resize_frame(true, rect.x, rect.y, rect.width, rect.height);
        };
        move();
        if (wasMaximized) {
            // The unmaximize animation can put the old size back, so set it
            // again once GNOME has finished with the window.
            const id = GLib.timeout_add(GLib.PRIORITY_DEFAULT, 50, () => {
                this._timeouts.delete(id);
                if (win.get_compositor_private())
                    move();
                return GLib.SOURCE_REMOVE;
            });
            this._timeouts.add(id);
        }
    }
}

function frameRect(win) {
    return toRect(win.get_frame_rect());
}

function toRect(r) {
    return {x: r.x, y: r.y, width: r.width, height: r.height};
}

// Unmaximize on every GNOME version from 45 on. GNOME 49 removed
// get_maximized() and the flags argument of unmaximize().
function isMaximized(win) {
    if (typeof win.get_maximized === 'function')
        return win.get_maximized() !== 0;
    return !!(win.is_maximized?.() || win.maximized_vertically || win.maximized_horizontally);
}

function unmaximize(win) {
    if (!isMaximized(win))
        return false;
    if (typeof win.get_maximized === 'function')
        win.unmaximize(Meta.MaximizeFlags.BOTH);
    else
        win.unmaximize();
    return true;
}

// Turn "<Primary><Alt>T" and "<Alt><Control>t" into the same string, so we
// can tell when two shortcuts are the same keys.
export function normalizeAccel(accel) {
    if (!accel)
        return '';
    const mods = [];
    let rest = accel;
    let m;
    while ((m = /^<([^>]+)>/.exec(rest))) {
        let mod = m[1].toLowerCase();
        if (mod === 'primary' || mod === 'ctrl' || mod === 'control')
            mod = 'control';
        if (mod === 'mod4')
            mod = 'super';
        if (mod === 'mod1' || mod === 'meta')
            mod = 'alt';
        mods.push(mod);
        rest = rest.slice(m[0].length);
    }
    return [...new Set(mods)].sort().map(x => `<${x}>`).join('') + rest.toLowerCase();
}
