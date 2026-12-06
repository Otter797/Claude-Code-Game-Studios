using Gravelight.Config;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Who sells what, and how many cells an item takes.</summary>
    public class MerchantConfigTests
    {
        private ShopConfig _shop;
        private RaidConfig _raid;

        [SetUp]
        public void SetUp()
        {
            _shop = ScriptableObject.CreateInstance<ShopConfig>();
            _raid = ScriptableObject.CreateInstance<RaidConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_shop);
            Object.DestroyImmediate(_raid);
        }

        [Test]
        public void EveryShopItem_IsSoldByExactlyOneMerchant()
        {
            foreach (ItemOffer offer in _shop.Items)
            {
                int sellers = 0;
                for (int m = 0; m < _shop.Merchants.Length; m++)
                    if (_shop.WaresOf(m).Exists(o => o.ItemId == offer.ItemId)) sellers++;
                Assert.AreEqual(1, sellers, offer.ItemId);
            }
        }

        [Test]
        public void ItemNoMerchantLists_GoesToTheFirstWaresMerchant()
        {
            _shop.Items = new[] { new ItemOffer("longsword", 80), new ItemOffer("odd_thing", 5) };
            _shop.Merchants = new[]
            {
                new Merchant("Mott", "Fence", "", MerchantKind.Fence, null),
                new Merchant("Hale", "Quartermaster", "", MerchantKind.Wares, null, "longsword"),
            };

            Assert.IsEmpty(_shop.WaresOf(0), "the fence sells nothing");
            Assert.AreEqual(new[] { "longsword", "odd_thing" }, _shop.WaresOf(1).ConvertAll(o => o.ItemId).ToArray());
        }

        [Test]
        public void WaresOf_BadIndex_IsEmpty()
        {
            Assert.IsEmpty(_shop.WaresOf(-1));
            Assert.IsEmpty(_shop.WaresOf(99));
        }

        [Test]
        public void SizeOf_ListedItem_IsItsBlock_UnlistedIsOneCell()
        {
            _raid.SizeOf("longsword", out int w, out int h);
            Assert.AreEqual(4, w);
            Assert.AreEqual(1, h);
            _raid.SizeOf("holy_water", out w, out h);
            Assert.AreEqual(1, w);
            Assert.AreEqual(1, h);
        }

        [Test]
        public void DefaultBag_HoldsTheBiggestKitTogether()
        {
            // Every class weapon and long tool at once still packs into the bag.
            string[] kit = { "longsword", "longbow", "arrows", "pry_bar", "lockpick", "disarm_kit", "holy_water", "reagents", "ritual_candles" };
            var widths = new int[kit.Length];
            var heights = new int[kit.Length];
            for (int i = 0; i < kit.Length; i++) _raid.SizeOf(kit[i], out widths[i], out heights[i]);
            Assert.IsTrue(Gravelight.Core.GridPacker.Fits(_raid.BagColumns, _raid.BagRows, widths, heights));
        }
    }
}
