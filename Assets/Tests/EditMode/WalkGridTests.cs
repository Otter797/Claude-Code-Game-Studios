using System;
using System.Collections.Generic;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests
{
    /// <summary>
    /// The way round furniture (WalkGrid): a dot is a free cell, a hash a blocked one, the lowest row of the drawing is the
    /// lowest z. Cells are half a metre here.
    /// </summary>
    public class WalkGridTests
    {
        private const float Cell = 0.5f;

        private static readonly string[] OpenRoom =
        {
            "..........",
            "..........",
            "..........",
            "..........",
            "..........",
            "..........",
        };

        private static readonly string[] Table =
        {
            "............",
            "............",
            "..########..",
            "............",
            "............",
        };

        // Open only downwards: whoever is in it has to turn his back on what is above.
        private static readonly string[] Alcove =
        {
            "...........",
            ".#########.",
            ".#.......#.",
            ".#.......#.",
            ".#.......#.",
            "...........",
            "...........",
        };

        private static readonly string[] TwoRooms =
        {
            ".....#.....",
            ".....#.....",
            ".....#.....",
            ".....#.....",
        };

        private static WalkGrid Lay(params string[] drawing)
        {
            var grid = new WalkGrid(0f, 0f, Cell, drawing[0].Length, drawing.Length);
            for (int row = 0; row < drawing.Length; row++)
                for (int column = 0; column < drawing[0].Length; column++)
                    grid.Set(column, row, drawing[drawing.Length - 1 - row][column] == '.');
            return grid;
        }

        private static List<(float x, float z)> Way(WalkGrid grid, float fromX, float fromZ, float toX, float toZ, out bool there, int limit = 6000)
        {
            var way = new List<(float x, float z)>();
            there = grid.Find(fromX, fromZ, toX, toZ, way, limit);
            return way;
        }

        // Every place along the way, a centimetre apart, is on a free cell.
        private static void AssertWalkable(WalkGrid grid, float x, float z, List<(float x, float z)> way)
        {
            foreach ((float nextX, float nextZ) in way)
            {
                float length = (float)Math.Sqrt((nextX - x) * (nextX - x) + (nextZ - z) * (nextZ - z));
                int steps = Math.Max(1, (int)(length / 0.01f));
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps, px = x + (nextX - x) * t, pz = z + (nextZ - z) * t;
                    Assert.IsTrue(grid.IsFree(grid.ColumnOf(px), grid.RowOf(pz)), $"the way crosses a blocked cell at {px:0.00}, {pz:0.00}");
                }
                x = nextX;
                z = nextZ;
            }
        }

        private static float Length(float x, float z, List<(float x, float z)> way)
        {
            float length = 0f;
            foreach ((float nextX, float nextZ) in way)
            {
                length += (float)Math.Sqrt((nextX - x) * (nextX - x) + (nextZ - z) * (nextZ - z));
                x = nextX;
                z = nextZ;
            }
            return length;
        }

        [Test]
        public void AcrossAnOpenRoom_OneWalksStraight()
        {
            WalkGrid grid = Lay(OpenRoom);
            Assert.IsTrue(grid.Clear(0.3f, 0.4f, 4.6f, 2.7f));
            List<(float x, float z)> way = Way(grid, 0.3f, 0.4f, 4.6f, 2.7f, out bool there);
            Assert.IsTrue(there);
            Assert.AreEqual(1, way.Count, "no turn is needed");
            Assert.AreEqual(4.6f, way[0].x, 1e-4f);
            Assert.AreEqual(2.7f, way[0].z, 1e-4f);
        }

        [Test]
        public void ATableInTheWay_IsSeen_AndWalkedRound()
        {
            WalkGrid grid = Lay(Table);
            Assert.IsFalse(grid.Clear(3f, 0.5f, 3f, 2.2f), "straight through the table");
            Assert.IsTrue(grid.Clear(0.4f, 0.5f, 0.4f, 2.2f), "beside it");
            List<(float x, float z)> way = Way(grid, 3f, 0.5f, 3f, 2.2f, out bool there);
            Assert.IsTrue(there);
            AssertWalkable(grid, 3f, 0.5f, way);
            Assert.AreEqual(3f, way[way.Count - 1].x, 1e-4f, "it ends where one wanted to go");
            Assert.AreEqual(2.2f, way[way.Count - 1].z, 1e-4f);
            Assert.LessOrEqual(way.Count, 4, "a turn at each corner and no more");
            Assert.Less(Length(3f, 0.5f, way), 7f);
        }

        [Test]
        public void OutOfAnAlcove_TheWayFirstLeadsAway()
        {
            WalkGrid grid = Lay(Alcove);
            List<(float x, float z)> way = Way(grid, 2.75f, 2.25f, 2.75f, 3.25f, out bool there);
            Assert.IsTrue(there);
            AssertWalkable(grid, 2.75f, 2.25f, way);
            Assert.Less(way[0].z, 1.5f, "down and out of it first");
        }

        [Test]
        public void WithNoWayAcross_OneGoesAsNearAsOneCan()
        {
            WalkGrid grid = Lay(TwoRooms);
            List<(float x, float z)> way = Way(grid, 0.25f, 0.25f, 5.25f, 1.75f, out bool there);
            Assert.IsFalse(there);
            Assert.Greater(way.Count, 0);
            Assert.AreEqual(4, grid.ColumnOf(way[way.Count - 1].x), "up to the wall between");
            Assert.AreEqual(3, grid.RowOf(way[way.Count - 1].z), "level with where one wanted to go");
            AssertWalkable(grid, 0.25f, 0.25f, way);
        }

        [Test]
        public void WhoeverLeansOnATable_CanStillLeaveIt()
        {
            WalkGrid grid = Lay(Table);
            // In the lower half of the table's cells, going away from it, and round it.
            Assert.IsFalse(grid.Clear(3f, 1.1f, 3f, 0.2f));
            Assert.IsTrue(grid.Clear(3f, 1.1f, 3f, 0.2f, 0.5f));
            Assert.IsFalse(grid.Clear(3f, 0.9f, 3f, 2.4f, 0.4f, 0.4f), "but the table is still in the way");
            Assert.IsFalse(grid.Clear(3f, 0.2f, 3f, 1.1f, 0.5f), "and only where one says so");
            Assert.IsTrue(grid.Clear(3f, 0.2f, 3f, 1.1f, 0f, 0.5f), "to somebody who leans on it");
            List<(float x, float z)> way = Way(grid, 3f, 1.1f, 3f, 2.2f, out bool there);
            Assert.IsTrue(there);
            Assert.IsTrue(grid.IsFree(grid.ColumnOf(way[0].x), grid.RowOf(way[0].z)), "off the table first");
            Assert.Less(way[0].z, 1f, "on the near side of it");
        }

        [Test]
        public void ToSomebodyWhoLeansOnATable_TheWayEndsBesideIt()
        {
            WalkGrid grid = Lay(Table);
            List<(float x, float z)> way = Way(grid, 3f, 0.25f, 3f, 1.4f, out bool there);
            Assert.IsTrue(there, "the free cell nearest to him can be reached");
            (float x, float z) end = way[way.Count - 1];
            Assert.IsTrue(grid.IsFree(grid.ColumnOf(end.x), grid.RowOf(end.z)));
            Assert.Greater(end.z, 1.5f, "on his side of it");
            AssertWalkable(grid, 3f, 0.25f, way);
        }

        [Test]
        public void NoWay_CutsACorner()
        {
            WalkGrid grid = Lay(
                "..#",
                ".#.",
                "#..");
            List<(float x, float z)> way = Way(grid, 0.25f, 1.25f, 1.25f, 0.25f, out bool there);
            Assert.IsFalse(there, "two things that touch at a corner leave no gap");
            Assert.IsFalse(grid.Clear(0.25f, 1.25f, 1.25f, 0.25f));
            AssertWalkable(grid, 0.25f, 1.25f, way);
        }

        [Test]
        public void AFarSearch_StopsAtItsLimit_WithAWayInTheRightDirection()
        {
            var grid = new WalkGrid(0f, 0f, Cell, 200, 200);
            for (int row = 0; row < 200; row++)
                for (int column = 0; column < 200; column++) grid.Set(column, row, column != 100);
            List<(float x, float z)> way = Way(grid, 10f, 50f, 90f, 50f, out bool there, 500);
            Assert.IsFalse(there);
            Assert.LessOrEqual(grid.Looked, 500);
            Assert.Greater(way[way.Count - 1].x, 30f, "it still goes the right way");
        }

        [Test]
        public void OffTheFloor_NothingIsFree_AndNothingBreaks()
        {
            WalkGrid grid = Lay(OpenRoom);
            Assert.IsFalse(grid.IsFree(-1, 0));
            Assert.IsFalse(grid.IsFree(0, 99));
            Assert.IsFalse(grid.Clear(-3f, 1f, 2f, 1f));
            List<(float x, float z)> way = Way(grid, -40f, 1f, 2f, 1f, out bool there);
            Assert.IsFalse(there);
            Assert.AreEqual(0, way.Count);
            Assert.IsFalse(new WalkGrid(0f, 0f, Cell, 3, 3).Find(0.5f, 0.5f, 1f, 1f, way), "nothing is free before it has been said to be");
        }

        // Rooms strewn with blocks: whether there is a way, and how short it is, is checked against a search that tries everything.
        [Test]
        public void InStrewnRooms_AWayIsFoundWheneverThereIsOne_AndItIsShort([Range(1, 12)] int seed)
        {
            var rng = new System.Random(seed);
            const int w = 30, h = 24;
            var grid = new WalkGrid(-3f, 7f, Cell, w, h);
            for (int row = 0; row < h; row++)
                for (int column = 0; column < w; column++) grid.Set(column, row, rng.NextDouble() > 0.3);
            for (int trip = 0; trip < 40; trip++)
            {
                int c0 = rng.Next(w), r0 = rng.Next(h), c1 = rng.Next(w), r1 = rng.Next(h);
                if (!grid.IsFree(c0, r0) || !grid.IsFree(c1, r1)) continue;
                float least = Least(grid, w, h, r0 * w + c0, r1 * w + c1);
                List<(float x, float z)> way = Way(grid, grid.XOf(c0), grid.ZOf(r0), grid.XOf(c1), grid.ZOf(r1), out bool there);
                Assert.AreEqual(least >= 0f, there, $"from {c0},{r0} to {c1},{r1}");
                AssertWalkable(grid, grid.XOf(c0), grid.ZOf(r0), way);
                if (there) Assert.LessOrEqual(Length(grid.XOf(c0), grid.ZOf(r0), way), least * Cell + 0.02f, $"no longer than from cell to cell, from {c0},{r0} to {c1},{r1}");
            }
        }

        // The least steps from cell to cell (aslant 1.4), -1 when there is no way. Slow and plain on purpose.
        private static float Least(WalkGrid grid, int w, int h, int from, int to)
        {
            var cost = new float[w * h];
            for (int i = 0; i < cost.Length; i++) cost[i] = float.MaxValue;
            cost[from] = 0f;
            bool changed = true;
            while (changed)
            {
                changed = false;
                for (int cell = 0; cell < cost.Length; cell++)
                {
                    if (cost[cell] == float.MaxValue) continue;
                    int c = cell % w, r = cell / w;
                    for (int dr = -1; dr <= 1; dr++)
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            if (!grid.IsFree(c + dc, r + dr) || !grid.IsFree(c + dc, r) || !grid.IsFree(c, r + dr)) continue;
                            float next = cost[cell] + (dc != 0 && dr != 0 ? 1.4143f : dc != 0 || dr != 0 ? 1f : 0f);
                            int n = (r + dr) * w + c + dc;
                            if (next >= cost[n] - 1e-4f) continue;
                            cost[n] = next;
                            changed = true;
                        }
                }
            }
            return cost[to] == float.MaxValue ? -1f : cost[to];
        }

        [Test]
        public void WhereItSaysClear_EveryStepIsFree([Range(1, 6)] int seed)
        {
            var rng = new System.Random(seed);
            const int w = 20, h = 20;
            var grid = new WalkGrid(-5f, -5f, Cell, w, h);
            for (int row = 0; row < h; row++)
                for (int column = 0; column < w; column++) grid.Set(column, row, rng.NextDouble() > 0.12);
            int clear = 0, blocked = 0;
            for (int i = 0; i < 600; i++)
            {
                float ax = -5f + (float)rng.NextDouble() * 10f, az = -5f + (float)rng.NextDouble() * 10f, bx = -5f + (float)rng.NextDouble() * 10f, bz = -5f + (float)rng.NextDouble() * 10f;
                bool free = true;
                for (int s = 0; s <= 1000 && free; s++)
                {
                    float t = s / 1000f;
                    free = grid.IsFree(grid.ColumnOf(ax + (bx - ax) * t), grid.RowOf(az + (bz - az) * t));
                }
                bool said = grid.Clear(ax, az, bx, bz);
                if (said) Assert.IsTrue(free, $"from {ax},{az} to {bx},{bz}");
                else if (free) blocked++;   // the line may have cut a corner the steps jumped over
                if (said) clear++;
            }
            Assert.Greater(clear, 30, "some of the lines are clear");
            Assert.Less(blocked, 12, "and hardly one that is free is called blocked");
        }
    }
}
