using System.Linq;
using Gravelight.Loot;
using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Keys and what they do, and the small shapes of the fight's display.</summary>
    public sealed class HintKeysTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("HintKeysTest", typeof(RectTransform));

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private string[] Said(string name) => _root.GetComponentsInChildren<Text>().Where(t => t.name == name).Select(t => t.text).ToArray();

        // "Mouse: ...   LMB: ..." stood there as one grey line before (2026-12-31).
        [Test]
        public void AMinigamesHint_HasEachKeyInAFrameOfItsOwn()
        {
            var view = new MinigameView((RectTransform)_root.transform);
            view.SetVisible(true);
            view.Begin("A ward", "Watch the runes first   Mouse: choose one   LMB: touch it   RMB: leave");
            CollectionAssert.AreEqual(new[] { "Mouse", "Click", "Right click" }, Said("Name"));
            CollectionAssert.AreEqual(new[] { "Watch the runes first", "choose one", "touch it", "leave" }, Said("Does"));
        }

        [Test]
        public void KeysInARow_FollowEachOther_AndTheRowIsAsWideAsTheyAre()
        {
            RectTransform row = MenuKit.Keys((RectTransform)_root.transform, "Keys", 0f, 0f, TextAnchor.MiddleLeft, "", "First of all", "A", "", "D", "turn", "Esc", "leave");
            float at = -1f;
            foreach (RectTransform part in row)
            {
                Assert.Greater(part.anchoredPosition.x, at, part.name);
                Text words = part.GetComponent<Text>();
                at = part.anchoredPosition.x + (words != null ? words.preferredWidth : part.sizeDelta.x);
            }
            Assert.AreEqual(row.sizeDelta.x, at, 2f);
        }

        // The words of the skull at the left began at the very edge of the screen (2026-12-31).
        [Test]
        public void WordsBesideAThing_StayClearOfTheSidesOfTheScreen([Values(-1f, 0f, 1f)] float side)
        {
            var picture = new RenderTexture(1600, 900, 0);
            var eye = new GameObject("HintKeysEye").AddComponent<Camera>();
            try
            {
                eye.targetTexture = picture;
                var canvas = _root.AddComponent<Canvas>();
                (canvas.renderMode, canvas.worldCamera, canvas.planeDistance) = (RenderMode.ScreenSpaceCamera, eye, 1f);
                RectTransform screen = UiKit.MakeImage((RectTransform)_root.transform, "Screen", Color.clear).rectTransform;
                UiKit.Stretch(screen);
                Canvas.ForceUpdateCanvases();
                Text words = UiKit.MakeText(screen, "Words", 23, TextAnchor.UpperCenter, Color.white);
                words.text = "\u201CThe flame is not in the Knight.\u201D";
                // At the side of what the eye sees, or in the middle of it.
                Vector3 thing = eye.ViewportToWorldPoint(new Vector3(0.5f + side * 0.47f, 0.4f, 3f));
                foreach (float wide in new[] { 0f, 420f })
                {
                    MinigameView.WriteAt(words, eye, thing, new Vector2(0.5f, 1f), wide);
                    float middle = words.rectTransform.anchoredPosition.x, half = words.preferredWidth * 0.5f, edge = screen.rect.width * 0.5f;
                    Assert.Greater(half, 60f, "there are words");
                    Assert.LessOrEqual(Mathf.Abs(middle) + half, edge - 20f, $"all of it can be read ({wide} wide)");
                    if (side == 0f) Assert.AreEqual(0f, middle, 1f, "with room on both sides it stays where the thing is");
                    else Assert.Greater(middle * side, edge - half - 40f, "and no further from the thing than it has to be");
                }
            }
            finally
            {
                eye.targetTexture = null;
                Object.DestroyImmediate(eye.gameObject);
                Object.DestroyImmediate(picture);
            }
        }

        // On a small screen words are a little wider for their height: a key's frame stood on the words before it (2026-12-31).
        [Test]
        public void KeysInARow_StandClearOfEachOther_AndStayWhereTheyAre_OnASmallerScreen([Values(TextAnchor.MiddleLeft, TextAnchor.MiddleCenter, TextAnchor.MiddleRight)] TextAnchor side)
        {
            var canvas = _root.AddComponent<Canvas>();
            canvas.scaleFactor = 1f;
            RectTransform row = MenuKit.Keys((RectTransform)_root.transform, "Keys", 700f, 0f, side, "Mouse", "swing with the purse", "Click", "close your hand as the purse swings over it", "Right click", "leave");
            float share = side == TextAnchor.MiddleLeft ? 0f : side == TextAnchor.MiddleCenter ? 0.5f : 1f, wide = row.sizeDelta.x;
            Assert.AreEqual(700f, row.anchoredPosition.x + share * wide, 1f, "it is where it was asked for");
            foreach (float scale in new[] { 0.4f, 0.5f, 0.67f, 1.33f })
            {
                canvas.scaleFactor = scale;
                row.GetComponent<KeyRow>().Arrange();
                float free = -1f;
                foreach (RectTransform part in row)
                {
                    Assert.Greater(part.anchoredPosition.x, free, $"{part.name} at {scale}");
                    Text words = part.GetComponent<Text>();
                    free = part.anchoredPosition.x + (words != null ? words.preferredWidth : part.sizeDelta.x);
                }
                Assert.AreEqual(700f, row.anchoredPosition.x + share * row.sizeDelta.x, 1f, $"it stays there at {scale}");
            }
        }

        [Test]
        public void TheArcOfABlow_LiesOnItsCircle_ThickInItsMiddleAndSharpAtItsEnds()
        {
            const float radius = 190f, wide = 170f, thick = 13f;
            Sprite arc = UiShapes.Arc(radius, new Vector2(wide, thick), out Rect place);
            Assert.AreSame(arc, UiShapes.Arc(radius, new Vector2(wide, thick), out _), "painted once");
            Assert.AreEqual(0f, place.center.x, 0.5f);
            Assert.AreEqual(thick, High(arc, place, 0f), 1.5f, "in its middle");
            Assert.That(High(arc, place, wide * 0.25f), Is.InRange(thick * 0.5f, thick * 0.95f), "half way to its end");
            Assert.Less(High(arc, place, wide * 0.48f), 3f, "near its end");
            float middle = place.yMin + Middle(arc, place, 0f);
            Assert.AreEqual(radius, middle, 1f, "as far from what it lies round as asked");
        }

        // How much of the picture is painted, straight up at so far from its middle, and where the middle of that is.
        private static float High(Sprite arc, Rect place, float right)
        {
            float sum = 0f;
            for (int y = 0; y < arc.texture.height; y++) sum += At(arc, place, right, y);
            return sum * place.height / arc.texture.height;
        }

        private static float Middle(Sprite arc, Rect place, float right)
        {
            float sum = 0f, weighed = 0f;
            for (int y = 0; y < arc.texture.height; y++)
            {
                float a = At(arc, place, right, y);
                (sum, weighed) = (sum + a, weighed + a * (y + 0.5f));
            }
            return weighed / sum * place.height / arc.texture.height;
        }

        private static float At(Sprite arc, Rect place, float right, int y) => arc.texture.GetPixel(Mathf.RoundToInt((right - place.xMin) / place.width * arc.texture.width), y).a;
    }
}
