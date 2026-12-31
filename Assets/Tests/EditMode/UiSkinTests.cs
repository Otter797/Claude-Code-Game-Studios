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
        public void Font_IsImFell_HeadingsInSmallCapitals()
        {
            StringAssert.Contains("IMFeENrm", UiSkin.Font.name, "body text in IM Fell English");
            StringAssert.Contains("IMFeENsc", UiSkin.FontFor(UiSkin.HeadingSize).name, "headings in its small capitals");
            Assert.AreSame(UiSkin.Font, UiSkin.FontFor(UiSkin.HeadingSize - 1), "smaller text is body text");

            var root = new GameObject("Root", typeof(RectTransform)).GetComponent<RectTransform>();
            try
            {
                Assert.AreSame(UiSkin.HeadingFont, UiKit.MakeText(root, "Title", 40, TextAnchor.MiddleCenter, Color.white).font);
                Assert.AreSame(UiSkin.Font, UiKit.MakeText(root, "Note", 16, TextAnchor.MiddleCenter, Color.white).font);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        // With eight bits the veil of the pause menu went from black to a twentieth of white in one step (2026-12-31).
        [Test]
        public void Veil_ThinsOutOfTheDark_WithoutAnEdge()
        {
            Texture2D veil = MenuArt.Veil(true, 0f, 0.97f, 0.36f, 0.93f, 0.62f, 0.72f, 1f, 0.6f).texture;
            float last = Through(veil, 0);
            Assert.Less(last, 0.02f, "as good as black on the left");
            for (int x = 1; x < veil.width; x++)
            {
                float now = Through(veil, x);
                Assert.AreEqual(last, now, 0.01f, "at " + x);
                last = now;
            }
            Assert.AreEqual(0.4f, last, 0.005f, "on the right");
        }

        // How bright something white looks behind it.
        private static float Through(Texture2D veil, int x) => Mathf.LinearToGammaSpace(1f - veil.GetPixel(x, 0).a);

        [Test]
        public void MakeButton_WideIsTheCarvedBarScaledToItsHeight_TallIsAStoneCard_SmallIsAPlate()
        {
            var root = new GameObject("Root", typeof(RectTransform)).GetComponent<RectTransform>();
            try
            {
                Image wide = UiKit.MakeButton(root, "Wide", Vector2.zero, Vector2.zero, new Vector2(400f, 46f), 24, out _).GetComponent<Image>();
                Image tall = UiKit.MakeButton(root, "Tall", Vector2.zero, Vector2.zero, new Vector2(300f, 118f), 20, out _).GetComponent<Image>();
                Image small = UiKit.MakeButton(root, "Small", Vector2.zero, Vector2.zero, new Vector2(50f, 44f), 26, out _).GetComponent<Image>();

                Assert.IsNotNull(FlareArt.Bar, "the buttons sheet is in Resources");
                Assert.AreSame(FlareArt.Bar, wide.sprite);
                Assert.AreEqual(Image.Type.Sliced, wide.type);
                Assert.AreEqual(FlareArt.BarHeight / 46f, wide.pixelsPerUnitMultiplier, 1e-4f, "the bar's points scaled to the button, not squashed");
                Assert.AreSame(FlareArt.Card, tall.sprite);
                Assert.AreEqual(Image.Type.Tiled, tall.type);
                Assert.AreSame(UiSkin.Plate, small.sprite);
                Color mid = FlareArt.Bar.texture.GetPixel(FlareArt.Bar.texture.width / 2, FlareArt.BarHeight / 2);
                Assert.AreEqual(mid.r, mid.b, 0.01f, "grey, so the button's colour tints it");
                Assert.Greater(mid.r, 0.3f, "and light enough to show the tint");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        [Test]
        public void PlatePanelAndTrough_HaveABorderToSlice()
        {
            foreach (Sprite framed in new[] { UiSkin.Plate, UiSkin.Panel, UiSkin.Trough })
                Assert.Greater(framed.border.x, 0f, framed.texture.width + " px sprite has no border");
        }

        [Test]
        public void Panel_IsWarmTexturedStoneInADarkFrame_DrawnTiled()
        {
            Sprite panel = UiSkin.Panel;
            Texture2D tex = panel.texture;
            int n = tex.width, b = (int)panel.border.x;

            Color band = tex.GetPixel(12, n / 2);        // in the left side of the frame
            Color outside = tex.GetPixel(0, n / 2);
            float sum = 0f, sumSq = 0f, warm = 0f;
            const int samples = 64;
            int span = n - 2 * b - 16;
            for (int i = 0; i < samples; i++)
            {
                Color c = tex.GetPixel(b + 8 + i * 37 % span, b + 8 + i * 53 % span);
                float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                sum += lum;
                sumSq += lum * lum;
                warm += c.r - c.b;
            }
            float mean = sum / samples, spread = Mathf.Sqrt(Mathf.Max(0f, sumSq / samples - mean * mean));
            var image = new GameObject("Probe", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            UiSkin.Apply(image, panel);

            Assert.Greater(band.a, 0.9f, "the frame is solid");
            Assert.Less(band.r + band.g + band.b, 0.9f, "and dark");
            Assert.Less(outside.a, 0.1f, "nothing outside the frame");
            Assert.Greater(spread, 0.006f, "the floor has the stone's grain, not a flat fill");
            Assert.Greater(warm, 0f, "the stone is warm, not the texture's blue-grey");
            Assert.AreEqual(Image.Type.Tiled, image.type, "tiled, so the stone is never stretched");
            Object.DestroyImmediate(image.gameObject);
        }

        [Test]
        public void FitIcon_ALongPictureLiesCornerToCorner_ASquareOneFillsTheSlot()
        {
            const float box = 92f;
            var wideTex = new Texture2D(400, 100);
            var squareTex = new Texture2D(100, 100);
            Sprite wide = Sprite.Create(wideTex, new Rect(0f, 0f, 400f, 100f), new Vector2(0.5f, 0.5f));
            Sprite square = Sprite.Create(squareTex, new Rect(0f, 0f, 100f, 100f), new Vector2(0.5f, 0.5f));
            var icon = new GameObject("Icon", typeof(RectTransform)).GetComponent<RectTransform>();
            try
            {
                InventoryScreen.FitIcon(icon, wide, box);
                Assert.AreEqual(45f, icon.localEulerAngles.z, 0.01f, "laid corner to corner");
                Assert.AreEqual(4f, icon.sizeDelta.x / icon.sizeDelta.y, 0.01f, "in its own shape");
                Assert.Greater(icon.sizeDelta.x, box, "longer than the slot is wide");
                Assert.LessOrEqual((icon.sizeDelta.x + icon.sizeDelta.y) / Mathf.Sqrt(2f), box + 0.5f, "and still inside it");

                InventoryScreen.FitIcon(icon, square, box);
                Assert.AreEqual(0f, icon.localEulerAngles.z, 0.01f);
                Assert.AreEqual(new Vector2(box, box), icon.sizeDelta);
            }
            finally
            {
                Object.DestroyImmediate(icon.gameObject);
                Object.DestroyImmediate(wideTex);
                Object.DestroyImmediate(squareTex);
            }
        }

        [Test]
        public void ItemPictures_HaveAClearBackground_AndAreBrightEnoughToRead()
        {
            string[] files = System.IO.Directory.GetFiles("Assets/Gravelight/Icons", "*.png", System.IO.SearchOption.AllDirectories);
            Assert.Greater(files.Length, 20, "the gear, relic and treasure pictures");
            foreach (string file in files)
            {
                var tex = new Texture2D(2, 2);
                try
                {
                    Assert.IsTrue(tex.LoadImage(System.IO.File.ReadAllBytes(file)), file);
                    Color32[] px = tex.GetPixels32();
                    int w = tex.width, h = tex.height;
                    foreach (int corner in new[] { 0, w - 1, (h - 1) * w, h * w - 1 })
                        Assert.Less(px[corner].a, 8, file + ": the background shows through, not a photo backdrop");
                    var lums = new System.Collections.Generic.List<float>();
                    foreach (Color32 p in px)
                        if (p.a > 200) lums.Add((0.2126f * p.r + 0.7152f * p.g + 0.0722f * p.b) / 255f);
                    Assert.Greater(lums.Count, w * h / 50, file + ": the item fills its picture");
                    lums.Sort();
                    Assert.Greater(lums[(int)(lums.Count * 0.9f)], 0.55f, file + ": its bright parts read on a dark slot");
                }
                finally { Object.DestroyImmediate(tex); }
            }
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
                Image image = UiSkin.Apply(go.GetComponent<Image>(), UiSkin.Plate);

                Assert.AreEqual(Image.Type.Sliced, image.type);
                Assert.AreSame(UiSkin.Plate, image.sprite);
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
