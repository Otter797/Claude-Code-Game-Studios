using System.Collections;
using Gravelight.Combat;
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
    /// <summary>The wizard's Fireball, Frost Nova, Chain Lightning, Arcane Ward and Spell Echo in a fresh arena.</summary>
    public class WizardSpellTests
    {
        private const float Tolerance = 0.01f;

        private ArenaRefs _arena;
        private ArenaConfigs _configs;
        private ClassConfig _wizard;
        private ScriptedFighterInput _input;
        private SkillCaster _caster;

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
                WizardSpells = ScriptableObject.CreateInstance<WizardSpellsConfig>(),
                Perks = ScriptableObject.CreateInstance<PerkConfig>(),
            };
            _configs.Fighter.MaxHealth = 100000f;
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Bandit.MaxHealth = 1000f;   // survive every spell so damage can be measured
            _configs.Arena.Pillars = new Vector2[0];
            _configs.Arena.PlayerSpawn = Vector3.zero;
            _wizard = ScriptableObject.CreateInstance<ClassConfig>();
            _wizard.Class = PlayerClass.Wizard;
            _wizard.Weapon = _configs.Longsword;
            _wizard.UsesMana = true;
            _wizard.MaxMana = 1000f;
            _configs.Roster.Classes = new[] { _wizard };
        }

        [TearDown]
        public void TearDown()
        {
            if (_arena?.Root != null) Object.Destroy(_arena.Root);
            foreach (Object o in new Object[]
                     {
                         _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena,
                         _configs.Hud, _configs.Roster, _configs.WizardSpells, _configs.Perks, _wizard,
                     })
                Object.Destroy(o);
        }

        private void Build(Vector3[] bandits, SkillId[] skills, PerkId[] perks = null)
        {
            _configs.Arena.BanditSpawns = bandits;
            _arena = ArenaBuilder.Build(_configs, default);
            _input = new ScriptedFighterInput();
            _arena.Player.SetInput(_input);
            _arena.Player.SetViewAngles(0f, 0f);
            _caster = _arena.Player.GetComponent<SkillCaster>();
            _caster.ApplyClass(_wizard, skills, perks ?? new PerkId[0]);
        }

        private float Lost(int i) => _arena.Bandits[i].Health.Max - _arena.Bandits[i].Health.Current;

        [UnityTest]
        public IEnumerator Fireball_FliesAndBurstsOnTheEnemyAhead()
        {
            Build(new[] { new Vector3(0f, 0f, 8f) }, new[] { SkillId.Fireball });
            yield return null;
            _input.PressSkill(0);
            float start = Time.time;
            while (Lost(0) <= 0f && Time.time - start < 2f) yield return null;
            Assert.AreEqual(_configs.WizardSpells.FireballDamage, Lost(0), Tolerance);
        }

        [UnityTest]
        public IEnumerator FrostNova_FreezesAdjacentEnemiesInPlace()
        {
            Build(new[] { new Vector3(1.5f, 0f, 1.5f), new Vector3(-1.5f, 0f, 1.5f), new Vector3(0f, 0f, 9f) }, new[] { SkillId.FrostNova });
            yield return null;
            _input.PressSkill(0);
            yield return null;
            yield return null;
            BanditAI near = _arena.Bandits[0];
            Assert.IsTrue(near.IsFrozen);
            Assert.IsTrue(_arena.Bandits[1].IsFrozen);
            Assert.IsFalse(_arena.Bandits[2].IsFrozen, "too far to freeze");
            Assert.AreEqual(_configs.WizardSpells.FrostDamage, Lost(0), Tolerance);

            Vector3 at = near.transform.position;
            yield return new WaitForSeconds(_configs.WizardSpells.FrostFreeze * 0.6f);
            Assert.Less(Vector3.Distance(at, near.transform.position), 0.15f, "frozen in place");
        }

        [UnityTest]
        public IEnumerator ChainLightning_JumpsThroughThreeEnemies_LosingDamage()
        {
            Build(new[] { new Vector3(0f, 0f, 6f), new Vector3(3f, 0f, 7f), new Vector3(6f, 0f, 8f), new Vector3(-9f, 0f, 9f) }, new[] { SkillId.ChainLightning });
            yield return null;
            _input.PressSkill(0);
            yield return null;
            yield return null;
            WizardSpellsConfig t = _configs.WizardSpells;
            Assert.AreEqual(t.LightningDamage, Lost(0), Tolerance);
            Assert.AreEqual(t.LightningDamage * t.LightningFalloff, Lost(1), Tolerance);
            Assert.AreEqual(t.LightningDamage * t.LightningFalloff * t.LightningFalloff, Lost(2), Tolerance);
            Assert.AreEqual(0f, Lost(3), "out of reach of the chain");
        }

        [UnityTest]
        public IEnumerator ArcaneWard_AbsorbsDamageBeforeHealth()
        {
            Build(new Vector3[0], new[] { SkillId.ArcaneWard });
            yield return null;
            _input.PressSkill(0);
            yield return null;
            yield return null;
            FighterController player = _arena.Player;
            float before = player.Health.Current;
            float ward = _configs.WizardSpells.WardAmount;
            player.ReceiveHit(new Hit(ward - 10f, player.transform.position + Vector3.forward, null));
            Assert.AreEqual(before, player.Health.Current, Tolerance, "fully absorbed");
            player.ReceiveHit(new Hit(30f, player.transform.position + Vector3.forward, null));
            Assert.AreEqual(before - 20f, player.Health.Current, Tolerance, "the rest of the ward soaks 10 of 30");
        }

        [UnityTest]
        public IEnumerator SpellEcho_CastsAgainForFree()
        {
            _configs.Perks.SpellEchoChance = 1f;
            Build(new[] { new Vector3(0f, 0f, 8f) }, new[] { SkillId.Fireball }, new[] { PerkId.SpellEcho });
            yield return null;
            float mana = _caster.Mana.Current;
            _input.PressSkill(0);
            yield return new WaitForSeconds(_configs.WizardSpells.EchoDelay + 0.8f);
            var fireball = _caster.Find<FireballSpell>();
            Assert.AreEqual(1, fireball.EchoCount);
            Assert.AreEqual(_configs.WizardSpells.FireballDamage * 2f, Lost(0), Tolerance, "both fireballs hit");
            Assert.AreEqual(mana - _configs.WizardSpells.FireballMana, _caster.Mana.Current, 1f, "the echo is free");
        }
    }
}
