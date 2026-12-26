using System.Collections;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// Committed attacks (a started swing is stopped only by an interrupting blow, both ways), blood
    /// from where a hit lands, numbers for skill damage, and the postern door swinging away.
    /// </summary>
    public class CommittedAttackTests
    {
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

        private IEnumerator UntilWindingUp(BanditAI bandit)
        {
            bandit.Alert();
            float start = Time.time;
            while (!bandit.IsWindingUp && Time.time - start < 5f) yield return null;
            Assert.IsTrue(bandit.IsWindingUp, "the enemy started an attack");
        }

        [UnityTest]
        public IEnumerator AnEnemyMidSwing_TakesTheHitButKeepsSwinging_UntilAStaggerSkillStopsIt()
        {
            _configs.Bandit.AttackWindup = 1.5f;
            _configs.Bandit.AttackCooldown = new Vector2(0.1f, 0.1f);
            BanditAI bandit = Build(new Vector3(0f, 0f, 2.2f));
            yield return null;
            yield return UntilWindingUp(bandit);

            DamageResult result = bandit.ReceiveHit(new Hit(20f, Vector3.zero, _arena.Player.gameObject));
            Assert.Greater(result.HealthDamage, 0f, "the hit still hurts");
            Assert.IsFalse(result.Staggers, "but does not stagger");
            Assert.IsTrue(bandit.IsWindingUp, "the swing carries on");

            bandit.Stagger(0.5f, Vector3.zero, 1f);   // what Shield Bash and Charge do
            Assert.AreEqual(BanditAI.State.Stagger, bandit.CurrentState, "a stagger skill stops it");
        }

        [UnityTest]
        public IEnumerator AnEnemyNotAttacking_StillStaggersToAHit()
        {
            BanditAI bandit = Build(new Vector3(0f, 0f, 4f));
            yield return null;
            bandit.ReceiveHit(new Hit(20f, Vector3.zero, _arena.Player.gameObject));
            Assert.AreEqual(BanditAI.State.Stagger, bandit.CurrentState);
        }

        [UnityTest]
        public IEnumerator TheRangedEnemysCast_IsBrokenByAnyHit()
        {
            _configs.Bandit.Kind = EnemyKind.Cultist;
            _configs.Bandit.Ranged = true;
            _configs.Bandit.AttackWindup = 1.5f;
            _configs.Bandit.AttackCooldown = new Vector2(0.1f, 0.1f);
            BanditAI cultist = Build(new Vector3(0f, 0f, 7f));
            yield return null;
            yield return UntilWindingUp(cultist);

            cultist.ReceiveHit(new Hit(20f, Vector3.zero, _arena.Player.gameObject));
            Assert.AreEqual(BanditAI.State.Stagger, cultist.CurrentState);
        }

        [UnityTest]
        public IEnumerator ThePlayersSwing_CarriesOnThroughAHit_ButNotThroughTheRangedEnemys()
        {
            _configs.Longsword.Steps = new[]
            {
                new SwingStep { Name = "Slow", Path = SwingPath.Overhead, Damage = 20f, Windup = 1.5f, Active = 0.2f, Recovery = 0.2f, Reach = 2.4f, Hits = 1 },
            };
            BanditAI bandit = Build(new Vector3(0f, 0f, 8f));
            yield return null;
            _input.PressAttack();
            yield return null;
            yield return null;
            Assert.IsFalse(_arena.Player.Sword.IsIdle, "the swing has started");

            _arena.Player.ReceiveHit(new Hit(5f, bandit.transform.position, bandit.gameObject));
            Assert.IsFalse(_arena.Player.Sword.IsIdle, "an ordinary hit does not stop it");
            Assert.IsFalse(_arena.Player.IsStunned, "and does not flinch you out of it");
            Assert.Less(_arena.Player.Health.Current, _arena.Player.Health.Max, "it still hurts");

            _arena.Player.ReceiveHit(new Hit(5f, bandit.transform.position, bandit.gameObject, DamageKind.Lightning, HitZone.Torso, null, 1f, true));
            Assert.IsTrue(_arena.Player.Sword.IsIdle, "the ranged enemy's bolt stops the swing");
            Assert.IsTrue(_arena.Player.IsStunned);
        }

        [UnityTest]
        public IEnumerator Blood_ComesFromWhereTheHitLanded_InTheEnemysOwnColour()
        {
            _configs.Bandit.BloodColor = new Color(0.8f, 0.76f, 0.64f, 1f);   // a skeleton's bone dust
            BanditAI bandit = Build(new Vector3(0f, 0f, 3f));
            yield return null;
            Assert.IsNotNull(BloodFx.Instance, "the blood effect starts with the game");
            int before = BloodFx.Instance.Bursts;
            Vector3 head = bandit.transform.position + new Vector3(0.1f, 1.7f, -0.1f);

            bandit.ReceiveHit(new Hit(24f, Vector3.zero, _arena.Player.gameObject, DamageKind.Physical, HitZone.Head, head));
            Assert.AreEqual(before + 1, BloodFx.Instance.Bursts);
            Assert.Less((BloodFx.Instance.LastPoint - head).magnitude, 0.001f, "from the wound, not the body's middle");
            Assert.AreEqual(_configs.Bandit.BloodColor, BloodFx.Instance.LastColor);
            Assert.GreaterOrEqual(BloodFx.Instance.Flying, BloodFx.CountFor(1f), "droplets are in the air");

            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(0, BloodFx.Instance.Flying, "they have fallen");
        }

        [UnityTest]
        public IEnumerator SkillDamageThatIsNotAWeaponHit_ShowsItsNumber()
        {
            BanditAI bandit = Build(new Vector3(0f, 0f, 3f));
            yield return null;
            Assert.IsNotNull(DamageNumbers.Instance);
            int before = DamageNumbers.Instance.Shown;

            bandit.Wound(7f, Vector3.zero);   // a wave of arrow rain, a wolf bite
            Assert.AreEqual(before + 1, DamageNumbers.Instance.Shown);
            Assert.AreEqual("7", DamageNumbers.Instance.Last);

            bandit.ApplyPoison(10f, 3f);
            yield return new WaitForSeconds(0.8f);
            Assert.Greater(DamageNumbers.Instance.Shown, before + 1, "poison shows as it ticks");
            Assert.AreEqual(DamageNumbers.KindColor(DamageKind.Poison), DamageNumbers.Instance.LastColor);

            bandit.ReceiveHit(new Hit(30f, Vector3.zero, _arena.Player.gameObject, DamageKind.Fire));   // a fireball
            Assert.AreEqual(DamageNumbers.KindColor(DamageKind.Fire), DamageNumbers.Instance.LastColor, "fire shows in its own colour");
        }

        [UnityTest]
        public IEnumerator ThePosternDoor_SwingsAwayFromWhoeverOpensIt()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                var go = new GameObject("Door");
                var hinge = new GameObject("Hinge").transform;
                hinge.SetParent(go.transform, false);
                var tip = new GameObject("Tip").transform;   // the free edge of the panel
                tip.SetParent(hinge, false);
                tip.localPosition = new Vector3(1.6f, 0f, 0f);
                var door = go.AddComponent<LockedDoor>();
                door.Configure(hinge, LockTier.Master, "Test door");

                door.Open(new Vector3(0.8f, 0f, side * 1.5f));
                yield return new WaitForSeconds(0.9f);
                float tipSide = go.transform.InverseTransformPoint(tip.position).z;
                Assert.Greater(tipSide * -side, 1f, $"opened from z {side}: the panel ends up on the far side");
                Object.Destroy(go);
            }
        }
    }
}
