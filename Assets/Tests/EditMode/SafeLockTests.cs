using System.Collections.Generic;
using System.Linq;
using Gravelight.Core;
using Gravelight.Loot;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The strongbox's lock: a dial that turns with the mouse, ticks, and clicks on the number.</summary>
    public sealed class SafeLockTests
    {
        private const int DialSize = 40;
        private const float PerPixel = 0.1f;
        private static readonly int[] Combination = { 5, 30, 12 };

        private GameObject _root;
        private MinigameView _view;
        private SafeGame _game;
        private List<MinigameSound> _sounds;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root", typeof(RectTransform), typeof(Canvas));
            _view = new MinigameView((RectTransform)_root.transform);
            _game = new SafeGame(new SafeDialModel(Combination, DialSize), PerPixel);
            _sounds = new List<MinigameSound>();
            _view.SoundRequested += _sounds.Add;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private void Turn(float pixels) => _game.Tick(0f, new MinigameInputFrame { Pointer = new Vector2(pixels, 0f) }, null, _view);
        private void Press() => _game.Tick(0f, new MinigameInputFrame { Primary = true }, null, _view);

        [Test]
        public void Position_BetweenNumbers_IsTheUnroundedDial()
        {
            var dial = new SafeDialModel(Combination, DialSize);

            dial.Turn(2.4f);

            Assert.That(dial.Position, Is.EqualTo(2.4f).Within(0.0001f));
            Assert.AreEqual(2, dial.Current);
        }

        [Test]
        public void Turn_ByTenNumbers_TurnsTheDialAQuarter()
        {
            Turn(10f / PerPixel);

            Assert.That(Mathf.Abs(_game.Picture.DialAngle), Is.EqualTo(90f).Within(0.5f));
        }

        // The light comes from where it comes from: only what turns on the box turns on the screen.
        [Test]
        public void Turn_TurnsTheDialAndItsHandle_AndNeitherTheirLightNorTheBox()
        {
            Turn(0f);
            Dictionary<Transform, Quaternion> before = _root.GetComponentsInChildren<UnityEngine.UI.Image>(true).ToDictionary(i => i.transform, i => i.transform.rotation);

            Turn(10f / PerPixel);

            string[] turned = before.Where(b => Quaternion.Angle(b.Value, b.Key.rotation) > 1f).Select(b => b.Key.name).Distinct().ToArray();
            CollectionAssert.AreEquivalent(new[] { "Face", "Shadow", "HandleBody" }, turned);
        }

        [Test]
        public void Turn_PastAnOrdinaryNumber_Ticks()
        {
            Turn(2f / PerPixel);

            CollectionAssert.AreEqual(new[] { MinigameSound.DialTick }, _sounds);
        }

        [Test]
        public void Turn_OntoTheCombinationNumber_Clicks()
        {
            Turn(Combination[0] / PerPixel);

            CollectionAssert.AreEqual(new[] { MinigameSound.DialClick }, _sounds);
        }

        [Test]
        public void Turn_WithinTheSameNumber_IsSilent()
        {
            Turn(0.2f / PerPixel);

            CollectionAssert.IsEmpty(_sounds);
        }

        [Test]
        public void Confirm_OnTheNumber_DrawsABoltBack()
        {
            Turn(Combination[0] / PerPixel);
            _sounds.Clear();

            Press();

            Assert.AreEqual(1, _game.Picture.BoltsHome);
            CollectionAssert.AreEqual(new[] { MinigameSound.Set }, _sounds);
        }

        [Test]
        public void Confirm_OnAWrongNumber_DropsEveryBolt()
        {
            Turn(Combination[0] / PerPixel);
            Press();
            Turn(3f / PerPixel);
            _sounds.Clear();

            Press();

            Assert.AreEqual(0, _game.Picture.BoltsHome);
            CollectionAssert.AreEqual(new[] { MinigameSound.Reset }, _sounds);
        }
    }
}
