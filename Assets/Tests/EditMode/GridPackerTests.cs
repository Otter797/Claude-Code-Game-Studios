using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The inventory grid's packer: where each item's block goes, and when the grid is full.</summary>
    public class GridPackerTests
    {
        [Test]
        public void EmptyList_PlacesNothing_AndFits()
        {
            GridPacker.Placement[] placed = GridPacker.Pack(4, 2, new int[0], new int[0]);
            Assert.AreEqual(0, placed.Length);
            Assert.IsTrue(GridPacker.Fits(4, 2, new int[0], new int[0]));
        }

        [Test]
        public void BiggestItemGoesFirst_InTheTopLeft()
        {
            // A 1x1 listed before a 3x1: the 3x1 still takes the top left.
            GridPacker.Placement[] placed = GridPacker.Pack(4, 2, new[] { 1, 3 }, new[] { 1, 1 });
            Assert.AreEqual(0, placed[1].Column);
            Assert.AreEqual(0, placed[1].Row);
            Assert.AreEqual(3, placed[0].Column);
            Assert.AreEqual(0, placed[0].Row);
        }

        [Test]
        public void ItemThatDoesNotFitTheRow_DropsToTheNextRow()
        {
            GridPacker.Placement[] placed = GridPacker.Pack(4, 2, new[] { 3, 3 }, new[] { 1, 1 });
            Assert.AreEqual(0, placed[0].Row);
            Assert.AreEqual(0, placed[1].Column);
            Assert.AreEqual(1, placed[1].Row);
        }

        [Test]
        public void SmallItemsFillTheGapsBesideBigOnes()
        {
            // 3x1, 3x1, then two 1x1: the small ones go in the column left over on each row.
            GridPacker.Placement[] placed = GridPacker.Pack(4, 2, new[] { 3, 3, 1, 1 }, new[] { 1, 1, 1, 1 });
            Assert.AreEqual(3, placed[2].Column);
            Assert.AreEqual(0, placed[2].Row);
            Assert.AreEqual(3, placed[3].Column);
            Assert.AreEqual(1, placed[3].Row);
            Assert.IsTrue(GridPacker.Fits(4, 2, new[] { 3, 3, 1, 1 }, new[] { 1, 1, 1, 1 }));
        }

        [Test]
        public void FullGrid_LeavesTheRestUnplaced()
        {
            GridPacker.Placement[] placed = GridPacker.Pack(2, 1, new[] { 2, 1 }, new[] { 1, 1 });
            Assert.IsTrue(placed[0].Placed);
            Assert.IsFalse(placed[1].Placed);
            Assert.IsFalse(GridPacker.Fits(2, 1, new[] { 2, 1 }, new[] { 1, 1 }));
        }

        [Test]
        public void TallItem_TakesTwoRows()
        {
            GridPacker.Placement[] placed = GridPacker.Pack(2, 2, new[] { 1, 1, 1 }, new[] { 2, 1, 1 });
            Assert.AreEqual(0, placed[0].Column);
            Assert.AreEqual(0, placed[0].Row);
            Assert.AreEqual(1, placed[1].Column);
            Assert.AreEqual(0, placed[1].Row);
            Assert.AreEqual(1, placed[2].Column);
            Assert.AreEqual(1, placed[2].Row);
        }

        [Test]
        public void ItemWiderThanTheGrid_NeverFits()
        {
            Assert.IsFalse(GridPacker.Fits(3, 5, new[] { 4 }, new[] { 1 }));
        }

        [Test]
        public void SizesBelowOne_CountAsOne()
        {
            GridPacker.Placement[] placed = GridPacker.Pack(1, 1, new[] { 0 }, new[] { -2 });
            Assert.IsTrue(placed[0].Placed);
            Assert.AreEqual(1, placed[0].Width);
            Assert.AreEqual(1, placed[0].Height);
        }

        [Test]
        public void SameSizes_KeepTheirListedOrder()
        {
            GridPacker.Placement[] placed = GridPacker.Pack(3, 1, new[] { 1, 1, 1 }, new[] { 1, 1, 1 });
            Assert.AreEqual(0, placed[0].Column);
            Assert.AreEqual(1, placed[1].Column);
            Assert.AreEqual(2, placed[2].Column);
        }
    }
}
