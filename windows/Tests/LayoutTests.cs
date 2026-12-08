using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace MultiRectangle.Tests
{
    public class LayoutTests
    {
        // 5120x1440 minus a 48 px Windows taskbar at the bottom.
        static readonly Rect Ultrawide = new Rect(0, 0, 5120, 1392);

        static readonly string[] Fifths = { "first-fifth", "second-fifth", "third-fifth", "fourth-fifth", "last-fifth" };
        static readonly string[] VSixths =
            { "first-vertical-sixth", "second-vertical-sixth", "third-vertical-sixth", "fourth-vertical-sixth", "fifth-vertical-sixth", "last-vertical-sixth" };

        static WindowAction ById(string id) => Actions.ById(id);

        static void AssertTiles(IList<Rect> rects, Rect area)
        {
            Assert.Equal(area.X, rects[0].X);
            for (int i = 1; i < rects.Count; i++)
                Assert.Equal(rects[i - 1].Right, rects[i].X);
            Assert.Equal(area.Right, rects[rects.Count - 1].Right);
            foreach (var r in rects)
            {
                Assert.Equal(area.Y, r.Y);
                Assert.Equal(area.Height, r.Height);
            }
        }

        [Fact]
        public void ActionIdsAndNamesAreUnique()
        {
            Assert.Equal(Actions.All.Length, Actions.All.Select(a => a.Id).Distinct().Count());
            Assert.Equal(Actions.All.Length, Actions.All.Select(a => a.Name.ToLowerInvariant()).Distinct().Count());
            foreach (var a in Actions.All)
            {
                Assert.True(a.Cycle.Length > 0 || a.Special != null, a.Id);
                Assert.Contains(a.Group, Actions.Groups);
            }
        }

        [Fact]
        public void SameActionsAsTheUbuntuVersion()
        {
            Assert.Equal(60, Actions.All.Length);
        }

        [Fact]
        public void FifthsOn5120AreExactly1024AndTileTheScreen()
        {
            var rects = Fifths.Select(id => Layout.ActionRect(ById(id), Ultrawide, 0)).ToList();
            Assert.Equal(new[] { 1024, 1024, 1024, 1024, 1024 }, rects.Select(r => r.Width));
            AssertTiles(rects, Ultrawide);
        }

        [Fact]
        public void SixthsVerticalOn5120Are853And854()
        {
            var rects = VSixths.Select(id => Layout.ActionRect(ById(id), Ultrawide, 0)).ToList();
            Assert.Equal(new[] { 853, 853, 854, 853, 853, 854 }, rects.Select(r => r.Width));
            AssertTiles(rects, Ultrawide);
        }

        [Fact]
        public void FifthsTileAWidthNotDivisibleBy5()
        {
            var area = new Rect(100, 0, 1441, 900);
            var rects = Fifths.Select(id => Layout.ActionRect(ById(id), area, 0)).ToList();
            AssertTiles(rects, area);
            Assert.Equal(new[] { 288, 288, 288, 288, 289 }, rects.Select(r => r.Width));
        }

        [Fact]
        public void FifthsBecomeRowsOnAPortraitScreen()
        {
            var portrait = new Rect(0, 0, 1440, 2560);
            var rects = Fifths.Select(id => Layout.ActionRect(ById(id), portrait, 0)).ToList();
            for (int i = 0; i < 5; i++)
                Assert.Equal(new Rect(0, 512 * i, 1440, 512), rects[i]);
        }

        [Fact]
        public void SecondScreenToTheLeftHasNegativeX()
        {
            var left = new Rect(-2560, 0, 2560, 1400);
            var r = Layout.ActionRect(ById("first-fifth"), left, 0);
            Assert.Equal(new Rect(-2560, 0, 512, 1400), r);
        }

        [Fact]
        public void FirstFifthCyclesForwardLastFifthBackward()
        {
            var first = ById("first-fifth");
            var last = ById("last-fifth");
            Assert.Equal(new[] { 0, 1024, 2048, 3072, 4096 },
                Enumerable.Range(0, first.Cycle.Length).Select(i => Layout.ActionRect(first, Ultrawide, i).X));
            Assert.Equal(new[] { 4096, 3072, 2048, 1024, 0 },
                Enumerable.Range(0, last.Cycle.Length).Select(i => Layout.ActionRect(last, Ultrawide, i).X));
            Assert.Single(ById("third-fifth").Cycle);

            LastMove prev = null;
            Rect? rect = null;
            var seen = new List<int>();
            for (int press = 0; press < 6; press++)
            {
                var current = rect ?? new Rect(10, 10, 500, 500);
                int index = Layout.NextCycleIndex(first, prev, current);
                rect = Layout.ActionRect(first, Ultrawide, index);
                prev = new LastMove { ActionId = first.Id, Index = index, Rect = rect.Value };
                seen.Add(rect.Value.X);
            }
            Assert.Equal(new[] { 0, 1024, 2048, 3072, 4096, 0 }, seen);
        }

        [Fact]
        public void FirstSixthVerticalCyclesThroughAllSix()
        {
            var a = ById("first-vertical-sixth");
            Assert.Equal(new[] { 0, 853, 1706, 2560, 3413, 4266 },
                Enumerable.Range(0, a.Cycle.Length).Select(i => Layout.ActionRect(a, Ultrawide, i).X));
        }

        [Fact]
        public void ARepeatOnlyCyclesWhenTheWindowStayedPut()
        {
            var a = ById("first-fifth");
            var rect = Layout.ActionRect(a, Ultrawide, 0);
            var last = new LastMove { ActionId = a.Id, Index = 0, Rect = rect };
            Assert.Equal(1, Layout.NextCycleIndex(a, last, rect));
            var snapped = rect; snapped.Height -= 17;
            Assert.Equal(1, Layout.NextCycleIndex(a, last, snapped));
            var moved = rect; moved.X = 300;
            Assert.Equal(0, Layout.NextCycleIndex(a, last, moved));
            Assert.Equal(0, Layout.NextCycleIndex(ById("second-fifth"), last, rect));
        }

        [Fact]
        public void LeftHalfCyclesHalfTwoThirdsOneThird()
        {
            var a = ById("left-half");
            Assert.Equal(new[] { 2560, 3413, 1706 },
                Enumerable.Range(0, a.Cycle.Length).Select(i => Layout.ActionRect(a, Ultrawide, i).Width));
        }

        [Fact]
        public void TwelfthsWideIsA6By2GridThatCycles()
        {
            var a = ById("top-first-twelfth");
            var rects = Enumerable.Range(0, a.Cycle.Length).Select(i => Layout.ActionRect(a, Ultrawide, i)).ToList();
            Assert.Equal(12, rects.Count);
            AssertTiles(rects.Take(6).ToList(), new Rect(0, 0, 5120, 696));
            Assert.Equal(696, rects[6].Y);
            Assert.Equal(0, rects[6].X);
            var back = ById("bottom-last-twelfth");
            Assert.Equal(rects[11], Layout.ActionRect(back, Ultrawide, 0));
            Assert.Equal(rects[10], Layout.ActionRect(back, Ultrawide, 1));
        }

        [Fact]
        public void GapsAreEqualBetweenWindowsAndAtTheEdges()
        {
            var area = new Rect(0, 0, 5120, 1440);
            var rects = Fifths.Select(id => Layout.ActionRect(ById(id), area, 0, 10)).ToList();
            Assert.Equal(10, rects[0].X);
            Assert.Equal(10, rects[0].Y);
            Assert.Equal(1420, rects[0].Height);
            for (int i = 1; i < 5; i++)
            {
                int space = rects[i].X - rects[i - 1].Right;
                Assert.True(space == 10 || space == 11, $"space {space}");
            }
            Assert.Equal(10, 5120 - rects[4].Right);
        }

        [Fact]
        public void RoughlyEqualToleratesSizeSnappingButNotMoves()
        {
            var r = new Rect(0, 0, 1024, 1400);
            Assert.True(Layout.RoughlyEqual(r, new Rect(0, 0, 1010, 1400)));
            Assert.False(Layout.RoughlyEqual(r, new Rect(20, 0, 1024, 1400)));
        }

        [Fact]
        public void GridRectWithoutOrientKeepsColumnsOnPortrait()
        {
            var r = Layout.GridRect(new Rect(0, 0, 1000, 2000), new Cell(2, 1, 1, 0));
            Assert.Equal(new Rect(500, 0, 500, 2000), r);
        }

        [Fact]
        public void MoveToAreaKeepsRelativePlace()
        {
            var from = new Rect(0, 0, 5120, 1392);
            var to = new Rect(5120, 0, 2560, 1392);
            var r = Layout.MoveToArea(from, to, new Rect(1024, 0, 1024, 1392));
            Assert.Equal(new Rect(5632, 0, 512, 1392), r);
        }

        [Fact]
        public void ResizeStaysOnScreen()
        {
            var r = Layout.ResizeRect(Ultrawide, new Rect(0, 0, 1024, 1392), 30);
            Assert.Equal(new Rect(0, 0, 1084, 1392), r);
            var s = Layout.ResizeRect(Ultrawide, new Rect(100, 100, 1000, 800), -30);
            Assert.Equal(new Rect(130, 130, 940, 740), s);
        }
    }
}
