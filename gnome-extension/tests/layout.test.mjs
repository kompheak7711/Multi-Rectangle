import {test} from 'node:test';
import assert from 'node:assert/strict';
import {ACTIONS} from '../multi-rectangle@kompheak7711.github.com/actions.js';
import {gridRect, actionRect, nextCycleIndex, roughlyEqual} from '../multi-rectangle@kompheak7711.github.com/layout.js';

const byId = id => ACTIONS.find(a => a.id === id);
const ultrawide = {x: 0, y: 32, width: 5120, height: 1408}; // 5120x1440 minus Ubuntu's top bar
const ids = (prefix, list) => list.map(w => `${w}-${prefix}`);
const fifths = ids('fifth', ['first', 'second', 'third', 'fourth', 'last']);
const vSixths = ids('vertical-sixth', ['first', 'second', 'third', 'fourth', 'fifth', 'last']);

function assertTiles(rects, area) {
    assert.equal(rects[0].x, area.x);
    for (let i = 1; i < rects.length; i++)
        assert.equal(rects[i].x, rects[i - 1].x + rects[i - 1].width, `column ${i} touches column ${i - 1}`);
    const last = rects.at(-1);
    assert.equal(last.x + last.width, area.x + area.width);
    for (const r of rects) {
        assert.equal(r.y, area.y);
        assert.equal(r.height, area.height);
    }
}

test('action ids are unique and valid GSettings keys', () => {
    const seen = new Set();
    for (const a of ACTIONS) {
        assert.match(a.id, /^[a-z][a-z0-9-]*$/);
        assert.ok(!seen.has(a.id), a.id);
        seen.add(a.id);
        assert.ok(a.cycle || a.special, a.id);
    }
});

test('no two actions share a default shortcut', () => {
    const seen = new Map();
    for (const a of ACTIONS) {
        for (const k of a.keys) {
            assert.ok(!seen.has(k.toLowerCase()), `${k} used by ${seen.get(k.toLowerCase())} and ${a.id}`);
            seen.set(k.toLowerCase(), a.id);
        }
    }
});

test('Ctrl+Alt+T stays free for the Ubuntu terminal', () => {
    for (const a of ACTIONS)
        assert.ok(!a.keys.some(k => k.toLowerCase() === '<control><alt>t'), a.id);
});

test('fifths on 5120 wide are exactly 1024 px each and tile the screen', () => {
    const rects = fifths.map(id => actionRect(byId(id), ultrawide, 0));
    assert.deepEqual(rects.map(r => r.width), [1024, 1024, 1024, 1024, 1024]);
    assertTiles(rects, ultrawide);
});

test('sixths vertical on 5120 wide are 853, 853, 854, 853, 853, 854', () => {
    const rects = vSixths.map(id => actionRect(byId(id), ultrawide, 0));
    assert.deepEqual(rects.map(r => r.width), [853, 853, 854, 853, 853, 854]);
    assertTiles(rects, ultrawide);
});

test('fifths tile a width that is not divisible by 5 (1441)', () => {
    const area = {x: 100, y: 0, width: 1441, height: 900};
    const rects = fifths.map(id => actionRect(byId(id), area, 0));
    assertTiles(rects, area);
    assert.deepEqual(rects.map(r => r.width), [288, 288, 288, 288, 289]);
});

test('fifths become five full-width rows on a portrait screen', () => {
    const portrait = {x: 0, y: 0, width: 1440, height: 2560};
    const rects = fifths.map(id => actionRect(byId(id), portrait, 0));
    for (let i = 0; i < 5; i++) {
        assert.equal(rects[i].x, 0);
        assert.equal(rects[i].width, 1440);
        assert.equal(rects[i].height, 512);
        assert.equal(rects[i].y, 512 * i);
    }
});

