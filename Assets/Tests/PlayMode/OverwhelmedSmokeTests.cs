using System.Collections;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// Builds a fresh step-1 arena at runtime and checks the systems work together:
    /// bandits engage, the 4th engaged bandit makes the player Overwhelmed (regen stops,
    /// HUD indicator shows), and killing one ends it.
    /// </summary>
    public class OverwhelmedSmokeTests
    {
        private ArenaRefs _arena;
        private ArenaConfigs _configs;

        [SetUp]
        public void SetUp()
        {
            _configs = new ArenaConfigs
            {
                Fighter = ScriptableObject.CreateInstance<FighterConfig>(),
                Longsword = ScriptableObject.CreateInstance<LongswordConfig>(),
                Bandit = ScriptableObject.CreateInstance<BanditConfig>(),
                Overwhelmed = ScriptableObject.CreateInstance<OverwhelmedConfig>(),
                Arena = ScriptableObject.CreateInstance<ArenaConfig>(),
                Hud = ScriptableObject.CreateInstance<HudConfig>(),
            };
            _configs.Fighter.MaxHealth = 100000f;        // survive the whole test
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f); // circle, never attack
            _configs.Arena.PlayerSpawn = Vector3.zero;
            _configs.Arena.BanditSpawns = new[]
            {
                new Vector3(-2f, 0f, 3f), new Vector3(0f, 0f, 3.5f), new Vector3(2f, 0f, 3f),
            };
            _configs.Arena.ExtraBanditSpawns = new[] { new Vector3(3f, 0f, 0f) };
            _configs.Arena.Pillars = new Vector2[0];

            _arena = ArenaBuilder.Build(_configs, default);
            _arena.Player.SetInput(new ScriptedFighterInput());
        }

        [TearDown]
        public void TearDown()
        {
            if (_arena?.Root != null) Object.Destroy(_arena.Root);
            Object.Destroy(_configs.Fighter);
            Object.Destroy(_configs.Longsword);
            Object.Destroy(_configs.Bandit);
            Object.Destroy(_configs.Overwhelmed);
            Object.Destroy(_configs.Arena);
            Object.Destroy(_configs.Hud);
        }

        [Test]
        public void PlayerCamera_SmoothsItsEdges()
        {
            Camera cam = _arena.Root.GetComponentInChildren<Camera>();
            var hd = cam.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
            Assert.IsNotNull(hd, "HDRP's camera data, without which there is no anti-aliasing");
            Assert.AreEqual(UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing, hd.antialiasing);
        }

        [UnityTest]
        public IEnumerator ThreeBandits_Engage_NotOverwhelmed()
        {
            yield return WaitFrames(30);

            Assert.AreEqual(3, _arena.Player.EngagedCount);
            Assert.IsFalse(_arena.Player.IsOverwhelmed);
        }

        [UnityTest]
        public IEnumerator FourthBandit_MakesPlayerOverwhelmed_AndStopsRegen()
        {
            yield return WaitFrames(30);
            BanditAI fourth = _arena.Session.SpawnExtraBandit();
            yield return WaitFrames(30);

            Assert.AreEqual(4, _arena.Player.EngagedCount);
            Assert.IsTrue(_arena.Player.IsOverwhelmed);
            Assert.IsTrue(_arena.Hud.IsOverwhelmedShown, "HUD shows the Overwhelmed indicator.");

            _arena.Player.Stamina.Drain(50f);
            float before = _arena.Player.Stamina.Current;
            yield return new WaitForSeconds(_configs.Fighter.StaminaRegenDelay + 0.5f);
            Assert.AreEqual(before, _arena.Player.Stamina.Current, 0.01f, "No stamina regen while Overwhelmed.");

            fourth.ReceiveHit(new Hit(10000f, _arena.Player.transform.position, _arena.Player.gameObject));
            yield return WaitFrames(5);

            Assert.IsTrue(fourth.IsDead);
            Assert.AreEqual(3, _arena.Player.EngagedCount);
            Assert.IsFalse(_arena.Player.IsOverwhelmed);
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(_arena.Player.Stamina.Current, before, "Regen resumes when back to three.");
        }

        private static IEnumerator WaitFrames(int frames)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }
    }
}
