// Pure geometry: no GNOME imports, so it can be unit tested with Node.
// Rectangles are {x, y, width, height} in pixels.

// The rectangle for one grid cell inside `area`.
// Edges are floor(size * n / count), so the cells of a grid tile the area
// exactly, with no gaps or overlaps, even when the size doesn't divide evenly.
// With `orient`, a portrait area turns columns into rows.
// `gap` puts that many pixels between windows and around the screen edge.
export function gridRect(area, cell, {orient = false, gap = 0} = {}) {
    let {cols, rows, col, row, colSpan, rowSpan} = cell;
    if (orient && area.height > area.width)
        [cols, rows, col, row, colSpan, rowSpan] = [rows, cols, row, col, rowSpan, colSpan];

    const half = gap / 2;
    const inner = inset(area, half);
    const x0 = inner.x + Math.floor(inner.width * col / cols);
    const x1 = inner.x + Math.floor(inner.width * (col + colSpan) / cols);
    const y0 = inner.y + Math.floor(inner.height * row / rows);
    const y1 = inner.y + Math.floor(inner.height * (row + rowSpan) / rows);
    return inset({x: x0, y: y0, width: x1 - x0, height: y1 - y0}, half);
}

// The rectangle for step `index` of an action's cycle.
export function actionRect(action, area, index, gap = 0) {
    const cell = action.cycle[index % action.cycle.length];
    return gridRect(area, cell, {orient: !!action.orient, gap});
}

// Which step of the cycle to use for this press. `last` is what the extension
// remembers from the previous press on this window: {actionId, index, rect}.
// A repeat counts only when the window is still where the last press put it.
export function nextCycleIndex(action, last, current) {
    if (!last || last.actionId !== action.id || action.cycle.length < 2)
        return 0;
    if (!roughlyEqual(last.rect, current))
        return 0;
    return (last.index + 1) % action.cycle.length;
}

// Windows such as terminals snap their size to whole characters, so the size
// can be a little off from what was asked. The top-left corner is exact.
export function roughlyEqual(a, b, posSlack = 4, sizeSlack = 40) {
    return Math.abs(a.x - b.x) <= posSlack && Math.abs(a.y - b.y) <= posSlack &&
        Math.abs(a.width - b.width) <= sizeSlack && Math.abs(a.height - b.height) <= sizeSlack;
}

export function inset(r, d) {
    // Round the start up and the end down, so insets never overlap.
    const x = Math.ceil(r.x + d), y = Math.ceil(r.y + d);
    const right = Math.floor(r.x + r.width - d), bottom = Math.floor(r.y + r.height - d);
    return {x, y, width: Math.max(1, right - x), height: Math.max(1, bottom - y)};
}

// Centered, keeping the window's size (clamped to the area).
export function centerRect(area, win) {
    const width = Math.min(win.width, area.width);
    const height = Math.min(win.height, area.height);
    return {
        x: area.x + Math.floor((area.width - width) / 2),
        y: area.y + Math.floor((area.height - height) / 2),
        width, height,
    };
}

// 90% of the area, centered.
export function almostMaximizeRect(area, gap = 0) {
    const a = inset(area, gap);
    const width = Math.floor(a.width * 0.9), height = Math.floor(a.height * 0.9);
    return centerRect(a, {width, height});
}

// Full height, same x and width.
export function maximizeHeightRect(area, win, gap = 0) {
    const a = inset(area, gap);
    return {x: win.x, y: a.y, width: win.width, height: a.height};
}

// Grow (step > 0) or shrink (step < 0) by `step` px on every side, kept on screen.
export function resizeRect(area, win, step) {
    let width = Math.min(area.width, Math.max(200, win.width + 2 * step));
    let height = Math.min(area.height, Math.max(150, win.height + 2 * step));
    let x = win.x - Math.round((width - win.width) / 2);
    let y = win.y - Math.round((height - win.height) / 2);
    x = Math.max(area.x, Math.min(x, area.x + area.width - width));
    y = Math.max(area.y, Math.min(y, area.y + area.height - height));
    return {x, y, width, height};
}

// Same relative position and size on another screen.
export function moveToArea(from, to, win) {
    const fx = (win.x - from.x) / from.width, fy = (win.y - from.y) / from.height;
    const width = Math.min(to.width, Math.round(win.width * to.width / from.width));
    const height = Math.min(to.height, Math.round(win.height * to.height / from.height));
    return {
        x: Math.min(to.x + Math.round(fx * to.width), to.x + to.width - width),
        y: Math.min(to.y + Math.round(fy * to.height), to.y + to.height - height),
        width, height,
    };
}
