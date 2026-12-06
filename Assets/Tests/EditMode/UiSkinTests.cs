using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The shared steel-and-brass look: its pictures exist, keep their borders, and are painted once.</summary>
    public sealed class UiSkinTests
    {
        [Test]
        public void Font_IsAlwaysThere()
        {
            Assert.IsNotNull(UiSkin.Font);
        }

        [Test]
        public void PlatePanelAndTrough_HaveABorderToSlice()
        {
            foreach (Sprite framed in new[] { UiSkin.Plate, UiSkin.Panel, UiSkin.Trough })
                Assert.Greater(framed.border.x, 0f, framed.texture.width + " px sprite has no border");
        }

        [Test]
        public void Pictures_ArePaintedOnce()
        {
            Assert.AreSame(UiSkin.Plate, UiSkin.Plate);
            Assert.AreSame(UiSkin.Backdrop, UiSkin.Backdrop);
        }

        [Test]
        public void Plate_IsPaleInTheMiddle_SoAButtonColourTintsIt()
        {
            Texture2D tex = UiSkin.Plate.texture;

            Color middle = tex.GetPixel(tex.width / 2, tex.height / 2);

            Assert.Greater(middle.r, 0.5f);
            Assert.AreEqual(1f, middle.a, 0.01f);
        }

        [Test]
        public void Panel_IsClearAtItsCorners_AndSolidOnItsBand()
        {
            Texture2D tex = UiSkin.Panel.texture;

            Assert.Less(tex.GetPixel(0, 0).a, 0.2f);
            Assert.AreEqual(1f, tex.GetPixel(tex.width / 2, 4).a, 0.01f);
        }

        [Test]
        public void Apply_ASpriteWithABorder_IsSliced()
        {
            var go = new GameObject("img", typeof(RectTransform), typeof(Image));
            try
            {
                Image image = UiSkin.Apply(go.GetComponent<Image>(), UiSkin.Panel);

                Assert.AreEqual(Image.Type.Sliced, image.type);
                Assert.AreSame(UiSkin.Panel, image.sprite);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void MakeButton_WearsThePlate()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                Button button = UiKit.MakeButton((RectTransform)root.transform, "B", Vector2.zero, Vector2.zero, new Vector2(100f, 40f), 20, out Text label);

                Assert.AreSame(UiSkin.Plate, button.GetComponent<Image>().sprite);
                Assert.AreSame(UiSkin.Font, label.font);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
