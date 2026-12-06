using Gravelight.Config;
using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Every item the player can carry has a small picture for the inventory.</summary>
    public sealed class ItemArtTests
    {
        [Test]
        public void Icon_ForEveryItemTheShopSells_IsPainted()
        {
            var shop = ScriptableObject.CreateInstance<ShopConfig>();
            try
            {
                foreach (ItemOffer offer in shop.Items)
                    Assert.IsNotNull(ItemArt.Icon(offer.ItemId), $"no picture for '{offer.ItemId}'");
            }
            finally { Object.DestroyImmediate(shop); }
        }

        [Test]
        public void Icon_ForTheCursedRelic_IsPainted()
        {
            Assert.IsNotNull(ItemArt.Icon("cursed_relic"));
        }

        [Test]
        public void Icon_IsNotBlank()
        {
            foreach (string id in ItemArt.Known)
            {
                Texture2D tex = ItemArt.Icon(id).texture;
                int painted = 0;
                foreach (Color32 px in tex.GetPixels32()) if (px.a > 128) painted++;
                Assert.Greater(painted, 150, $"'{id}' is almost empty");
            }
        }

        [Test]
        public void Icon_ForTheSameItem_IsPaintedOnce()
        {
            Assert.AreSame(ItemArt.Icon("lockpick"), ItemArt.Icon("lockpick"));
        }

        [Test]
        public void Icon_ForAnUnknownItem_IsNull()
        {
            Assert.IsNull(ItemArt.Icon("old_boot"));
            Assert.IsNull(ItemArt.Icon(null));
        }
    }
}
