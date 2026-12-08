// The list of window actions, grouped the way the macOS Multi Rectangle menu
// groups them. This file has no GNOME imports, so the extension, the
// preferences window, the schema generator and the tests can all share it.
//
// Each action has:
//   id      the GSettings key that stores its shortcuts (kebab-case)
//   name    the label shown in Preferences
//   group   the Preferences section it appears in
//   keys    default shortcuts (GTK accelerator strings); [] means none
//   cycle   one or more grid cells. Pressing the shortcut again moves to the
//           next cell in the list, like Rectangle's repeated presses.
//   orient  true if the layout turns columns into rows on a portrait screen
//   special a non-grid action handled in extension.js

// A cell in a grid of `cols` x `rows`, starting at column `col`, row `row`.
const g = (cols, rows, col, row, colSpan = 1, rowSpan = 1) =>
    ({cols, rows, col, row, colSpan, rowSpan});

// Full-height column n of `cols`.
const column = (cols, n) => g(cols, 1, n, 0);

// Cells 0..count-1 starting at `start`, stepping forward (+1) or backward (-1)
// and wrapping, so the first press lands on `start`.
function ring(count, start, step, cell) {
    const out = [];
    for (let i = 0; i < count; i++)
        out.push(cell((start + step * i + count * count) % count));
    return out;
}

const ordinals = ['first', 'second', 'third', 'fourth', 'fifth', 'sixth'];

export const GROUPS = [
    'Halves', 'Corners', 'Thirds', 'Fourths', 'Fifths', 'Sixths',
    'Sixths Vertical', 'Twelfths Wide', 'Size and Position', 'Displays',
];

