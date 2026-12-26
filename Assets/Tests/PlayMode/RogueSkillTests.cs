using System.Collections;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Skills;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>The rogue's Shadowstep, Smoke Bomb, Poisoned Blades and Caltrops in a fresh arena (bandits never attack).</summary>
    public class RogueSkillTests
    {
        private ArenaRefs _arena;
        private ArenaConfigs _configs;
        private ClassConfig _rogue;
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
                RogueSkills = ScriptableObject.CreateInstance<RogueSkillsConfig>(),
            };
            _configs.Fighter.MaxHealth = 100000f;
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Arena.Pillars = new Vector2[0];
            _configs.Arena.PlayerSpawn = Vector3.zero;
            _rogue = ScriptableObject.CreateInstance<ClassConfig>();
            _rogue.Class = PlayerClass.Rogue;
            _rogue.Weapon = _configs.Longsword;
            _configs.Roster.Classes = new[] { _rogue };
        }

        [TearDown]
        public void TearDown()
        {
            if (_arena?.Root != null) Object.Destroy(_arena.Root);
            foreach (GroundZone z in Object.FindObjectsByType<GroundZone>(FindObjectsSortMode.None)) Object.Destroy(z.gameObject);
            foreach (Object o in new Object[]
                     {
                         _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena,
                         _configs.Hud, _configs.Roster, _configs.RogueSkills, _rogue,
                     })
                Object.Destroy(o);
        }

        private void Build(Vector3[] bandits, params SkillId[] skills)
        {
            _configs.Arena.BanditSpawns = bandits;
            _arena = ArenaBuilder.Build(_configs, default);
            _input = new ScriptedFighterInput();
            _arena.Player.SetInput(_input);
            _arena.Player.SetViewAngles(0f, 0f);
            _arena.Player.GetComponent<SkillCaster>().ApplyClass(_rogue, skills, new PerkId[0]);
        }

        [UnityTest]
        public IEnumerator Shadowstep_LandsBehindTheTarget_FacingIt()
        {
            Build(new[] { new Vector3(0f, 0f, 6f) }, SkillId.Shadowstep);
            yield return null;
            BanditAI target = _arena.Bandits[0];
            _input.PressSkill(0);
            yield return null;
            yield return null;

            Vector3 fromTarget = _arena.Player.transform.position - target.transform.position;
            fromTarget.y = 0f;
            Assert.Greater(Vector3.Angle(target.transform.forward, fromTarget), 110f, "the rogue is behind the target");
            Assert.Less(fromTarget.magnitude, _configs.RogueSkills.ShadowstepBehind + 0.6f);
            Vector3 toTarget = -fromTarget;
            Assert.Less(Vector3.Angle(_arena.Player.transform.forward, toTarget), 15f, "facing the target's back");
        }

        [UnityTest]
        public IEnumerator SmokeBomb_EngagedBanditsInsideLoseThePlayer()
        {
            Build(new[] { new Vector3(-1.5f, 0f, 2.5f), new Vector3(0f, 0f, 3f), new Vector3(1.5f, 0f, 2.5f) }, SkillId.SmokeBomb);
            FighterController player = _arena.Player;
            float start = Time.time;
            while (player.EngagedCount < 3 && Time.time - start < 4f) yield return null;
            Assert.AreEqual(3, player.EngagedCount);

            _input.PressSkill(0);
            yield return new WaitForSeconds(0.6f);
            string detail = $"zones {GroundZone.All.Count}";
            foreach (GroundZone z in GroundZone.All) detail += $" at {z.transform.position} r {z.Radius}";
            foreach (BanditAI b in _arena.Bandits) detail += $" | bandit {b.transform.position} sees {b.CanSeeTarget} state {b.CurrentState}";
            detail += $" | player {player.transform.position}";
            Assert.AreEqual(0, player.EngagedCount, "nobody sees through the smoke: " + detail);
            Assert.IsFalse(_arena.Bandits[1].CanSeeTarget);
        }

        [UnityTest]
        public IEnumerator PoisonedBlades_HitPoisons_DamageKeepsComing()
        {
            Build(new[] { new Vector3(0f, 0f, 1.2f) }, SkillId.PoisonedBlades);
            yield return null;
            BanditAI bandit = _arena.Bandits[0];
            // Inside the drawn blade's reach, held still.
            var cc = bandit.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            bandit.transform.SetPositionAndRotation(new Vector3(0f, bandit.transform.position.y, _arena.Player.Sword.Reach - 0.3f), Quaternion.LookRotation(Vector3.back));
            if (cc != null) cc.enabled = true;
            bandit.Freeze(30f);
            Physics.SyncTransforms();
            _input.PressSkill(0);
            yield return null;
            _input.PressAttack();
            float start = Time.time;
            while (!bandit.IsPoisoned && Time.time - start < 2f) yield return null;
            Assert.IsTrue(bandit.IsPoisoned, "the hit poisoned the bandit");

            float afterHit = bandit.Health.Current;
            yield return new WaitForSeconds(1f);
            Assert.Less(bandit.Health.Current, afterHit - _configs.RogueSkills.PoisonDamagePerSecond * 0.5f, "poison keeps dealing damage");
        }

        [UnityTest]
        public IEnumerator Caltrops_SlowEnemiesInsideThePatchOnly()
        {
            Build(new Vector3[0], SkillId.Caltrops);
            yield return null;
            _input.PressSkill(0);
            yield return null;
            Vector3 feet = _arena.Player.transform.position;
            Assert.AreEqual(_configs.RogueSkills.CaltropsSlow, GroundZone.SpeedFactorAt(feet), 0.001f);
            Assert.AreEqual(1f, GroundZone.SpeedFactorAt(feet + Vector3.right * (_configs.RogueSkills.CaltropsRadius + 0.5f)));
        }
    }
}