test('first fifth cycles forward and wraps, last fifth cycles backward, middle ones stay', () => {
    const first = byId('first-fifth');
    const lastF = byId('last-fifth');
    const xs = action => action.cycle.map((_, i) => actionRect(action, ultrawide, i).x);
    assert.deepEqual(xs(first), [0, 1024, 2048, 3072, 4096]);
    assert.deepEqual(xs(lastF), [4096, 3072, 2048, 1024, 0]);
    assert.equal(byId('third-fifth').cycle.length, 1);

    let last = null, rect = null;
    const seen = [];
    for (let press = 0; press < 6; press++) {
        const current = rect ?? {x: 10, y: 10, width: 500, height: 500};
        const index = nextCycleIndex(first, last, current);
        rect = actionRect(first, ultrawide, index);
        last = {actionId: first.id, index, rect};
        seen.push(rect.x);
    }
    assert.deepEqual(seen, [0, 1024, 2048, 3072, 4096, 0]);
});

test('first sixth vertical cycles through all six columns', () => {
    const a = byId('first-vertical-sixth');
    assert.deepEqual(a.cycle.map((_, i) => actionRect(a, ultrawide, i).x), [0, 853, 1706, 2560, 3413, 4266]);
});

test('a repeat only cycles when the window was not moved in between', () => {
    const a = byId('first-fifth');
    const rect = actionRect(a, ultrawide, 0);
    const last = {actionId: a.id, index: 0, rect};
    assert.equal(nextCycleIndex(a, last, rect), 1);
    assert.equal(nextCycleIndex(a, last, {...rect, height: rect.height - 17}), 1, 'terminal size rounding still counts');
    assert.equal(nextCycleIndex(a, last, {...rect, x: 300}), 0, 'moved window starts over');
    assert.equal(nextCycleIndex(byId('second-fifth'), last, rect), 0, 'other action starts over');
});

test('left half cycles 1/2, 2/3, 1/3', () => {
    const a = byId('left-half');
    assert.deepEqual(a.cycle.map((_, i) => actionRect(a, ultrawide, i).width), [2560, 3413, 1706]);
});

test('twelfths wide: 6 x 2 grid, top first cycles through all twelve', () => {
    const a = byId('top-first-twelfth');
    const rects = a.cycle.map((_, i) => actionRect(a, ultrawide, i));
    assert.equal(rects.length, 12);
    assertTiles(rects.slice(0, 6), {...ultrawide, height: 704});
    assert.equal(rects[6].y, 32 + 704);
    assert.equal(rects[6].x, 0);
    const back = byId('bottom-last-twelfth');
    assert.deepEqual(actionRect(back, ultrawide, 0), rects[11]);
    assert.deepEqual(actionRect(back, ultrawide, 1), rects[10]);
});

test('gaps: equal space between windows and at the screen edges', () => {
    const area = {x: 0, y: 0, width: 5120, height: 1440};
    const rects = fifths.map(id => actionRect(byId(id), area, 0, 10));
    assert.equal(rects[0].x, 10);
    assert.equal(rects[0].y, 10);
    assert.equal(rects[0].height, 1420);
    for (let i = 1; i < 5; i++) {
        const space = rects[i].x - (rects[i - 1].x + rects[i - 1].width);
        assert.ok(space === 10 || space === 11, `space ${space}`);
    }
    assert.equal(5120 - (rects[4].x + rects[4].width), 10);
});

test('roughlyEqual tolerates terminal size snapping but not moves', () => {
    const r = {x: 0, y: 0, width: 1024, height: 1400};
    assert.ok(roughlyEqual(r, {...r, width: 1010}));
    assert.ok(!roughlyEqual(r, {...r, x: 20}));
});

test('gridRect without orient keeps columns on a portrait screen', () => {
    const r = gridRect({x: 0, y: 0, width: 1000, height: 2000}, {cols: 2, rows: 1, col: 1, row: 0, colSpan: 1, rowSpan: 1});
    assert.deepEqual(r, {x: 500, y: 0, width: 500, height: 2000});
});

test('action ids do not reuse the names of GNOME built-in shortcuts', () => {
    // GNOME refuses a shortcut whose name it already uses. "maximize" did this.
    const builtin = ['maximize', 'unmaximize', 'minimize', 'toggle-maximized', 'toggle-fullscreen',
        'maximize-vertically', 'maximize-horizontally', 'move-to-center', 'begin-move', 'begin-resize',
        'toggle-tiled-left', 'toggle-tiled-right', 'close'];
    for (const a of ACTIONS)
        assert.ok(!builtin.includes(a.id), a.id);
});
