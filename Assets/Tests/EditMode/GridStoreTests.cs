using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Blocks in a grid: where there is room, turning, moving, taking away.</summary>
    public class GridStoreTests
    {
        private const string Idol = "idol", Sword = "sword", Ring = "ring";

        [Test]
        public void Add_TakesTheFirstPlace_ReadingLeftToRightAndDown()
        {
            var grid = new GridStore(4, 3);
            GridStore.Block idol = grid.Add(Idol, 1, 2, 3), ring = grid.Add(Ring, 1, 1, 1), another = grid.Add(Ring, 1, 1, 1), third = grid.Add(Ring, 1, 1, 1);
            Assert.AreEqual((0, 0), (idol.Column, idol.Row));
            Assert.AreEqual((2, 0), (ring.Column, ring.Row));
            Assert.AreEqual((3, 0), (another.Column, another.Row));
            Assert.AreEqual((2, 1), (third.Column, third.Row));
            Assert.AreEqual(9, grid.CellsTaken);
        }

        [Test]
        public void Add_LaysAThingOnItsSide_OnlyWhereItCannotStand()
        {
            var flat = new GridStore(5, 1);
            GridStore.Block lying = flat.Add(Idol, 1, 1, 3);
            Assert.IsTrue(lying.Turned, "three high does not stand in one row");
            Assert.AreEqual((3, 1), (lying.Across, lying.Down));
            Assert.IsFalse(new GridStore(5, 3).Add(Idol, 1, 1, 3).Turned, "there it can stand");
        }

        [Test]
        public void Add_WhereThereIsNoRoom_PutsNothingIn()
        {
            var grid = new GridStore(3, 2);
            Assert.IsNotNull(grid.Add(Sword, 1, 3, 1));
            Assert.IsNull(grid.Add(Idol, 1, 2, 2));
            Assert.AreEqual(1, grid.Blocks.Count);
            Assert.IsNotNull(grid.Add(Sword, 1, 3, 1), "but one more sword fits");
            Assert.IsNull(grid.Add(Ring, 1, 1, 1), "full");
        }

        [Test]
        public void Put_OverAnother_OrOverTheEdge_PutsNothingIn()
        {
            var grid = new GridStore(4, 4);
            grid.Put(Idol, 1, 2, 2, 1, 1, false);
            Assert.IsNull(grid.Put(Ring, 1, 1, 1, 2, 2, false), "under the idol");
            Assert.IsNull(grid.Put(Sword, 1, 3, 1, 2, 0, false), "over the right edge");
            Assert.IsNull(grid.Put(Ring, 1, 1, 1, -1, 0, false));
            Assert.IsNotNull(grid.Put(Sword, 1, 3, 1, 3, 0, true), "on its side it fits beside it");
        }

        [Test]
        public void Move_MayLieOverItsOwnOldPlace_ButNotOverOthers()
        {
            var grid = new GridStore(5, 2);
            GridStore.Block sword = grid.Put(Sword, 1, 3, 1, 0, 0, false), ring = grid.Put(Ring, 1, 1, 1, 4, 0, false);
            Assert.IsTrue(grid.Move(sword, 1, 0, false), "one cell on");
            Assert.IsFalse(grid.Move(sword, 2, 0, false), "there is the ring");
            Assert.AreEqual(1, sword.Column, "it stayed");
            Assert.IsFalse(grid.Move(ring, 1, 0, false));
            Assert.IsFalse(new GridStore(5, 2).Move(sword, 0, 0, false), "it is not in that one");
        }

        [Test]
        public void Move_Turns_WhenThereIsRoomForItLyingOnItsSide()
        {
            var grid = new GridStore(3, 2);
            GridStore.Block goblet = grid.Put("goblet", 1, 1, 2, 0, 0, false);
            Assert.IsTrue(grid.Move(goblet, 0, 0, true));
            Assert.AreEqual((2, 1), (goblet.Across, goblet.Down));
            Assert.IsTrue(grid.IsFree(0, 1, 3, 1), "the row under it is free now");
            Assert.IsFalse(grid.Move(goblet, 2, 1, true), "over the edge");
            Assert.IsTrue(goblet.Turned);
            Assert.IsNotNull(grid.Put("ring", 1, 1, 1, 2, 0, false));
            Assert.IsFalse(grid.Move(goblet, 1, 0, true), "lying there it would be over the ring");
            Assert.IsTrue(grid.Move(goblet, 1, 0, false), "upright it stands beside it");
        }

        [Test]
        public void Remove_TakesSome_AndWithTheLastOfThemTheBlock()
        {
            var grid = new GridStore(3, 2);
            GridStore.Block arrows = grid.Add("arrows", 20, 3, 1);
            Assert.AreEqual(5, grid.Remove(arrows, 5));
            Assert.AreEqual(15, arrows.Count);
            grid.Join(arrows, 3);
            Assert.AreEqual(18, arrows.Count);
            Assert.AreEqual(18, grid.Remove(arrows), "all that are left");
            Assert.AreEqual(0, grid.Blocks.Count);
            Assert.AreEqual(0, grid.Remove(arrows), "it is gone");
        }
    }
}
