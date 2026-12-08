// Pure geometry: no Windows calls, so it can be unit tested on any machine.
// This is a port of gnome-extension/.../layout.js. Keep the two in step.
using System;

namespace MultiRectangle
{
    public struct Rect : IEquatable<Rect>
    {
        public int X, Y, Width, Height;

        public Rect(int x, int y, int width, int height)
        {
            X = x; Y = y; Width = width; Height = height;
        }

        public int Right => X + Width;
        public int Bottom => Y + Height;

        public bool Equals(Rect o) => X == o.X && Y == o.Y && Width == o.Width && Height == o.Height;
        public override bool Equals(object obj) => obj is Rect r && Equals(r);
        public override int GetHashCode() => (X, Y, Width, Height).GetHashCode();
        public override string ToString() => $"{{x {X}, y {Y}, w {Width}, h {Height}}}";
    }

    // A cell in a grid of Cols x Rows, starting at column Col, row Row.
    public struct Cell
    {
        public int Cols, Rows, Col, Row, ColSpan, RowSpan;

        public Cell(int cols, int rows, int col, int row, int colSpan = 1, int rowSpan = 1)
        {
            Cols = cols; Rows = rows; Col = col; Row = row; ColSpan = colSpan; RowSpan = rowSpan;
        }
    }

    // What the app remembers about the last move it made on a window.
    public class LastMove
    {
        public string ActionId;
        public int Index;
        public Rect Rect;
    }

    public static class Layout
    {
        // The rectangle for one grid cell inside `area`.
        // Edges are floor(size * n / count), so the cells of a grid tile the
        // area exactly, with no gaps or overlaps, even when the size doesn't
        // divide evenly. With `orient`, a portrait area turns columns into rows.
        // `gap` puts that many pixels between windows and around the screen edge.
        public static Rect GridRect(Rect area, Cell c, bool orient = false, int gap = 0)
        {
            if (orient && area.Height > area.Width)
                c = new Cell(c.Rows, c.Cols, c.Row, c.Col, c.RowSpan, c.ColSpan);

            double half = gap / 2.0;
            Rect inner = Inset(area, half);
            int x0 = inner.X + FloorDiv(inner.Width, c.Col, c.Cols);
            int x1 = inner.X + FloorDiv(inner.Width, c.Col + c.ColSpan, c.Cols);
            int y0 = inner.Y + FloorDiv(inner.Height, c.Row, c.Rows);
            int y1 = inner.Y + FloorDiv(inner.Height, c.Row + c.RowSpan, c.Rows);
            return Inset(new Rect(x0, y0, x1 - x0, y1 - y0), half);
        }

        // Rounds halves up, like JavaScript's Math.round, so both ports agree.
        static int JsRound(double v) => (int)Math.Floor(v + 0.5);

        static int FloorDiv(int size, int n, int count) => (int)Math.Floor((double)size * n / count);

        // The rectangle for step `index` of an action's cycle.
        public static Rect ActionRect(WindowAction action, Rect area, int index, int gap = 0)
        {
            Cell cell = action.Cycle[index % action.Cycle.Length];
            return GridRect(area, cell, action.Orient, gap);
        }

        // Which step of the cycle to use for this press. A repeat counts only
        // when the window is still where the last press put it.
        public static int NextCycleIndex(WindowAction action, LastMove last, Rect current)
        {
            if (last == null || last.ActionId != action.Id || action.Cycle.Length < 2)
                return 0;
            if (!RoughlyEqual(last.Rect, current))
                return 0;
            return (last.Index + 1) % action.Cycle.Length;
        }

        // Windows such as terminals snap their size to whole characters, so the
        // size can be a little off from what was asked.
        public static bool RoughlyEqual(Rect a, Rect b, int posSlack = 4, int sizeSlack = 40)
        {
            return Math.Abs(a.X - b.X) <= posSlack && Math.Abs(a.Y - b.Y) <= posSlack &&
                Math.Abs(a.Width - b.Width) <= sizeSlack && Math.Abs(a.Height - b.Height) <= sizeSlack;
        }

        public static Rect Inset(Rect r, double d)
        {
            // Round the start up and the end down, so insets never overlap.
            int x = (int)Math.Ceiling(r.X + d), y = (int)Math.Ceiling(r.Y + d);
            int right = (int)Math.Floor(r.X + r.Width - d), bottom = (int)Math.Floor(r.Y + r.Height - d);
            return new Rect(x, y, Math.Max(1, right - x), Math.Max(1, bottom - y));
        }

        // Centered, keeping the window's size (clamped to the area).
        public static Rect CenterRect(Rect area, Rect win)
        {
            int width = Math.Min(win.Width, area.Width);
            int height = Math.Min(win.Height, area.Height);
            return new Rect(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height);
        }

        // 90% of the area, centered.
        public static Rect AlmostMaximizeRect(Rect area, int gap = 0)
        {
            Rect a = Inset(area, gap);
            return CenterRect(a, new Rect(0, 0, (int)(a.Width * 0.9), (int)(a.Height * 0.9)));
        }

        // Full height, same x and width.
        public static Rect MaximizeHeightRect(Rect area, Rect win, int gap = 0)
        {
            Rect a = Inset(area, gap);
            return new Rect(win.X, a.Y, win.Width, a.Height);
        }

        // Grow (step > 0) or shrink (step < 0) by `step` px on every side, kept on screen.
        public static Rect ResizeRect(Rect area, Rect win, int step)
        {
            int width = Math.Min(area.Width, Math.Max(200, win.Width + 2 * step));
            int height = Math.Min(area.Height, Math.Max(150, win.Height + 2 * step));
            int x = win.X - JsRound((width - win.Width) / 2.0);
            int y = win.Y - JsRound((height - win.Height) / 2.0);
            x = Math.Max(area.X, Math.Min(x, area.X + area.Width - width));
            y = Math.Max(area.Y, Math.Min(y, area.Y + area.Height - height));
            return new Rect(x, y, width, height);
        }

        // Same relative position and size on another screen.
        public static Rect MoveToArea(Rect from, Rect to, Rect win)
        {
            double fx = (double)(win.X - from.X) / from.Width, fy = (double)(win.Y - from.Y) / from.Height;
            int width = Math.Min(to.Width, JsRound((double)win.Width * to.Width / from.Width));
            int height = Math.Min(to.Height, JsRound((double)win.Height * to.Height / from.Height));
            return new Rect(
                Math.Min(to.X + JsRound(fx * to.Width), to.X + to.Width - width),
                Math.Min(to.Y + JsRound(fy * to.Height), to.Y + to.Height - height),
                width, height);
        }
    }
}