export const ACTIONS = [
    // Halves. Repeating left or right half cycles 1/2, 2/3, 1/3, like Rectangle.
    {id: 'left-half', name: 'Left Half', group: 'Halves', keys: ['<Control><Alt>Left'],
        cycle: [g(2, 1, 0, 0), g(3, 1, 0, 0, 2), g(3, 1, 0, 0)]},
    {id: 'right-half', name: 'Right Half', group: 'Halves', keys: ['<Control><Alt>Right'],
        cycle: [g(2, 1, 1, 0), g(3, 1, 1, 0, 2), g(3, 1, 2, 0)]},
    {id: 'center-half', name: 'Center Half', group: 'Halves', keys: [],
        cycle: [g(4, 1, 1, 0, 2)]},
    {id: 'top-half', name: 'Top Half', group: 'Halves', keys: ['<Control><Alt>Up'],
        cycle: [g(1, 2, 0, 0)]},
    {id: 'bottom-half', name: 'Bottom Half', group: 'Halves', keys: ['<Control><Alt>Down'],
        cycle: [g(1, 2, 0, 1)]},

    // Corners (quarters).
    {id: 'top-left', name: 'Top Left', group: 'Corners', keys: ['<Control><Alt>u'], cycle: [g(2, 2, 0, 0)]},
    {id: 'top-right', name: 'Top Right', group: 'Corners', keys: ['<Control><Alt>i'], cycle: [g(2, 2, 1, 0)]},
    {id: 'bottom-left', name: 'Bottom Left', group: 'Corners', keys: ['<Control><Alt>j'], cycle: [g(2, 2, 0, 1)]},
    {id: 'bottom-right', name: 'Bottom Right', group: 'Corners', keys: ['<Control><Alt>k'], cycle: [g(2, 2, 1, 1)]},

    // Thirds. Ctrl+Alt+T opens the terminal on Ubuntu, so Last Two Thirds uses Y.
    {id: 'first-third', name: 'First Third', group: 'Thirds', keys: ['<Control><Alt>d'], orient: true, cycle: [column(3, 0)]},
    {id: 'center-third', name: 'Center Third', group: 'Thirds', keys: ['<Control><Alt>f'], orient: true, cycle: [column(3, 1)]},
    {id: 'last-third', name: 'Last Third', group: 'Thirds', keys: ['<Control><Alt>g'], orient: true, cycle: [column(3, 2)]},
    {id: 'first-two-thirds', name: 'First Two Thirds', group: 'Thirds', keys: ['<Control><Alt>e'], orient: true, cycle: [g(3, 1, 0, 0, 2)]},
    {id: 'center-two-thirds', name: 'Center Two Thirds', group: 'Thirds', keys: ['<Control><Alt>r'], orient: true, cycle: [g(6, 1, 1, 0, 4)]},
    {id: 'last-two-thirds', name: 'Last Two Thirds', group: 'Thirds', keys: ['<Control><Alt>y'], orient: true, cycle: [g(3, 1, 1, 0, 2)]},

    // Fourths.
    ...[0, 1, 2, 3].map(n => ({
        id: `${n === 3 ? 'last' : ordinals[n]}-fourth`,
        name: `${n === 3 ? 'Last' : cap(ordinals[n])} Fourth`,
        group: 'Fourths', keys: [], orient: true, cycle: [column(4, n)],
    })),
    {id: 'first-three-fourths', name: 'First Three Fourths', group: 'Fourths', keys: [], orient: true, cycle: [g(4, 1, 0, 0, 3)]},
    {id: 'center-three-fourths', name: 'Center Three Fourths', group: 'Fourths', keys: [], orient: true, cycle: [g(8, 1, 1, 0, 6)]},
    {id: 'last-three-fourths', name: 'Last Three Fourths', group: 'Fourths', keys: [], orient: true, cycle: [g(4, 1, 1, 0, 3)]},

    // Fifths: five full-height columns. Repeating First cycles forward through
    // all five, repeating Last cycles backward, the middle three stay put.
    ...[0, 1, 2, 3, 4].map(n => ({
        id: `${n === 4 ? 'last' : ordinals[n]}-fifth`,
        name: `${n === 4 ? 'Last' : cap(ordinals[n])} Fifth`,
        group: 'Fifths', keys: [`<Control><Alt>${n + 1}`], orient: true,
        cycle: n === 0 ? ring(5, 0, 1, i => column(5, i))
            : n === 4 ? ring(5, 4, -1, i => column(5, i))
                : [column(5, n)],
    })),

    // Sixths: the 3 x 2 grid.
    {id: 'top-left-sixth', name: 'Top Left Sixth', group: 'Sixths', keys: [], orient: true, cycle: [g(3, 2, 0, 0)]},
    {id: 'top-center-sixth', name: 'Top Center Sixth', group: 'Sixths', keys: [], orient: true, cycle: [g(3, 2, 1, 0)]},
    {id: 'top-right-sixth', name: 'Top Right Sixth', group: 'Sixths', keys: [], orient: true, cycle: [g(3, 2, 2, 0)]},
    {id: 'bottom-left-sixth', name: 'Bottom Left Sixth', group: 'Sixths', keys: [], orient: true, cycle: [g(3, 2, 0, 1)]},
    {id: 'bottom-center-sixth', name: 'Bottom Center Sixth', group: 'Sixths', keys: [], orient: true, cycle: [g(3, 2, 1, 1)]},
    {id: 'bottom-right-sixth', name: 'Bottom Right Sixth', group: 'Sixths', keys: [], orient: true, cycle: [g(3, 2, 2, 1)]},

    // Sixths Vertical: six full-height columns, cycling like the Fifths.
    ...[0, 1, 2, 3, 4, 5].map(n => ({
        id: `${n === 5 ? 'last' : ordinals[n]}-vertical-sixth`,
        name: `${n === 5 ? 'Last' : cap(ordinals[n])} Sixth Vertical`,
        group: 'Sixths Vertical', keys: [`<Control><Alt><Shift>${n + 1}`], orient: true,
        cycle: n === 0 ? ring(6, 0, 1, i => column(6, i))
            : n === 5 ? ring(6, 5, -1, i => column(6, i))
                : [column(6, n)],
    })),

    // Twelfths Wide: a 6 x 2 grid. Top First cycles forward through all
    // twelve, Bottom Last cycles backward, like the macOS version.
    ...['top', 'bottom'].flatMap((rowName, row) => [0, 1, 2, 3, 4, 5].map(n => {
        const word = n === 5 ? 'last' : ordinals[n];
        const index = row * 6 + n;
        const cell = i => g(6, 2, i % 6, Math.floor(i / 6));
        return {
            id: `${rowName}-${word}-twelfth`,
            name: `${cap(rowName)} ${cap(word)} Twelfth`,
            group: 'Twelfths Wide', keys: [], orient: true,
            cycle: index === 0 ? ring(12, 0, 1, cell)
                : index === 11 ? ring(12, 11, -1, cell)
                    : [cell(index)],
        };
    })),

    // Size and position.
    {id: 'maximize-window', name: 'Maximize', group: 'Size and Position', keys: ['<Control><Alt>Return'], cycle: [g(1, 1, 0, 0)]},
    {id: 'almost-maximize', name: 'Almost Maximize', group: 'Size and Position', keys: [], special: 'almost-maximize'},
    {id: 'maximize-height', name: 'Maximize Height', group: 'Size and Position', keys: ['<Control><Alt><Shift>Up'], special: 'maximize-height'},
    {id: 'larger', name: 'Make Larger', group: 'Size and Position', keys: ['<Control><Alt>equal'], special: 'larger'},
    {id: 'smaller', name: 'Make Smaller', group: 'Size and Position', keys: ['<Control><Alt>minus'], special: 'smaller'},
    {id: 'center', name: 'Center', group: 'Size and Position', keys: ['<Control><Alt>c'], special: 'center'},
    {id: 'restore', name: 'Restore', group: 'Size and Position', keys: ['<Control><Alt>BackSpace'], special: 'restore'},

    // Displays.
    {id: 'next-display', name: 'Next Display', group: 'Displays', keys: ['<Control><Alt><Super>Right'], special: 'next-display'},
    {id: 'previous-display', name: 'Previous Display', group: 'Displays', keys: ['<Control><Alt><Super>Left'], special: 'previous-display'},
];

function cap(s) {
    return s[0].toUpperCase() + s.slice(1);
}
