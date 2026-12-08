// The list of window actions, grouped the way the macOS Multi Rectangle menu
// groups them. A port of gnome-extension/.../actions.js. Keep the two in step.
//
// Each action has:
//   Id       a stable id
//   Name     the label in the tray menu and in the settings file
//   Group    the tray submenu it appears in
//   Keys     default shortcuts, like "Ctrl+Alt+Left"; empty means none
//   Cycle    one or more grid cells. Pressing the shortcut again moves to the
//            next cell in the list, like Rectangle's repeated presses.
//   Orient   true if the layout turns columns into rows on a portrait screen
//   Special  a non-grid action handled in WindowMover
using System;
using System.Collections.Generic;
using System.Linq;

namespace MultiRectangle
{
    public class WindowAction
    {
        public string Id, Name, Group, Special;
        public string[] Keys = new string[0];
        public Cell[] Cycle = new Cell[0];
        public bool Orient;
    }

    public static class Actions
    {
        public static readonly string[] Groups =
        {
            "Halves", "Corners", "Thirds", "Fourths", "Fifths", "Sixths",
            "Sixths Vertical", "Twelfths Wide", "Size and Position", "Displays",
        };

        // Declared before All, because static fields are set up in order.
        static readonly string[] Ordinals = { "First", "Second", "Third", "Fourth", "Fifth", "Sixth" };

        public static readonly WindowAction[] All = Build().ToArray();

        public static WindowAction ById(string id) => All.First(a => a.Id == id);

        static Cell G(int cols, int rows, int col, int row, int colSpan = 1, int rowSpan = 1) =>
            new Cell(cols, rows, col, row, colSpan, rowSpan);

        // Full-height column n of `cols`.
        static Cell Column(int cols, int n) => G(cols, 1, n, 0);

        // `count` cells starting at `start`, stepping forward (+1) or backward
        // (-1) and wrapping, so the first press lands on `start`.
        static Cell[] Ring(int count, int start, int step, Func<int, Cell> cell) =>
            Enumerable.Range(0, count).Select(i => cell(((start + step * i) % count + count) % count)).ToArray();

        static WindowAction A(string id, string name, string group, string keys, bool orient, params Cell[] cycle) =>
            new WindowAction
            {
                Id = id, Name = name, Group = group, Orient = orient, Cycle = cycle,
                Keys = string.IsNullOrEmpty(keys) ? new string[0] : new[] { keys },
            };

        static WindowAction S(string id, string name, string group, string keys, string special) =>
            new WindowAction
            {
                Id = id, Name = name, Group = group, Special = special,
                Keys = string.IsNullOrEmpty(keys) ? new string[0] : new[] { keys },
            };

