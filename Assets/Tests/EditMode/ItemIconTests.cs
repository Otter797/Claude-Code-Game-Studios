using Gravelight.Config;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Gear and relics show a photo of their model in the inventory, like the treasures.</summary>
    public sealed class ItemIconTests
    {
        private const string RaidPath = "Assets/Gravelight/Config/RaidConfig.asset";
        private const string ShopPath = "Assets/Gravelight/Config/ShopConfig.asset";

        [Test]
        public void IconFor_EveryItemTheShopSellsAndBothRelics_IsAPhoto()
        {
            var raid = UnityEditor.AssetDatabase.LoadAssetAtPath<RaidConfig>(RaidPath);
            var shop = UnityEditor.AssetDatabase.LoadAssetAtPath<ShopConfig>(ShopPath);
            Assert.IsNotNull(raid, RaidPath);
            Assert.IsNotNull(shop, ShopPath);

            foreach (ItemOffer offer in shop.Items)
            {
                // Weapons still waiting for a model (design/combat-movesets.md section 5) show a painting.
                if (raid.ModelFor(offer.ItemId) == null && raid.IconFor(offer.ItemId) == null)
                    Assert.IsNotNull(Gravelight.UI.ItemArt.Icon(offer.ItemId), $"no photo or painting for '{offer.ItemId}'");
                else
                    Assert.IsNotNull(raid.IconFor(offer.ItemId), $"no photo for '{offer.ItemId}'");
            }
            Assert.IsNotNull(raid.IconFor("legendary_relic"), "no photo for the legendary relic");
            Assert.IsNotNull(raid.IconFor("cursed_relic"), "no photo for the cursed relic");
        }

        [Test]
        public void IconFor_ATreasure_IsItsOwnPicture()
        {
            var raid = ScriptableObject.CreateInstance<RaidConfig>();
            Sprite own = MakeSprite(), other = MakeSprite();
            try
            {
                TreasureItem dice = raid.LooseTreasures[0];
                dice.Icon = own;
                raid.LooseTreasures[0] = dice;
                raid.ItemIcons = new[] { new ItemIcon { ItemId = dice.ItemId, Icon = other } };

                Assert.AreSame(own, raid.IconFor(dice.ItemId));
            }
            finally { Destroy(raid, own, other); }
        }

        [Test]
        public void IconFor_AnItemInTheList_IsThatPicture()
        {
            var raid = ScriptableObject.CreateInstance<RaidConfig>();
            Sprite photo = MakeSprite();
            try
            {
                raid.ItemIcons = new[] { new ItemIcon { ItemId = "lockpick", Icon = photo } };

                Assert.AreSame(photo, raid.IconFor("lockpick"));
            }
            finally { Destroy(raid, photo); }
        }

        [Test]
        public void IconFor_AnUnknownOrEmptyId_IsNull()
        {
            var raid = ScriptableObject.CreateInstance<RaidConfig>();
            try
            {
                Assert.IsNull(raid.IconFor("old_boot"));
                Assert.IsNull(raid.IconFor(null));
            }
            finally { Destroy(raid); }
        }

        private static Sprite MakeSprite()
        {
            var tex = new Texture2D(2, 2);
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
        }

        private static void Destroy(params Object[] objects)
        {
            foreach (Object o in objects)
            {
                if (o is Sprite s && s.texture != null) Object.DestroyImmediate(s.texture);
                Object.DestroyImmediate(o);
            }
        }
    }
}
