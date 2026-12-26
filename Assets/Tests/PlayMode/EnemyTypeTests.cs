using System.Collections;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>Step 5 enemy types: shields, bolts, senses, grabs, fire weakness and armour, in a fresh arena.</summary>
    public class EnemyTypeTests
    {
        private const float Tolerance = 0.01f;

        private ArenaRefs _arena;
        private ArenaConfigs _configs;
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
            };
            _configs.Fighter.MaxHealth = 1000f;
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);   // passive unless a test says otherwise
            _configs.Bandit.MaxHealth = 1000f;
            _configs.Arena.Pillars = new Vector2[0];
            _configs.Arena.PlayerSpawn = Vector3.zero;
        }

        [TearDown]
        public void TearDown()
        {
            if (_arena?.Root != null) Object.Destroy(_arena.Root);
            foreach (GameObject bolt in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (bolt != null && bolt.name == "EnemyBolt") Object.Destroy(bolt);
            foreach (Object o in new Object[]
                     { _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena, _configs.Hud })
                Object.Destroy(o);
        }

        private BanditAI Build(Vector3 enemy)
        {
            _configs.Arena.BanditSpawns = new[] { enemy };
            _arena = ArenaBuilder.Build(_configs, default);
            _input = new ScriptedFighterInput();
            _arena.Player.SetInput(_input);
            _arena.Player.SetViewAngles(0f, 0f);
            return _arena.Bandits[0];
        }

        private static float Lost(BanditAI b) => b.Health.Max - b.Health.Current;
        private float PlayerLost => _arena.Player.Health.Max - _arena.Player.Health.Current;

        [UnityTest]
        public IEnumerator Skeleton_ShieldBlocksFromTheFrontButNotTheBack()
        {
            _configs.Bandit.Kind = EnemyKind.Skeleton;
            _configs.Bandit.Shield = true;
            _configs.Bandit.BlockChance = 1f;
            BanditAI skeleton = Build(new Vector3(0f, 0f, 4f));
            yield return null;
            skeleton.transform.rotation = Quaternion.LookRotation(Vector3.back);   // facing the player

            skeleton.ReceiveHit(new Hit(20f, Vector3.zero, _arena.Player.gameObject));
            Assert.AreEqual(0f, Lost(skeleton), Tolerance, "a front hit is blocked");
            Assert.AreEqual(1, skeleton.Blocks);
            Assert.AreNotEqual(BanditAI.State.Stagger, skeleton.CurrentState);

            skeleton.ReceiveHit(new Hit(20f, new Vector3(0f, 0f, 8f), _arena.Player.gameObject));
            Assert.AreEqual(20f, Lost(skeleton), Tolerance, "a hit from behind lands");

            float before = Lost(skeleton);
            skeleton.transform.rotation = Quaternion.LookRotation(Vector3.back);
            skeleton.ReceiveHit(new Hit(15f, Vector3.zero, _arena.Player.gameObject, DamageKind.Fire));
            Assert.AreEqual(15f, Lost(skeleton) - before, Tolerance, "spells are not blocked");
        }

        [UnityTest]
        public IEnumerator Cultist_KeepsItsDistanceAndCastsABoltThatHurts()
        {
            _configs.Bandit.Kind = EnemyKind.Cultist;
            _configs.Bandit.Ranged = true;
            _configs.Bandit.RangedPreferredDistance = 8f;
            _configs.Bandit.EngageRadius = 12f;
            _configs.Bandit.BoltDamage = 14f;
            _configs.Bandit.AttackWindup = 0.3f;
            _configs.Bandit.AttackCooldown = new Vector2(0.1f, 0.1f);
            BanditAI cultist = Build(new Vector3(0f, 0f, 10f));
            yield return null;
            cultist.Alert();
            float start = Time.time;
            while (PlayerLost <= 0f && Time.time - start < 6f) yield return null;
            Assert.AreEqual(14f, PlayerLost, Tolerance, "one bolt landed");
            float distance = Vector3.Distance(cultist.transform.position, _arena.Player.transform.position);
            Assert.Greater(distance, 5f, "it cast from range rather than closing to melee");
        }

        [UnityTest]
        public IEnumerator Cultist_SensesAHiddenPlayerUpClose_ABanditDoesNot()
        {
            _configs.Bandit.Kind = EnemyKind.Cultist;
            _configs.Bandit.SenseInvisibleRadius = 6f;
            BanditAI cultist = Build(new Vector3(0f, 0f, 4f));
            _arena.Player.IsHidden = true;
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(cultist.CanSeeTarget, "within 6 m the cultist senses the vanished player");

            cultist.transform.position = new Vector3(0f, 0f, 9f);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(cultist.CanSeeTarget, "beyond its sense radius the player stays hidden");
        }

        [UnityTest]
        public IEnumerator Bandit_CannotSeeAHiddenPlayer()
        {
            BanditAI bandit = Build(new Vector3(0f, 0f, 4f));
            _arena.Player.IsHidden = true;
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(bandit.CanSeeTarget);
        }

        [UnityTest]
        public IEnumerator DamageIndicator_PointsAtTheAttacker_AndFollowsThePlayersTurn()
        {
            Build(new Vector3(0f, 0f, 20f));
            yield return null;
            Assert.AreEqual(0, _arena.Hud.ActiveDamageIndicators);

            _arena.Player.ReceiveHit(new Hit(5f, new Vector3(6f, 0f, 0f), null));   // from the right
            yield return null;
            yield return null;
            Assert.AreEqual(1, _arena.Hud.ActiveDamageIndicators);
            Assert.AreEqual(90f, _arena.Hud.LastIndicatorAngle, 1f, "facing north, the attacker is to the right");

            _arena.Player.SetViewAngles(90f, 0f);   // turn to face it
            yield return null;
            yield return null;
            Assert.AreEqual(0f, _arena.Hud.LastIndicatorAngle, 1f, "now it is straight ahead");

            yield return new WaitForSeconds(_configs.Hud.DamageIndicatorSeconds + 0.3f);
            Assert.AreEqual(0, _arena.Hud.ActiveDamageIndicators, "the arc fades");
        }

        [UnityTest]
        public IEnumerator Vanish_DuringAWindUp_CancelsTheAttack()
        {
            _configs.Bandit.AttackWindup = 1.0f;
            _configs.Bandit.AttackCooldown = new Vector2(0.1f, 0.1f);
            BanditAI bandit = Build(new Vector3(0f, 0f, 2.5f));
            yield return null;
            bandit.Alert();
            float start = Time.time;
            while (!bandit.IsWindingUp && Time.time - start < 5f) yield return null;
            Assert.IsTrue(bandit.IsWindingUp, "the bandit started a swing");

            _arena.Player.IsHidden = true;   // Vanish mid wind-up
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(0f, PlayerLost, Tolerance, "a swing at someone it can no longer see does not land");
        }

        [UnityTest]
        public IEnumerator Vanish_EnemiesSearchNearby_NotOnThePlayer()
        {
            BanditAI bandit = Build(new Vector3(0f, 0f, 6f));
            yield return null;
            bandit.Alert();
            yield return new WaitForSeconds(0.5f);
            _arena.Player.IsHidden = true;
            yield return new WaitForSeconds(0.3f);
            float off = Vector3.Distance(bandit.SearchPoint, _arena.Player.transform.position);
            Assert.GreaterOrEqual(off, 2f, "it searches where it thinks the player went, not where they stand");
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(0f, PlayerLost, Tolerance);
        }

        [UnityTest]
        public IEnumerator Ghoul_LungesGrabsAndDrainsUntilThePlayerBreaksFree()
        {
            _configs.Bandit.Kind = EnemyKind.Ghoul;
            _configs.Bandit.Lunges = true;
            _configs.Bandit.LungeRange = 6f;
            _configs.Bandit.GrabSeconds = 10f;
            _configs.Bandit.GrabDamagePerSecond = 12f;
            _configs.Bandit.GrabPressesToBreak = 5;
            _configs.Bandit.AttackCooldown = new Vector2(0.1f, 0.1f);
            BanditAI ghoul = Build(new Vector3(0f, 0f, 5f));
            yield return null;
            ghoul.Alert();
            float start = Time.time;
            while (!_arena.Player.IsGrabbed && Time.time - start < 4f) yield return null;
            Assert.IsTrue(_arena.Player.IsGrabbed, "the ghoul's lunge grabbed the player");
            Assert.IsFalse(_arena.Player.CanAttack, "can't attack while held");

            yield return new WaitForSeconds(0.5f);
            Assert.Greater(PlayerLost, 3f, "the grab drains health");

            for (int i = 0; i < 5; i++)
            {
                _input.PressStruggle();
                yield return null;
                yield return null;
            }
            Assert.IsFalse(_arena.Player.IsGrabbed, "five presses break free");
            Assert.AreNotEqual(BanditAI.State.Grab, ghoul.CurrentState);
        }

        [UnityTest]
        public IEnumerator Ghoul_StaggerLetsGoOfThePlayer()
        {
            _configs.Bandit.Lunges = true;
            BanditAI ghoul = Build(new Vector3(0f, 0f, 1.5f));
            yield return null;
            Assert.IsTrue(_arena.Player.TryGrab(ghoul, 10f, 12f, 5));
            ghoul.ReceiveHit(new Hit(10f, Vector3.zero, _arena.Player.gameObject));
            Assert.IsFalse(_arena.Player.IsGrabbed);
        }

        [UnityTest]
        public IEnumerator Ghoul_TakesDoubleFireDamage()
        {
            _configs.Bandit.FireDamageTaken = 2f;
            BanditAI ghoul = Build(new Vector3(0f, 0f, 4f));
            yield return null;
            ghoul.ReceiveHit(new Hit(10f, Vector3.zero, _arena.Player.gameObject, DamageKind.Fire));
            Assert.AreEqual(20f, Lost(ghoul), Tolerance);
            ghoul.ReceiveHit(new Hit(10f, Vector3.zero, _arena.Player.gameObject));
            Assert.AreEqual(30f, Lost(ghoul), Tolerance, "physical is normal");
        }

        [UnityTest]
        public IEnumerator GraveKnight_ArmourHalvesDamageAndLightHitsDoNotStagger()
        {
            _configs.Bandit.Kind = EnemyKind.GraveKnight;
            _configs.Bandit.ArmorDamageTaken = 0.5f;
            _configs.Bandit.MinDamageToStagger = 18f;
            BanditAI knight = Build(new Vector3(0f, 0f, 4f));
            yield return null;
            knight.ReceiveHit(new Hit(20f, Vector3.zero, _arena.Player.gameObject));
            Assert.AreEqual(10f, Lost(knight), Tolerance);
            Assert.AreNotEqual(BanditAI.State.Stagger, knight.CurrentState, "10 taken is under the 18 threshold");

            knight.ReceiveHit(new Hit(40f, Vector3.zero, _arena.Player.gameObject));
            Assert.AreEqual(30f, Lost(knight), Tolerance);
            Assert.AreEqual(BanditAI.State.Stagger, knight.CurrentState, "a heavy blow staggers");
        }
    }
}
