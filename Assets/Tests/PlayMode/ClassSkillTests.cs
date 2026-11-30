using System.Collections;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Skills;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// Vanish and Blink in a fresh step-1 arena (no pillars): engaged bandits lose an invisible
    /// rogue and attacking reveals them; Blink stops short of a wall and costs mana.
    /// </summary>
    public class ClassSkillTests
    {
        private const float BlinkRange = 8f;
        private const float BlinkMana = 25f;
        private const float WallInnerZ = 12f;   // default ArenaConfig.RoomSize 24 x 24

        private ArenaRefs _arena;
        private ArenaConfigs _configs;
        private ClassConfig _rogue;
        private ClassConfig _wizard;
        private ScriptedFighterInput _input;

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
                Roster = ScriptableObject.CreateInstance<ClassRoster>(),
                Vanish = ScriptableObject.CreateInstance<VanishConfig>(),
                Blink = ScriptableObject.CreateInstance<BlinkConfig>(),
            };
            _configs.Fighter.MaxHealth = 100000f;
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Arena.Pillars = new Vector2[0];
            _configs.Blink.Range = BlinkRange;
            _configs.Blink.ManaCost = BlinkMana;

            _rogue = ScriptableObject.CreateInstance<ClassConfig>();
            _rogue.Class = PlayerClass.Rogue;
            _rogue.Weapon = _configs.Longsword;
            _rogue.DefaultSkills = new[] { SkillId.Vanish };
            _wizard = ScriptableObject.CreateInstance<ClassConfig>();
            _wizard.Class = PlayerClass.Wizard;
            _wizard.Weapon = _configs.Longsword;
            _wizard.UsesMana = true;
            _wizard.DefaultSkills = new[] { SkillId.Blink };
            _configs.Roster.Classes = new[] { _rogue, _wizard };
        }

        [TearDown]
        public void TearDown()
        {
            if (_arena?.Root != null) Object.Destroy(_arena.Root);
            foreach (Object o in new Object[]
                     {
                         _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena,
                         _configs.Hud, _configs.Roster, _configs.Vanish, _configs.Blink, _rogue, _wizard,
                     })
                Object.Destroy(o);
        }

        private SkillCaster Build(Vector3 spawn, Vector3[] bandits, ClassConfig cls)
        {
            _configs.Arena.PlayerSpawn = spawn;
            _configs.Arena.BanditSpawns = bandits;
            _arena = ArenaBuilder.Build(_configs, default);
            _input = new ScriptedFighterInput();
            _arena.Player.SetInput(_input);
            _arena.Player.SetViewAngles(0f, 0f);
            var caster = _arena.Player.GetComponent<SkillCaster>();
            caster.ApplyClass(cls);
            return caster;
        }

        [UnityTest]
        public IEnumerator Vanish_EngagedBandits_LoseThePlayer_AttackReveals()
        {
            SkillCaster caster = Build(Vector3.zero,
                new[] { new Vector3(-2f, 0f, 3f), new Vector3(0f, 0f, 3.5f), new Vector3(2f, 0f, 3f) }, _rogue);
            FighterController player = _arena.Player;
            float start = Time.time;
            while (player.EngagedCount < 3 && Time.time - start < 4f) yield return null;
            Assert.AreEqual(3, player.EngagedCount, "bandits should engage first");

            _input.PressSkill(0);
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(player.IsHidden);
            Assert.AreEqual(0, player.EngagedCount, "no bandit can engage an invisible rogue");

            var vanish = caster.Find<VanishSkill>();
            _input.PressAttack();
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(player.IsHidden, "attacking reveals");
            Assert.Greater(vanish.Cooldown.Remaining, 0f);
        }

        [UnityTest]
        public IEnumerator Blink_TowardWall_StopsShortOfIt_AndCostsMana()
        {
            SkillCaster caster = Build(new Vector3(0f, 0f, 7f), new Vector3[0], _wizard);
            yield return null;
            float manaBefore = caster.Mana.Current;

            _input.PressSkill(0);
            yield return null;
            yield return null;

            float z = _arena.Player.transform.position.z;
            float radius = _arena.Player.GetComponent<CharacterController>().radius;
            Assert.Less(z, WallInnerZ - radius, "the body must stay out of the wall");
            Assert.Greater(z, WallInnerZ - radius - 0.6f, "the blink should get close to the wall");
            Assert.AreEqual(manaBefore - BlinkMana, caster.Mana.Current, 1f);
        }

        [UnityTest]
        public IEnumerator Blink_ClearPath_TravelsFullRange()
        {
            Build(new Vector3(0f, 0f, -9f), new Vector3[0], _wizard);
            yield return null;
            _input.PressSkill(0);
            yield return null;
            yield return null;
            Assert.AreEqual(-9f + BlinkRange, _arena.Player.transform.position.z, 0.1f);
        }
    }
}
