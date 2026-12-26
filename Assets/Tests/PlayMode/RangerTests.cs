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
    /// <summary>The ranger's longbow, five skills and Light Step in a fresh arena (bandits never attack).</summary>
    public class RangerTests
    {
        private const float Tolerance = 0.01f;

        private ArenaRefs _arena;
        private ArenaConfigs _configs;
        private ClassConfig _ranger;
        private BowConfig _bow;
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
                RangerSkills = ScriptableObject.CreateInstance<RangerSkillsConfig>(),
                Perks = ScriptableObject.CreateInstance<PerkConfig>(),
            };
            _configs.Fighter.MaxHealth = 100000f;
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Bandit.MaxHealth = 1000f;
            _configs.Arena.Pillars = new Vector2[0];
            _configs.Arena.PlayerSpawn = Vector3.zero;
            _bow = ScriptableObject.CreateInstance<BowConfig>();
            _bow.Gravity = 0f;   // straight shots so hits do not depend on range
            _ranger = ScriptableObject.CreateInstance<ClassConfig>();
            _ranger.Class = PlayerClass.Ranger;
            _ranger.Weapon = _configs.Longsword;
            _ranger.Bow = _bow;
            _configs.Roster.Classes = new[] { _ranger };
        }

        [TearDown]
        public void TearDown()
        {
            if (_arena?.Root != null) Object.Destroy(_arena.Root);
            foreach (WolfCompanion w in Object.FindObjectsByType<WolfCompanion>(FindObjectsSortMode.None)) Object.Destroy(w.gameObject);
            foreach (SnareTrap t in Object.FindObjectsByType<SnareTrap>(FindObjectsSortMode.None)) Object.Destroy(t.gameObject);
            foreach (VolleyRain v in Object.FindObjectsByType<VolleyRain>(FindObjectsSortMode.None)) Object.Destroy(v.gameObject);
            foreach (Object o in new Object[]
                     {
                         _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena,
                         _configs.Hud, _configs.Roster, _configs.RangerSkills, _configs.Perks, _ranger, _bow,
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
            _caster.ApplyClass(_ranger, skills, perks ?? new PerkId[0]);
        }

        private float Lost(int i) => _arena.Bandits[i].Health.Max - _arena.Bandits[i].Health.Current;

        private IEnumerator DrawAndLoose(float seconds)
        {
            _input.AttackHeld = true;
            yield return new WaitForSeconds(seconds);
            _input.AttackHeld = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Bow_FullDraw_HitsForFullDamage_RmbDoesNotBlock()
        {
            Build(new[] { new Vector3(0f, 0f, 8f) }, new SkillId[0]);
            yield return null;
            Assert.IsTrue(_arena.Player.GetComponent<RangedAttack>().enabled);
            Assert.IsFalse(_arena.Player.Sword.enabled, "the bow replaces the sword");

            _input.BlockHeld = true;
            yield return null;
            Assert.IsFalse(_arena.Player.IsBlocking, "RMB aims instead of blocking");
            _input.BlockHeld = false;

            yield return DrawAndLoose(_bow.DrawTime + 0.2f);
            float start = Time.time;
            while (Lost(0) <= 0f && Time.time - start < 2f) yield return null;
            // Loosed from the eyes at a bandit as tall as the player: it lands in the head.
            Assert.AreEqual(HitZone.Head, _arena.Bandits[0].LastHitZone);
            Assert.AreEqual(_bow.MaxDamage * _configs.Bandit.ZoneDamage.Head, Lost(0), Tolerance);
        }

        [UnityTest]
        public IEnumerator Bow_TooShortADraw_LoosesNothing()
        {
            Build(new[] { new Vector3(0f, 0f, 8f) }, new SkillId[0]);
            yield return null;
            yield return DrawAndLoose(_bow.DrawTime * _bow.MinDraw * 0.3f);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0f, Lost(0));
        }

        [UnityTest]
        public IEnumerator Volley_WoundsEnemiesInTheArea_WithoutStagger()
        {
            _configs.Bandit.DetectionRadius = 1f;   // they stay put under the arrows
            Build(new[] { new Vector3(0f, 0f, 8f), new Vector3(1.5f, 0f, 8.5f) }, new[] { SkillId.Volley });
            yield return null;
            _input.PressSkill(0);
            yield return null;
            yield return null;
            VolleyRain rain = _caster.Find<VolleySkill>().LastVolley;
            string landed = rain != null ? rain.transform.position.ToString() : "none";
            string aim = Physics.SphereCast(_arena.Player.Eyes.position, 0.3f, _arena.Player.Eyes.forward, out RaycastHit ah, 25f)
                ? $"{ah.collider.name} at {ah.point} d {ah.distance:0.00}" : "nothing";
            RangerSkillsConfig t = _configs.RangerSkills;
            yield return new WaitForSeconds(t.VolleyDelay + t.VolleyWaveInterval * (t.VolleyWaves - 1) + 0.3f);
            var volley = _caster.Find<VolleySkill>();
            string info = $"landed {landed}, aim now {aim}, eyes {_arena.Player.Eyes.position} fwd {_arena.Player.Eyes.forward}; volley {(volley.LastVolley != null ? volley.LastVolley.transform.position.ToString() : "gone")}, cooldown {volley.Cooldown.Remaining:0.0}, " +
                          $"bandits {_arena.Bandits[0].transform.position} lost {Lost(0)} / {_arena.Bandits[1].transform.position} lost {Lost(1)}, living {BanditAI.Living.Count}";
            Assert.Greater(Lost(0), 0f, info);
            Assert.Greater(Lost(1), 0f, info);
            Assert.AreNotEqual(BanditAI.State.Stagger, _arena.Bandits[0].CurrentState);
        }

        [UnityTest]
        public IEnumerator HuntersMark_MarkedEnemyTakesMoreDamage()
        {
            Build(new[] { new Vector3(0f, 0f, 8f) }, new[] { SkillId.HuntersMark });
            yield return null;
            _input.PressSkill(0);
            yield return null;
            yield return null;
            BanditAI target = _arena.Bandits[0];
            Assert.IsTrue(target.IsMarked);
            const float hit = 20f;
            target.ReceiveHit(new Hit(hit, _arena.Player.transform.position, _arena.Player.gameObject));
            Assert.AreEqual(hit * _configs.RangerSkills.MarkDamageTaken, Lost(0), Tolerance);
        }

        [UnityTest]
        public IEnumerator SnareTrap_RootsTheFirstEnemyToStepInIt()
        {
            Build(new[] { new Vector3(0f, 0f, 6f) }, new[] { SkillId.SnareTrap });
            yield return null;
            _input.PressSkill(0);
            yield return null;
            var snare = _caster.Find<SnareTrapSkill>().LastTrap;
            // Step back so the bandit has to cross the snare to reach the ranger.
            var cc = _arena.Player.GetComponent<CharacterController>();
            cc.enabled = false;
            _arena.Player.transform.position = new Vector3(0f, 0f, -6f);
            cc.enabled = true;
            BanditAI bandit = _arena.Bandits[0];
            bandit.Alert();
            float start = Time.time;
            while (!bandit.IsRooted && Time.time - start < 4f) yield return null;
            Assert.IsTrue(bandit.IsRooted, "the bandit walked into the snare");
            Vector3 at = bandit.transform.position;
            yield return new WaitForSeconds(_configs.RangerSkills.SnareRoot * 0.5f);
            Assert.Less(Vector3.Distance(at, bandit.transform.position), 0.2f, "rooted in place");
            Assert.IsTrue(snare == null, "the snare is spent");
        }

        [UnityTest]
        public IEnumerator Wolf_RunsToAnEnemyAndBites()
        {
            Build(new[] { new Vector3(0f, 0f, 6f) }, new[] { SkillId.WolfCompanion });
            yield return null;
            _arena.Bandits[0].Alert();
            _input.PressSkill(0);
            yield return new WaitForSeconds(2.5f);
            WolfCompanion wolf = _caster.Find<WolfCompanionSkill>().LastWolf;
            Assert.IsNotNull(wolf);
            Assert.Greater(wolf.Bites, 0);
            Assert.Greater(Lost(0), 0f);
        }

        [UnityTest]
        public IEnumerator Disengage_LeapsBack_AndLoosesAnArrow()
        {
            Build(new[] { new Vector3(0f, 0f, 9f) }, new[] { SkillId.Disengage });
            yield return null;
            ArrowProjectile arrow = null;
            _arena.Player.GetComponent<RangedAttack>().OnLoosed += a => arrow = a;
            _input.PressSkill(0);
            yield return new WaitForSeconds(0.6f);
            var disengage = _caster.Find<DisengageSkill>();
            Assert.Less(_arena.Player.transform.position.z, -_configs.RangerSkills.DisengageDistance * 0.7f, "leapt back");
            Assert.IsTrue(disengage.LastShotLoosed);
            Vector3 arrowAt = arrow != null ? arrow.transform.position : Vector3.zero;
            Vector3 arrowDir = arrow != null ? arrow.transform.forward : Vector3.zero;
            float start = Time.time;
            while (Lost(0) <= 0f && Time.time - start < 2f) yield return null;
            Assert.Greater(Lost(0), 0f, $"the arrow hit (arrow at {arrowAt} heading {arrowDir}, player {_arena.Player.transform.position}, bandit {_arena.Bandits[0].transform.position})");
        }

        [UnityTest]
        public IEnumerator RangerRaid_TakesArrowsFromTheStash_EachShotUsesOne()
        {
            const int raidArrows = 20;
            _ranger.Playable = true;
            _ranger.WeaponItemId = "longbow";
            _ranger.ExtraLoadout = new[] { new ItemCount("arrows", raidArrows) };
            _ranger.StarterExtras = new[] { new ItemCount("arrows", 60) };
            _configs.Raid = ScriptableObject.CreateInstance<RaidConfig>();
            _configs.Lockpick = ScriptableObject.CreateInstance<LockpickConfig>();
            _configs.Raid.Chests = new ChestSpot[0];
            Build(new[] { new Vector3(0f, 0f, 8f) }, new SkillId[0]);
            Raid.RaidSession raid = _arena.Raid;
            Assert.IsTrue(raid.BeginEphemeralRaid(PlayerClass.Ranger), "the starter stash holds a longbow and arrows");
            _arena.Player.SetInput(_input);
            yield return null;
            Assert.AreEqual(raidArrows, raid.Carry.Gear.Count("arrows"));
            Assert.AreEqual(1, raid.Carry.Gear.Count("longbow"));

            yield return DrawAndLoose(_bow.DrawTime + 0.1f);
            Assert.AreEqual(raidArrows - 1, raid.Carry.Gear.Count("arrows"));
            Object.Destroy(_configs.Raid);
            Object.Destroy(_configs.Lockpick);
        }

        [UnityTest]
        public IEnumerator LightStep_EnemiesNoticeYouFromCloser()
        {
            // Inside the normal detection radius but outside the Light Step one.
            float d = _configs.Bandit.DetectionRadius * (_configs.Perks.LightStepDetection + 1f) * 0.5f;
            Build(new[] { new Vector3(0f, 0f, d) }, new SkillId[0], new[] { PerkId.LightStep });
            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(_arena.Bandits[0].IsAware);
        }
    }
}
