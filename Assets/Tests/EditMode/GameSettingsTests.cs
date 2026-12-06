using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    public class GameSettingsTests
    {
        [Test]
        public void Step_MovesByOneStep_AndStopsAtTheEnds()
        {
            Assert.AreEqual(80f, GameSettings.Step(75f, 5f, 60f, 100f, +1), 0.0001f);
            Assert.AreEqual(100f, GameSettings.Step(100f, 5f, 60f, 100f, +1), 0.0001f);
            Assert.AreEqual(60f, GameSettings.Step(60f, 5f, 60f, 100f, -1), 0.0001f);
        }

        [Test]
        public void Step_SnapsOddValuesBackToTheGrid()
        {
            Assert.AreEqual(1.05f, GameSettings.Step(1.01f, 0.05f, 0.25f, 3f, +1), 0.0001f);
        }

        [Test]
        public void Clamp_FixesOutOfRangeAndBrokenValues()
        {
            var s = new GameSettings { Sensitivity = 50f, FieldOfView = float.NaN, MasterVolume = -1f, Quality = 9 };
            s.Clamp(3);
            Assert.AreEqual(GameSettings.MaxSensitivity, s.Sensitivity);
            Assert.AreEqual(75f, s.FieldOfView, "NaN falls back to the default");
            Assert.AreEqual(0f, s.MasterVolume);
            Assert.AreEqual(2, s.Quality);
        }

        [Test]
        public void NeedsNativeSize_OnlyAStretchedFullscreen()
        {
            Assert.IsTrue(GameSettings.NeedsNativeSize(true, 1600, 900, 1920, 1080), "a saved 1600x900 stretched over a 1080p screen");
            Assert.IsFalse(GameSettings.NeedsNativeSize(true, 1920, 1080, 1920, 1080), "already sharp");
            Assert.IsFalse(GameSettings.NeedsNativeSize(false, 1600, 900, 1920, 1080), "a window keeps its size");
            Assert.IsFalse(GameSettings.NeedsNativeSize(true, 1600, 900, 0, 0), "display size unknown");
        }

        [Test]
        public void CycleQuality_WrapsBothWays_FromTheProjectDefault()
        {
            Assert.AreEqual(2, GameSettings.CycleQuality(-1, 1, 3, +1), "default 1, next is 2");
            Assert.AreEqual(0, GameSettings.CycleQuality(2, 1, 3, +1), "wraps forward");
            Assert.AreEqual(2, GameSettings.CycleQuality(0, 1, 3, -1), "wraps back");
            Assert.AreEqual(-1, GameSettings.CycleQuality(0, 0, 0, +1), "no levels");
        }
    }
}
