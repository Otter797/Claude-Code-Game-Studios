using System;
using System.Linq;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class DungeonPlanTests
    {
        private const CellSides N = CellSides.North, E = CellSides.East, S = CellSides.South, W = CellSides.West;

        private static PlannedCell Cell(DungeonPlan plan, int row, int column) =>
            plan.Cells.First(c => c.Row == row && c.Column == column);

        [Test]
        public void Rotate_TurnsClockwise()
        {
            Assert.AreEqual(E, DungeonPlan.Rotate(N, 90));
            Assert.AreEqual(S, DungeonPlan.Rotate(N, 180));
            Assert.AreEqual(W, DungeonPlan.Rotate(N, 270));
            Assert.AreEqual(N, DungeonPlan.Rotate(W, 90), "west wraps round to north");
            Assert.AreEqual(E | S, DungeonPlan.Rotate(N | E, 90));
        }

        [Test]
        public void ShapeOf_CountsAndArrangesOpenings()
        {
            Assert.AreEqual(PieceShape.Cap, DungeonPlan.ShapeOf(S));
            Assert.AreEqual(PieceShape.Straight, DungeonPlan.ShapeOf(N | S));
            Assert.AreEqual(PieceShape.Corner, DungeonPlan.ShapeOf(N | E));
            Assert.AreEqual(PieceShape.Tee, DungeonPlan.ShapeOf(N | E | W));
            Assert.AreEqual(PieceShape.Cross, DungeonPlan.ShapeOf(N | E | S | W));
        }

        [Test]
        public void YawFor_EveryShapeAndTurn_OpensExactlyTheAskedSides()
        {
            foreach (bool hall in new[] { false, true })
                foreach (PieceShape shape in (PieceShape[])Enum.GetValues(typeof(PieceShape)))
                    for (int turn = 0; turn < 360; turn += 90)
                    {
                        CellSides wanted = DungeonPlan.Rotate(DungeonPlan.BaseOpenings(hall, shape), turn);
                        int yaw = DungeonPlan.YawFor(hall, shape, wanted);
                        Assert.AreEqual(wanted, DungeonPlan.Rotate(DungeonPlan.BaseOpenings(hall, shape), yaw), $"{shape} hall={hall} turn={turn}");
                    }
        }

        [Test]
        public void Plan_JoinsNeighbours_AndPicksPieces()
        {
            // R H R
            // . H .
            // . S .
            var plan = new DungeonPlan(new[] { "RHR", ".H.", ".S." });
            Assert.AreEqual(5, plan.Cells.Count);
            Assert.AreEqual((2, 1), plan.Start);

            PlannedCell start = Cell(plan, 2, 1);
            Assert.AreEqual(N, start.Openings);
            Assert.AreEqual(PieceShape.Cap, start.Shape);
            Assert.AreEqual(180, start.Yaw, "a cap opens south unturned, so north needs half a turn");

            PlannedCell tee = Cell(plan, 0, 1);
            Assert.AreEqual(E | S | W, tee.Openings);
            Assert.AreEqual(PieceShape.Tee, tee.Shape);
            Assert.IsTrue(tee.Kind == CellKind.Hall);

            Assert.AreEqual(PieceShape.Straight, Cell(plan, 1, 1).Shape);
            Assert.AreEqual(0, Cell(plan, 1, 1).Yaw, "a hall runs north-south unturned");
            Assert.AreEqual(E, Cell(plan, 0, 0).Openings);
        }

        [Test]
        public void ExitStub_OpensTheRoomBesideIt_ButIsNotBuilt()
        {
            var plan = new DungeonPlan(new[] { "XRH", "..R" });
            Assert.AreEqual(3, plan.Cells.Count, "the stub is not a cell");
            PlannedCell room = Cell(plan, 0, 1);
            Assert.AreEqual(W | E, room.Openings);
            Assert.AreEqual(W, room.Exits);
            Assert.AreEqual(CellSides.None, Cell(plan, 1, 2).Exits);
        }

        [Test]
        public void ExitStub_BesideAHall_IsIgnored()
        {
            var plan = new DungeonPlan(new[] { "RHR", ".X." });
            Assert.AreEqual(E | W, Cell(plan, 0, 1).Openings, "exits hang off rooms, not tunnels");
        }

        [Test]
        public void IsolatedCell_IsAnError()
        {
            Assert.Throws<ArgumentException>(() => new DungeonPlan(new[] { "R.R" }));
            Assert.Throws<ArgumentException>(() => new DungeonPlan(new string[0]));
        }
    }
}
