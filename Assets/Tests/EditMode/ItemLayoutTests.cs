using System.Collections.Generic;
using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Free placement: items stay where they were put, and the rest pack around them.</summary>
    public class ItemLayoutTests
    {
        private static readonly string[] Ids = { "longsword", "lockpick", "holy_water" };
        private static readonly int[] W = { 4, 2, 1 };
        private static readonly int[] H = { 1, 1, 1 };

        [Test]
        public void Arrange_WishedSpot_IsKept()
        {
            GridPacker.Placement[] placed = GridPacker.Arrange(6, 3, new[] { 4, 1 }, new[] { 1, 1 }, new[] { -1, 5 }, new[] { -1, 2 });
            Assert.AreEqual(5, placed[1].Column);
            Assert.AreEqual(2, placed[1].Row);
            Assert.AreEqual(0, placed[0].Column, "the unplaced item packs from the top left");
            Assert.AreEqual(0, placed[0].Row);
        }

        [Test]
        public void Arrange_WishOverlappingAnEarlierWish_IsPackedElsewhere()
        {
            GridPacker.Placement[] placed = GridPacker.Arrange(4, 2, new[] { 2, 2 }, new[] { 1, 1 }, new[] { 0, 1 }, new[] { 0, 0 });
            Assert.AreEqual(0, placed[0].Column);
            Assert.IsTrue(placed[1].Placed);
            Assert.AreEqual(2, placed[1].Column, "it takes the next free spot");
            Assert.AreEqual(0, placed[1].Row);
        }

        [Test]
        public void Arrange_WishOffTheGrid_IsPackedElsewhere()
        {
            GridPacker.Placement[] placed = GridPacker.Arrange(4, 2, new[] { 2 }, new[] { 1 }, new[] { 3 }, new[] { 0 });
            Assert.IsTrue(placed[0].Placed);
            Assert.AreEqual(0, placed[0].Column);
        }

        [Test]
        public void Layout_RemembersWhereItemsWent()
        {
            var layout = new ItemLayout();
            layout.Arrange(6, 3, Ids, W, H);
            Assert.IsTrue(layout.TryGet("lockpick", out int c, out int r));
            Assert.AreEqual(4, c);
            Assert.AreEqual(0, r);
        }

        [Test]
        public void Move_ToAFreeSpot_Sticks()
        {
            var layout = new ItemLayout();
            layout.Arrange(6, 3, Ids, W, H);

            Assert.IsTrue(layout.Move(6, 3, Ids, W, H, 2, 5, 2));

            GridPacker.Placement[] placed = layout.Arrange(6, 3, Ids, W, H);
            Assert.AreEqual(5, placed[2].Column);
            Assert.AreEqual(2, placed[2].Row);
        }

        [Test]
        public void Move_OntoAnotherItem_IsRefused_AndNothingMoves()
        {
            var layout = new ItemLayout();
            layout.Arrange(6, 3, Ids, W, H);

            Assert.IsFalse(layout.Move(6, 3, Ids, W, H, 2, 1, 0), "the longsword covers columns 0-3 of row 0");
            Assert.IsTrue(layout.TryGet("holy_water", out int c, out int r));
            Assert.AreEqual(0, c);
            Assert.AreEqual(1, r);
        }

        [Test]
        public void Move_OverItsOwnOldSpot_IsAllowed()
        {
            // One row of seven: longsword 0-3, lockpick 4-5, column 6 free.
            string[] ids = { "longsword", "lockpick" };
            int[] w = { 4, 2 }, h = { 1, 1 };
            var layout = new ItemLayout();
            layout.Arrange(7, 1, ids, w, h);

            Assert.IsTrue(layout.Move(7, 1, ids, w, h, 1, 5, 0), "a nudge right overlaps only the lockpick's own old cell");
        }

        [Test]
        public void Move_PartlyOffTheGrid_IsRefused()
        {
            var layout = new ItemLayout();
            layout.Arrange(6, 3, Ids, W, H);

            Assert.IsFalse(layout.Move(6, 3, Ids, W, H, 0, 3, 2));
        }

        [Test]
        public void Fits_NewItem_NeedsAFreeSpotAroundThePlacedOnes()
        {
            var layout = new ItemLayout();
            // A 4 x 2 grid with a 1 x 1 sat in the middle of each row: no 4 x 1 run is left.
            layout.Set("a", 1, 0);
            layout.Set("b", 2, 1);

            Assert.IsFalse(layout.Fits(4, 2, new[] { "a", "b", "pole" }, new[] { 1, 1, 4 }, new[] { 1, 1, 1 }, "pole"));
            Assert.IsTrue(layout.Fits(4, 2, new[] { "a", "b", "cup" }, new[] { 1, 1, 1 }, new[] { 1, 1, 1 }, "cup"));
        }

        [Test]
        public void EncodeDecode_RoundTrips()
        {
            var layout = new ItemLayout();
            layout.Set("longsword", 0, 0);
            layout.Set("holy_water", 7, 4);

            ItemLayout back = ItemLayout.Decode(layout.Encode());

            Assert.IsTrue(back.TryGet("holy_water", out int c, out int r));
            Assert.AreEqual(7, c);
            Assert.AreEqual(4, r);
            Assert.AreEqual(2, back.Count);
        }

        [Test]
        public void AThingOnItsSide_LiesSo_AfterSavingAndLoading()
        {
            var layout = new ItemLayout();
            layout.Arrange(6, 5, Ids, W, H);
            Assert.IsTrue(layout.Move(6, 5, Ids, W, H, 0, 5, 1, turned: true), "four long, it stands in the last column");

            ItemLayout back = ItemLayout.Decode(layout.Encode());

            Assert.IsTrue(back.IsTurned("longsword"));
            Assert.IsFalse(back.IsTurned("lockpick"), "nothing else was turned");
            GridPacker.Placement sword = back.Arrange(6, 5, Ids, W, H)[0];
            Assert.AreEqual((5, 1, 1, 4), (sword.Column, sword.Row, sword.Width, sword.Height));
        }

        [Test]
        public void Move_ThatTurnsAThing_IsRefused_WhereItWouldHangOverTheEdge()
        {
            var layout = new ItemLayout();
            layout.Arrange(6, 3, Ids, W, H);

            Assert.IsFalse(layout.Move(6, 3, Ids, W, H, 0, 5, 0, turned: true), "four high, in three rows");

            Assert.IsFalse(layout.IsTurned("longsword"));
            Assert.IsTrue(layout.Move(6, 3, Ids, W, H, 2, 5, 2, turned: true));
            Assert.IsFalse(layout.IsTurned("holy_water"), "what is as wide as it is high has no side to lie on");
        }

        [Test]
        public void Decode_Garbage_GivesWhatItCanRead()
        {
            ItemLayout back = ItemLayout.Decode("longsword=1.2,bad,=3.4,x=a.b,,cup=2.0,y=1.2.z,z=1.2.t.4");
            Assert.AreEqual(2, back.Count);
            Assert.IsTrue(back.TryGet("cup", out int c, out _));
            Assert.AreEqual(2, c);
            Assert.AreEqual(0, ItemLayout.Decode(null).Count);
        }

        [Test]
        public void Arrange_WithoutRecording_LeavesTheLayoutAlone()
        {
            var layout = new ItemLayout();
            layout.Arrange(6, 3, Ids, W, H, record: false);
            Assert.AreEqual(0, layout.Count);
        }

        [Test]
        public void Arrange_KeepsSpotsOfItemsNotShownNow()
        {
            var layout = new ItemLayout();
            layout.Set("ring", 5, 2);
            layout.Arrange(6, 3, Ids, W, H);
            Assert.IsTrue(layout.TryGet("ring", out _, out _), "the ring comes back to its spot later");
        }
    }
}