        static IEnumerable<WindowAction> Build()
        {
            // Halves. Repeating left or right half cycles 1/2, 2/3, 1/3, like Rectangle.
            yield return A("left-half", "Left Half", "Halves", "Ctrl+Alt+Left", false, G(2, 1, 0, 0), G(3, 1, 0, 0, 2), G(3, 1, 0, 0));
            yield return A("right-half", "Right Half", "Halves", "Ctrl+Alt+Right", false, G(2, 1, 1, 0), G(3, 1, 1, 0, 2), G(3, 1, 2, 0));
            yield return A("center-half", "Center Half", "Halves", "", false, G(4, 1, 1, 0, 2));
            yield return A("top-half", "Top Half", "Halves", "Ctrl+Alt+Up", false, G(1, 2, 0, 0));
            yield return A("bottom-half", "Bottom Half", "Halves", "Ctrl+Alt+Down", false, G(1, 2, 0, 1));

            // Corners (quarters).
            yield return A("top-left", "Top Left", "Corners", "Ctrl+Alt+U", false, G(2, 2, 0, 0));
            yield return A("top-right", "Top Right", "Corners", "Ctrl+Alt+I", false, G(2, 2, 1, 0));
            yield return A("bottom-left", "Bottom Left", "Corners", "Ctrl+Alt+J", false, G(2, 2, 0, 1));
            yield return A("bottom-right", "Bottom Right", "Corners", "Ctrl+Alt+K", false, G(2, 2, 1, 1));

            // Thirds. Same keys as the Mac. Windows has no Ctrl+Alt+T shortcut,
            // so Last Two Thirds keeps T (Ubuntu uses Y).
            yield return A("first-third", "First Third", "Thirds", "Ctrl+Alt+D", true, Column(3, 0));
            yield return A("center-third", "Center Third", "Thirds", "Ctrl+Alt+F", true, Column(3, 1));
            yield return A("last-third", "Last Third", "Thirds", "Ctrl+Alt+G", true, Column(3, 2));
            yield return A("first-two-thirds", "First Two Thirds", "Thirds", "Ctrl+Alt+E", true, G(3, 1, 0, 0, 2));
            yield return A("center-two-thirds", "Center Two Thirds", "Thirds", "Ctrl+Alt+R", true, G(6, 1, 1, 0, 4));
            yield return A("last-two-thirds", "Last Two Thirds", "Thirds", "Ctrl+Alt+T", true, G(3, 1, 1, 0, 2));

            // Fourths.
            for (int n = 0; n < 4; n++)
            {
                string word = n == 3 ? "Last" : Ordinals[n];
                yield return A($"{word.ToLowerInvariant()}-fourth", $"{word} Fourth", "Fourths", "", true, Column(4, n));
            }
            yield return A("first-three-fourths", "First Three Fourths", "Fourths", "", true, G(4, 1, 0, 0, 3));
            yield return A("center-three-fourths", "Center Three Fourths", "Fourths", "", true, G(8, 1, 1, 0, 6));
            yield return A("last-three-fourths", "Last Three Fourths", "Fourths", "", true, G(4, 1, 1, 0, 3));

            // Fifths: five full-height columns. Repeating First cycles forward
            // through all five, repeating Last cycles backward, the middle three stay put.
            for (int n = 0; n < 5; n++)
            {
                string word = n == 4 ? "Last" : Ordinals[n];
                Cell[] cycle = n == 0 ? Ring(5, 0, 1, i => Column(5, i))
                    : n == 4 ? Ring(5, 4, -1, i => Column(5, i))
                    : new[] { Column(5, n) };
                yield return A($"{word.ToLowerInvariant()}-fifth", $"{word} Fifth", "Fifths", $"Ctrl+Alt+{n + 1}", true, cycle);
            }

            // Sixths: the 3 x 2 grid.
            yield return A("top-left-sixth", "Top Left Sixth", "Sixths", "", true, G(3, 2, 0, 0));
            yield return A("top-center-sixth", "Top Center Sixth", "Sixths", "", true, G(3, 2, 1, 0));
            yield return A("top-right-sixth", "Top Right Sixth", "Sixths", "", true, G(3, 2, 2, 0));
            yield return A("bottom-left-sixth", "Bottom Left Sixth", "Sixths", "", true, G(3, 2, 0, 1));
            yield return A("bottom-center-sixth", "Bottom Center Sixth", "Sixths", "", true, G(3, 2, 1, 1));
            yield return A("bottom-right-sixth", "Bottom Right Sixth", "Sixths", "", true, G(3, 2, 2, 1));

            // Sixths Vertical: six full-height columns, cycling like the Fifths.
            for (int n = 0; n < 6; n++)
            {
                string word = n == 5 ? "Last" : Ordinals[n];
                Cell[] cycle = n == 0 ? Ring(6, 0, 1, i => Column(6, i))
                    : n == 5 ? Ring(6, 5, -1, i => Column(6, i))
                    : new[] { Column(6, n) };
                yield return A($"{word.ToLowerInvariant()}-vertical-sixth", $"{word} Sixth Vertical", "Sixths Vertical",
                    $"Ctrl+Alt+Shift+{n + 1}", true, cycle);
            }

            // Twelfths Wide: a 6 x 2 grid. Top First cycles forward through all
            // twelve, Bottom Last cycles backward, like the macOS version.
            string[] rowNames = { "Top", "Bottom" };
            for (int row = 0; row < 2; row++)
            {
                for (int n = 0; n < 6; n++)
                {
                    string word = n == 5 ? "Last" : Ordinals[n];
                    int index = row * 6 + n;
                    Func<int, Cell> cell = i => G(6, 2, i % 6, i / 6);
                    Cell[] cycle = index == 0 ? Ring(12, 0, 1, cell)
                        : index == 11 ? Ring(12, 11, -1, cell)
                        : new[] { cell(index) };
                    string rowName = rowNames[row];
                    yield return A($"{rowName.ToLowerInvariant()}-{word.ToLowerInvariant()}-twelfth",
                        $"{rowName} {word} Twelfth", "Twelfths Wide", "", true, cycle);
                }
            }

            // Size and position.
            yield return A("maximize-window", "Maximize", "Size and Position", "Ctrl+Alt+Enter", false, G(1, 1, 0, 0));
            yield return S("almost-maximize", "Almost Maximize", "Size and Position", "", "almost-maximize");
            yield return S("maximize-height", "Maximize Height", "Size and Position", "Ctrl+Alt+Shift+Up", "maximize-height");
            yield return S("larger", "Make Larger", "Size and Position", "Ctrl+Alt+=", "larger");
            yield return S("smaller", "Make Smaller", "Size and Position", "Ctrl+Alt+-", "smaller");
            yield return S("center", "Center", "Size and Position", "Ctrl+Alt+C", "center");
            // Ctrl+Alt+Delete belongs to Windows, so Restore uses Backspace.
            yield return S("restore", "Restore", "Size and Position", "Ctrl+Alt+Backspace", "restore");

            // Displays.
            yield return S("next-display", "Next Display", "Displays", "Ctrl+Alt+Win+Right", "next-display");
            yield return S("previous-display", "Previous Display", "Displays", "Ctrl+Alt+Win+Left", "previous-display");
        }
    }
}
