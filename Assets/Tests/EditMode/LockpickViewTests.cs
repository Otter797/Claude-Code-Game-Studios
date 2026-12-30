using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.EditorTools;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The lock that is picked, as the screen shows it.</summary>
    public sealed class LockpickViewTests
    {
        private const string Config = "Assets/Gravelight/Config/LockpickConfig.asset";

        private GameObject _root;
        private LockpickView _view;
        private LockpickPictures _pictures;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root", typeof(RectTransform), typeof(Canvas));
            _pictures = AssetDatabase.LoadAssetAtPath<LockpickConfig>(Config).Pictures;
            _view = new LockpickView((RectTransform)_root.transform, _pictures, Vector2.zero);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        // A picture's holder: what it hangs on, and turns about.
        private Transform Holder(string picture) => _root.GetComponentsInChildren<Image>(true).Single(i => i.name == picture).transform.parent;

        // How much of the screen at a point, measured from the middle of the keyhole, a picture covers as it was taken, 0..1.
        private static float Covered(Sprite sprite, Rect place, Vector2 at)
        {
            var picture = new Texture2D(2, 2);
            picture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite)));
            float there = picture.GetPixelBilinear((at.x - place.x) / place.width, (at.y - place.y) / place.height).a;
            Object.DestroyImmediate(picture);
            return there;
        }

        [TestCase(0f, -1f, 0f)]
        [TestCase(0.5f, 0f, 1f)]
        [TestCase(1f, 1f, 0f)]
        public void ThePick_PointsWhereItIsHeld(float swing, float right, float up)
        {
            _view.Draw(swing, 0f, false, 0f);

            Assert.That(Vector2.Distance(Holder("PickBody").up, new Vector2(right, up)), Is.LessThan(0.001f));
        }

        [Test]
        public void AsTheLockGives_TheRoseWithItsHoleAndTheWrenchTurnWithTheClock_AndNothingElseDoes()
        {
            _view.Draw(0.3f, 0f, false, 0f);
            Dictionary<Transform, Quaternion> before = _root.GetComponentsInChildren<Image>(true).ToDictionary(i => i.transform, i => i.transform.rotation);

            _view.Draw(0.3f, 1f, false, 0f);

            string[] turned = before.Where(b => Quaternion.Angle(b.Value, b.Key.rotation) > 1f).Select(b => b.Key.name).ToArray();
            CollectionAssert.AreEquivalent(new[] { "RoseFace", "Cuts", "WrenchBody", "WrenchShadowBody" }, turned);
            Assert.That(Vector2.Distance(Holder("WrenchBody").up, Vector2.right), Is.LessThan(0.001f), "a quarter with the clock");
        }

        // It once stood beside the hole as soon as the lock gave.
        [TestCase(0f)]
        [TestCase(0.5f)]
        [TestCase(1f)]
        public void ThePick_StandsInTheKeyhole_HoweverFarItHasTurned(float turn)
        {
            _view.Draw(0.7f, turn, false, 0f);

            Vector2 at = Holder("Cuts").InverseTransformPoint(Holder("PickBody").position);
            foreach (Vector2 beside in new[] { Vector2.zero, Vector2.left, Vector2.right, Vector2.up, Vector2.down })
            {
                Vector2 point = at + beside * (ChestLock.HoleRadius - 4f);
                Assert.Greater(Covered(_pictures.Cuts, LockpickView.RosePlace, point), 0.95f, $"the hole at {point}");
                Assert.Less(Covered(_pictures.Rose, LockpickView.RosePlace, point), 0.05f, $"the brass at {point}");
            }
        }

        [Test]
        public void TheWrench_IsInTheSlot_AndHangsOutOfIt()
        {
            var inside = new Vector2(0f, 12f - ChestLock.HoleFoot);
            var below = new Vector2(0f, -ChestLock.HoleFoot - 12f);

            Assert.Greater(Covered(_pictures.Wrench, LockpickView.WrenchPlace, inside), 0.95f, "in the slot");
            Assert.Greater(Covered(_pictures.Cuts, LockpickView.RosePlace, inside), 0.95f, "the slot");
            Assert.Greater(Covered(_pictures.Wrench, LockpickView.WrenchPlace, below), 0.95f, "under the slot");
            Assert.Less(Covered(_pictures.Cuts, LockpickView.RosePlace, below), 0.05f, "the brass under the slot");
        }

        // It once lay on the flower too, and made it pale.
        [Test]
        public void TheLight_LiesOnTheBrass_AndNotOnWhatIsCutIntoIt()
        {
            List<string> drawn = _root.GetComponentsInChildren<Image>(true).Select(i => i.name).ToList();
            Assert.Less(drawn.IndexOf("RoseFace"), drawn.IndexOf("RoseLight"), "the light is over the brass");
            Assert.Less(drawn.IndexOf("RoseLight"), drawn.IndexOf("Cuts"), "and under what is cut into it");

            Assert.Greater(Covered(_pictures.Cuts, LockpickView.RosePlace, new Vector2(0f, 69f)), 0.95f, "a leaf of the flower");
            Assert.Less(Covered(_pictures.Cuts, LockpickView.RosePlace, new Vector2(30f, 52f)), 0.05f, "the brass between two leaves");
        }

        [TestCase(0f)]
        [TestCase(0.25f)]
        [TestCase(0.5f)]
        [TestCase(1f)]
        public void Shadows_FallAwayFromTheLight_WhichComesFromTheTopLeft(float swing)
        {
            _view.Draw(swing, swing, false, 0f);

            foreach ((string thing, string shadow, float end) in new[] { ("PickBody", "PickShadowBody", LockpickView.PickReach), ("WrenchBody", "WrenchShadowBody", LockpickView.WrenchPlace.y) })
            {
                Vector2 falls = Holder(shadow).TransformPoint(0f, end, 0f) - Holder(thing).TransformPoint(0f, end, 0f);
                Assert.Greater(falls.x, 5f, thing + ": to the right");
                Assert.Less(falls.y, -5f, thing + ": down");
            }
            Assert.That(Vector2.Distance(Holder("PickShadowBody").position, Holder("PickBody").position), Is.LessThan(0.001f), "the pick's begins where it goes into the lock");
        }

        [Test]
        public void ABrokenPick_IsGone_AndSoIsItsShadow()
        {
            _view.Draw(0.5f, 0.2f, true, 0f);
            Assert.IsFalse(Holder("PickBody").gameObject.activeSelf || Holder("PickShadowBody").gameObject.activeSelf);

            _view.Draw(0.5f, 0.2f, false, 0f);
            Assert.IsTrue(Holder("PickBody").gameObject.activeSelf && Holder("PickShadowBody").gameObject.activeSelf);
        }

        [Test]
        public void WhileItIsForced_ThePickShakesInTheLock_AndThePlateStaysStill()
        {
            const float shake = 6f;
            Vector3 plate = Holder("Plate").position, rose = Holder("RoseFace").position;
            float most = 0f;
            for (int i = 0; i < 40; i++)
            {
                _view.Draw(0.5f, 0.2f, false, shake);
                most = Mathf.Max(most, Holder("PickBody").localPosition.magnitude);
                Assert.AreEqual(plate, Holder("Plate").position);
                Assert.AreEqual(rose, Holder("RoseFace").position);
            }
            Assert.That(most, Is.InRange(1f, shake + 0.001f));
        }

        [Test]
        public void EveryPicture_IsThere_AndIsNotStretched()
        {
            Rect Wider(Rect of) => new Rect(0f, 0f, of.width + 2f * LockpickView.ShadowRoom, of.height + 2f * LockpickView.ShadowRoom);
            foreach ((string what, Sprite sprite, Rect place) in new[]
            {
                ("front", _pictures.Front, LockpickView.FrontPlace), ("rose", _pictures.Rose, LockpickView.RosePlace), ("what is cut into it", _pictures.Cuts, LockpickView.RosePlace),
                ("wrench", _pictures.Wrench, LockpickView.WrenchPlace), ("pick", _pictures.Pick, LockpickView.PickPlace),
                ("wrench's shadow", _pictures.WrenchShadow, Wider(LockpickView.WrenchPlace)), ("pick's shadow", _pictures.PickShadow, Wider(LockpickView.PickPlace)),
            })
            {
                Assert.IsNotNull(sprite, what);
                Assert.That(sprite.rect.width / sprite.rect.height, Is.EqualTo(place.width / place.height).Within(0.005f), what);
            }
        }

        [Test]
        public void TheScreen_ShowsThePickWhereTheLockHasIt()
        {
            var config = ScriptableObject.CreateInstance<LockpickConfig>();
            var minigame = _root.AddComponent<LockpickMinigame>();
            Object.DestroyImmediate(_root.transform.GetChild(0).gameObject);   // the lock that SetUp hung there
            minigame.Configure(config, (RectTransform)_root.transform);
            var model = new LockpickModel(config.ToSettings(), 90f);
            model.SetPickAngle(45f);

            minigame.Begin(model, () => false, () => 3, () => { });

            Assert.That(Vector2.Distance(Holder("PickBody").up, new Vector2(-1f, 1f).normalized), Is.LessThan(0.001f), "a quarter of the way from the left");
            Object.DestroyImmediate(config);
        }
    }
}
