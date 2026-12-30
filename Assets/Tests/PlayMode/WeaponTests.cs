using System.Collections;
using System.Collections.Generic;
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
    /// Weapons of design/combat-movesets.md in a fresh arena: walls stop slashes but not thrusts, a
    /// chosen weapon overlays its class, crossbows reload, thrown knives come back, and the orb bursts.
    /// </summary>
    public class WeaponTests
    {
        private ArenaRefs _arena;
        private ArenaConfigs _configs;
        private ClassConfig _class;
        private ScriptedFighterInput _input;
        private SkillCaster _caster;
        private readonly List<Object> _made = new List<Object>();

        private T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _made.Add(o);
            return o;
        }

        [SetUp]
        public void SetUp()
        {
            Time.captureDeltaTime = 1f / 60f;   // the same frames on every computer
            _configs = new ArenaConfigs
            {
                Fighter = Make<FighterConfig>(),
                Longsword = Make<LongswordConfig>(),
                Bandit = Make<BanditConfig>(),
                Overwhelmed = Make<OverwhelmedConfig>(),
                Arena = Make<ArenaConfig>(),
                Hud = Make<HudConfig>(),
                Roster = Make<ClassRoster>(),
                Perks = Make<PerkConfig>(),
            };
            _configs.Fighter.MaxHealth = 100000f;
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Bandit.MaxHealth = 1000f;
            _configs.Bandit.BlockChance = 0f;
            _configs.Arena.Pillars = new Vector2[0];
            _configs.Arena.PlayerSpawn = Vector3.zero;
            _class = Make<ClassConfig>();
            _class.Class = PlayerClass.Fighter;
            _class.Weapon = _configs.Longsword;
            _configs.Roster.Classes = new[] { _class };
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            if (_arena?.Root != null) Object.Destroy(_arena.Root);
            foreach (ArrowProjectile a in Object.FindObjectsByType<ArrowProjectile>(FindObjectsSortMode.None)) Object.Destroy(a.gameObject);
            foreach (Object o in _made) Object.Destroy(o);
            _made.Clear();
        }

        private void Build(params Vector3[] bandits)
        {
            _configs.Arena.BanditSpawns = bandits;
            _arena = ArenaBuilder.Build(_configs, default);
            _input = new ScriptedFighterInput();
            _arena.Player.SetInput(_input);
            _arena.Player.SetViewAngles(0f, 0f);
            _caster = _arena.Player.GetComponent<SkillCaster>();
            _caster.ApplyClass(_class, new SkillId[0], new PerkId[0]);
        }

        private GameObject Wall(Vector3 centre, Vector3 size)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(_arena.Root.transform, false);
            wall.transform.position = centre;
            wall.transform.localScale = size;
            return wall;
        }

        private static SwingStep Step(SwingPath path) =>
            new SwingStep { Name = path.ToString(), Path = path, Damage = 20f, Windup = 0.05f, Active = 0.15f, Recovery = 0.1f, Reach = 2.4f, Hits = 1 };

        private float Lost(int i) => _arena.Bandits[i].Health.Max - _arena.Bandits[i].Health.Current;

        // ---------- walls ----------

        [UnityTest]
        public IEnumerator ASlashInACorridorHitsTheWallAndStops_AThrustDoesNot()
        {
            _configs.Longsword.Steps = new[] { Step(SwingPath.SlashRightToLeft) };
            Build();
            // A corridor 1.8 m wide.
            Wall(new Vector3(1.0f, 1.5f, 2f), new Vector3(0.2f, 3f, 5f));
            Wall(new Vector3(-1.0f, 1.5f, 2f), new Vector3(0.2f, 3f, 5f));
            yield return new WaitForFixedUpdate();
            int bounces = 0;
            _arena.Player.Sword.OnBounced += _ => bounces++;

            _input.PressAttack();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, bounces, "the wide slash meets the corridor wall");

            _configs.Longsword.Steps = new[] { Step(SwingPath.Thrust) };
            _arena.Player.Sword.SetWeapon(_configs.Longsword);
            yield return new WaitForSeconds(0.6f);
            _input.PressAttack();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, bounces, "the thrust goes down the corridor without touching it");
        }

        [UnityTest]
        public IEnumerator ASlashCutsTheEnemyInFrontOfIt()
        {
            _configs.Longsword.Steps = new[] { Step(SwingPath.DiagonalRightToLeft) };
            Build(new Vector3(0f, 0f, 1.4f));
            yield return null;
            float reach = _arena.Player.Sword.Reach;
            StandBandit(reach - 0.3f);   // inside the drawn blade's reach
            yield return new WaitForSeconds(0.2f);
            _input.PressAttack();
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Lost(0), 0f, $"reach {reach:0.00} m, bandit at {_arena.Bandits[0].transform.position.z:0.00} m");
            Assert.IsNotNull(Gravelight.UI.DamageNumbers.Instance, "damage numbers start with the game");
            Assert.AreEqual(Gravelight.UI.DamageNumbers.Label(_arena.Bandits[0].LastHitZone, Lost(0)), Gravelight.UI.DamageNumbers.Instance.Last,
                "the hit shows its number, named by zone");
        }

        [UnityTest]
        public IEnumerator AnOverheadLandsOnTheHeadAtTheCrosshair_ALowSweepOnTheLegs()
        {
            _configs.Longsword.Steps = new[] { Step(SwingPath.Overhead) };
            Build(new Vector3(0f, 0f, 1.4f));
            yield return null;
            float at = _arena.Player.Sword.Reach - 0.2f;   // the tip comes down just past the head
            StandBandit(at);   // a narrow overhead misses anyone who sidesteps: hold it still
            yield return new WaitForSeconds(0.2f);
            _input.PressAttack();
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Lost(0), 0f, $"bandit at {at:0.00} m");
            Assert.AreEqual(HitZone.Head, _arena.Bandits[0].LastHitZone, "the overhead comes down the crosshair line, onto the head");

            _configs.Longsword.Steps = new[] { Step(SwingPath.SweepLow) };
            _arena.Player.Sword.SetWeapon(_configs.Longsword);
            int bounces = 0;
            Vector3 where = Vector3.zero;
            _arena.Player.Sword.OnBounced += p => { bounces++; where = p; };
            yield return new WaitForSeconds(0.6f);
            // The head hit knocked it back: stand it where it was.
            StandBandit(at);
            float before = Lost(0);
            yield return null;
            _input.PressAttack();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, bounces, $"bounced at {where}");
            Assert.Greater(Lost(0), before, $"the low sweep lands (bandit at {_arena.Bandits[0].transform.position})");
            Assert.AreEqual(HitZone.Leg, _arena.Bandits[0].LastHitZone, "the low sweep takes the legs");
        }

        // ---------- the drawn weapon is the hitbox ----------

        private ClassConfig Dagger(float blade = 0.22f)
        {
            LongswordConfig moves = Make<LongswordConfig>();
            moves.Steps = new[] { Step(SwingPath.SlashRightToLeft) };
            WeaponConfig dagger = Make<WeaponConfig>();
            dagger.ItemId = "test_dagger";
            dagger.Melee = moves;
            dagger.Visual = new WeaponVisual { BladeLength = blade, BladeWidth = 0.03f, BladeThickness = 0.01f, GripLength = 0.1f, Crossguard = true, StandIn = true, Tint = Color.gray, HeadTint = Color.gray };
            _class.Weapons = new[] { dagger };
            ClassConfig armed = _class.WithWeapon("test_dagger");
            _made.Add(armed);
            return armed;
        }

        private void StandBandit(float z)
        {
            var bandit = _arena.Bandits[0];
            var cc = bandit.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            bandit.transform.SetPositionAndRotation(new Vector3(0f, bandit.transform.position.y, z), Quaternion.LookRotation(Vector3.back));
            if (cc != null) cc.enabled = true;
            bandit.Freeze(30f);
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator ADaggerOnlyCutsAsFarAsItsBladeIsDrawn()
        {
            Build(new Vector3(0f, 0f, 1.5f));
            _caster.ApplyClass(Dagger(), new SkillId[0], new PerkId[0]);
            yield return null;
            StandBandit(1.5f);
            yield return new WaitForSeconds(0.2f);

            _input.PressAttack();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, Lost(0), Tolerance(), "a short knife swung at arm's length does not reach 1.5 m");

            StandBandit(0.85f);
            yield return new WaitForSeconds(0.2f);
            _input.PressAttack();
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Lost(0), 0f, "close in, the knife cuts");
        }

        [UnityTest]
        public IEnumerator MidSwing_TheDrawnBladeIsWhereTheHitIsTraced()
        {
            Build();
            _caster.ApplyClass(Dagger(), new SkillId[0], new PerkId[0]);
            yield return null;
            LongswordAttack sword = _arena.Player.Sword;
            Assert.AreEqual(0.04f + 0.22f, sword.BladeLength, 0.03f, "measured from the drawn stand-in: guard to tip");
            Transform view = GameObject.Find("SwordViewModel").transform;

            _input.PressAttack();
            while (!sword.IsActive) yield return null;
            yield return null;
            int looked = 0;
            for (; sword.IsActive; looked++)
            {
                Vector3 shoulder = _arena.Player.Eyes.TransformPoint(LongswordAttack.ShoulderOffset);
                Vector3 drawn = view.TransformPoint(0f, sword.BladeLength, 0f) - shoulder;
                float off = float.MaxValue, near = float.MaxValue;
                for (int i = 0; i <= 400; i++)
                {
                    LongswordAttack.WeaponPose(_arena.Player.Eyes, SwingPath.SlashRightToLeft, i / 400f, sword.BladeLength, out Vector3 fist, out Quaternion turn);
                    Vector3 traced = fist + turn * Vector3.up * sword.BladeLength - shoulder;
                    off = Mathf.Min(off, Vector3.Angle(traced, drawn));
                    near = Mathf.Min(near, Vector3.Distance(traced, drawn));
                }
                Assert.Less(off, 0.5f, "degrees from the drawn tip to the line from the shoulder that hits are traced along");
                Assert.Less(near, Vector3.Angle(_arena.Player.Eyes.forward, drawn) < 30f ? 0.02f : 0.14f, "metres from the drawn tip to the traced one: next to none where one looks");
                yield return null;
            }
            Assert.Greater(looked, 0, "moments of the blow looked at");
        }

        // Found on 2026-12-29: hits were traced from the hand that is drawn, which stays before the eyes. Close in, it touched an arm
        // before the blade did, and a dagger, an axe and a short sword did less than half of their damage.
        [UnityTest]
        public IEnumerator CloseIn_AShortWeaponCutsWithItsBlade_NotWithTheHandThatHoldsIt([Values(0.15f, 0.3f, 0.5f)] float blade,
            [Values(SwingPath.SlashRightToLeft, SwingPath.SlashLeftToRight)] SwingPath path, [Values(24, 60, 144)] int framesPerSecond)
        {
            const float near = 0.78f, atTheChest = 20f;   // metres: as near as two bodies get; degrees down
            // A straight arm brings more of the blade than this to the middle of a body so near, the hand that is drawn less.
            float outer = blade < 0.2f ? 0.95f : blade < 0.4f ? 0.68f : 0.39f;
            Time.captureDeltaTime = 1f / framesPerSecond;
            Build(new Vector3(0f, 0f, 1.5f));
            ClassConfig armed = Dagger(blade);
            armed.Weapon.Steps = new[] { Step(path) };
            armed.Weapon.SweetSpotStart = outer;
            armed.Weapon.HiltDamage = 0.5f;
            _caster.ApplyClass(armed, new SkillId[0], new PerkId[0]);
            yield return null;
            LongswordAttack sword = _arena.Player.Sword;
            StandBandit(near);
            // It stays exactly there: a few centimetres of height decide between its head and its chest.
            Transform it = _arena.Bandits[0].transform;
            it.GetComponent<CharacterController>().enabled = false;
            it.position = new Vector3(0f, 0f, near);
            _arena.Player.SetViewAngles(0f, atTheChest);
            yield return new WaitForSeconds(0.2f);

            _input.PressAttack();
            yield return new WaitForSeconds(0.5f);

            Assert.Greater(sword.LastAlongBlade, outer, "how far up the blade it cut, 0 at the hand and 1 at the tip");
            Assert.AreEqual(HitZone.Torso, _arena.Bandits[0].LastHitZone, "a cut that goes in at the arm carries on into the chest");
            Assert.AreEqual(20f, Lost(0), Tolerance(), "all of its damage");
        }

        // ---------- sweet spot and weight ----------

        [UnityTest]
        public IEnumerator TooCloseForTheSweetSpot_TheInnerBladeHitsSoft()
        {
            _configs.Longsword.Steps = new[] { Step(SwingPath.SlashRightToLeft) };
            _configs.Longsword.SweetSpotStart = 0.85f;   // like a spear: only the tip hits full
            _configs.Longsword.HiltDamage = 0.4f;
            Build(new Vector3(0f, 0f, 1.4f));
            yield return null;
            LongswordAttack sword = _arena.Player.Sword;

            StandBandit(sword.Reach - 0.1f);
            yield return new WaitForSeconds(0.2f);
            _input.PressAttack();
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Lost(0), 0f, "the tip reaches");
            Assert.AreEqual(1f, sword.LastSweetSpot, 0.001f, $"the tip is the sweet spot (hit at {sword.LastAlongBlade:0.00} of the blade)");

            StandBandit(LongswordAttack.ArmLength + 0.45f);   // well inside the blade
            yield return new WaitForSeconds(0.2f);
            float before = Lost(0);
            _input.PressAttack();
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Lost(0), before, "the inner blade still hits");
            Assert.Less(sword.LastSweetSpot, 0.85f, $"but soft (hit at {sword.LastAlongBlade:0.00} of the blade)");
        }

        [UnityTest]
        public IEnumerator AHeavyWeaponSlowsYourWalk()
        {
            Build();
            yield return null;
            Vector3 start = _arena.Player.transform.position;
            _input.Move = new Vector2(0f, 1f);
            yield return new WaitForSeconds(1f);
            float light = (_arena.Player.transform.position - start).magnitude;

            _input.Move = Vector2.zero;
            _configs.Longsword.HeldMoveSpeed = 0.5f;
            yield return new WaitForSeconds(0.5f);
            start = _arena.Player.transform.position;
            _input.Move = new Vector2(0f, 1f);
            yield return new WaitForSeconds(1f);
            float heavy = (_arena.Player.transform.position - start).magnitude;
            _input.Move = Vector2.zero;
            Assert.AreEqual(0.5f, heavy / light, 0.1f, $"walked {light:0.00} m light, {heavy:0.00} m heavy");
        }

        // ---------- choosing a weapon ----------

        [UnityTest]
        public IEnumerator AChosenWeaponOverlaysItsMovesetAndLookOnTheClass()
        {
            LongswordConfig spearMoves = Make<LongswordConfig>();
            spearMoves.Steps = new[] { Step(SwingPath.Thrust) };
            WeaponConfig spear = Make<WeaponConfig>();
            spear.ItemId = "spear";
            spear.Melee = spearMoves;
            spear.Visual = new WeaponVisual { BladeLength = 1.9f, BladeWidth = 0.035f, BladeThickness = 0.035f, GripLength = 0.2f, StandIn = true, Head = WeaponHead.SpearTip, HeadSize = new Vector3(0.06f, 0.2f, 0.015f), Tint = Color.gray, HeadTint = Color.white };
            _class.WeaponItemId = "longsword";
            _class.Weapons = new[] { spear };
            Build();

            Assert.AreSame(_class, _class.WithWeapon("longsword"), "its own weapon needs no copy");
            ClassConfig armed = _class.WithWeapon("spear");
            _made.Add(armed);
            Assert.AreEqual("spear", armed.WeaponItemId);
            Assert.AreSame(spearMoves, armed.Weapon);
            Assert.IsNull(armed.Bow);
            Assert.IsTrue(_configs.Roster.IsClassWeapon("spear"));

            _caster.ApplyClass(armed, new SkillId[0], new PerkId[0]);
            yield return null;
            Assert.AreSame(spearMoves, _arena.Player.Sword.Weapon);
            Assert.IsNotNull(_caster.StandIn, "a weapon with no model gets a stand-in");
            Assert.IsNotNull(_caster.StandIn.Find("Head"));
        }

        // ---------- ranged modes ----------

        private RangedAttack Ranged(BowConfig bow)
        {
            WeaponConfig w = Make<WeaponConfig>();
            w.ItemId = "test_ranged";
            w.Melee = _configs.Longsword;
            w.Ranged = bow;
            _class.Weapons = new[] { w };
            ClassConfig armed = _class.WithWeapon("test_ranged");
            _made.Add(armed);
            _caster.ApplyClass(armed, new SkillId[0], new PerkId[0]);
            return _arena.Player.GetComponent<RangedAttack>();
        }

        [UnityTest]
        public IEnumerator ACrossbowFiresAtOnceThenReloadsAtAWalk()
        {
            Build();
            BowConfig crossbow = Make<BowConfig>();
            crossbow.Mode = RangedMode.Instant;
            crossbow.ReloadTime = 1f;
            crossbow.ReloadMoveMultiplier = 0.45f;
            crossbow.FireInterval = 0.1f;
            crossbow.Recovery = 0.1f;
            crossbow.ArrowItemId = "bolts";
            RangedAttack ranged = Ranged(crossbow);
            Assert.IsTrue(ranged.enabled);
            int shots = 0;
            ranged.OnLoosed += _ => shots++;
            yield return null;

            _input.AttackHeld = true;
            yield return null;
            yield return null;
            _input.AttackHeld = false;
            Assert.AreEqual(1, shots, "fires on the press, no draw");
            Assert.IsTrue(ranged.IsReloading);
            Assert.IsTrue(_arena.Player.IsSlowed, "walks while reloading");

            yield return null;
            _input.AttackHeld = true;
            yield return new WaitForSeconds(0.3f);
            _input.AttackHeld = false;
            Assert.AreEqual(1, shots, "nothing while reloading");

            yield return new WaitForSeconds(0.9f);
            _input.AttackHeld = true;
            yield return null;
            yield return null;
            _input.AttackHeld = false;
            Assert.AreEqual(2, shots, "loaded again");
        }

        [UnityTest]
        public IEnumerator ThrownKnivesRunOut_AndArePickedBackUp()
        {
            Build();
            BowConfig knives = Make<BowConfig>();
            knives.Mode = RangedMode.Thrown;
            knives.Carried = 2;
            knives.FireInterval = 0.05f;
            knives.Recovery = 0.05f;
            knives.Gravity = 0f;
            knives.Lifetime = 0.15f;   // drops to the ground soon, close by
            knives.ArrowItemId = "";
            RangedAttack ranged = Ranged(knives);
            var thrown = new List<ArrowProjectile>();
            int empty = 0;
            ranged.OnLoosed += a => thrown.Add(a);
            ranged.OnOutOfArrows += () => empty++;
            yield return null;

            _input.AttackHeld = true;
            yield return new WaitForSeconds(0.4f);
            _input.AttackHeld = false;
            Assert.AreEqual(2, thrown.Count);
            Assert.AreEqual(0, ranged.InHand);
            Assert.Greater(empty, 0, "a third throw finds the belt empty");

            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(thrown[0] != null && thrown[0].IsStuck, "it lies where it fell");
            _arena.Player.transform.position = thrown[0].transform.position + Vector3.back * 0.5f;
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Assert.GreaterOrEqual(ranged.InHand, 1, "walking over it picks it up");
        }

        [UnityTest]
        public IEnumerator TheSpellOrbBurstsOnEverythingNearWhereItLands()
        {
            Build(new Vector3(0f, 0f, 6f), new Vector3(1.0f, 0f, 6.4f), new Vector3(-6f, 0f, 6f));
            BowConfig orb = Make<BowConfig>();
            orb.Mode = RangedMode.Magic;
            orb.MinDamage = orb.MaxDamage = 22f;
            orb.MinSpeed = orb.MaxSpeed = 14f;
            orb.Gravity = 0f;
            orb.BurstRadius = 1.5f;
            orb.RoundProjectile = true;
            orb.ProjectileSize = 0.3f;
            orb.ArrowItemId = "";
            Ranged(orb);
            _arena.Player.SetViewAngles(0f, 8f);   // a little down, at the chest
            yield return new WaitForSeconds(0.2f);

            _input.AttackHeld = true;
            yield return null;
            yield return null;
            _input.AttackHeld = false;
            yield return new WaitForSeconds(1f);
            Assert.Greater(Lost(0), 0f, "the orb strikes the one in front");
            Assert.Greater(Lost(1), 0f, "the burst catches the one beside it");
            Assert.AreEqual(0f, Lost(2), Tolerance(), "one far off is untouched");
        }

        private static float Tolerance() => 0.001f;
    }
}
