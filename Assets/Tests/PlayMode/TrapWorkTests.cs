using System.Collections;
using System.Linq;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// The trapped coffer, played on the coffer itself: the player leans in to it, feels its cords and cuts one. A manor with nothing
    /// else to find in it, the game's own loot settings and the game's own ranger.
    /// </summary>
    public class TrapWorkTests
    {
        private const string Config = "Assets/Gravelight/Config/";
        private const float Frame = 1f / 30f;
        // What a cord gives when it is felt, metres: a tight one less than the first, a slack one more than the second, and it hangs off its line by more than the third ever after.
        private const float TautGives = 0.008f, SlackGives = 0.025f, SlackHangs = 0.008f;

        private ArenaConfigs _configs;
        private ArenaRefs _manor;
        private RaidSession _raid;
        private ScriptedMinigameInput _mini;
        private LootInteractable _coffer;
        private TrapRig _rig;
        private Transform _candle;
        private Object[] _owned;

        private FighterController Player => _manor.Player;
        private Camera Eye => Player.GetComponentInChildren<Camera>();
        private WireTrapGame Game => (WireTrapGame)_raid.LootHost.Game;
        private LootConfig Loot => _configs.Loot;
        private float Health => Player.Health.Current;

        [SetUp]
        public void SetUp()
        {
            Time.captureDeltaTime = Frame;
            _configs = new ArenaConfigs
            {
                Fighter = ScriptableObject.CreateInstance<FighterConfig>(),
                Longsword = ScriptableObject.CreateInstance<LongswordConfig>(),
                Bandit = ScriptableObject.CreateInstance<BanditConfig>(),
                Overwhelmed = ScriptableObject.CreateInstance<OverwhelmedConfig>(),
                Arena = ScriptableObject.CreateInstance<ArenaConfig>(),
                Hud = ScriptableObject.CreateInstance<HudConfig>(),
                Manor = ScriptableObject.CreateInstance<ManorConfig>(),
                Raid = ScriptableObject.CreateInstance<RaidConfig>(),
                Lockpick = ScriptableObject.CreateInstance<LockpickConfig>(),
                Roster = ScriptableObject.CreateInstance<ClassRoster>(),
                Perks = ScriptableObject.CreateInstance<PerkConfig>(),
                RangerSkills = ScriptableObject.CreateInstance<RangerSkillsConfig>(),
                Loot = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<LootConfig>(Config + "LootConfig.asset")),
            };
            Assume.That(Loot.TrapChestModel != null && Loot.TrapCordModel != null && Loot.TrapMatchModel != null && Loot.ShearsModel != null, "the game has the coffer, its cords, its match and the shears");
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Bandit.DetectionRadius = 0.5f;
            _configs.Raid.FindsShare = Vector2.zero;     // gold is gold here, not things worth as much
            _configs.Manor.LootSpots = _configs.Manor.LootSpots.Where(s => s.Kind == LootKind.TrappedChest).ToArray();
            _configs.Roster.Classes = new[] { UnityEditor.AssetDatabase.LoadAssetAtPath<ClassConfig>(Config + "RangerClass.asset") };
            _owned = new Object[]
            {
                _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena, _configs.Hud,
                _configs.Manor, _configs.Raid, _configs.Lockpick, _configs.Roster, _configs.Perks, _configs.RangerSkills, _configs.Loot,
            };
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            if (_manor?.Root != null) Object.Destroy(_manor.Root);
            if (_candle != null) Object.Destroy(_candle.gameObject);
            foreach (Object o in _owned) Object.Destroy(o);
        }

        // A raid as the ranger, before the coffer. A candle stands there, as in the game's own map.
        private IEnumerator Begin()
        {
            _manor = ManorBuilder.Build(_configs, default);
            _raid = _manor.Raid;
            _raid.TakesAllAtOnce = true;      // the page with the finds has tests of its own
            _coffer = _raid.LootSpots.Single();
            GameObject stands = GameObject.Find(LootInteractable.CandleName + _coffer.DisplayName);
            _candle = stands != null ? stands.transform : new GameObject(LootInteractable.CandleName + _coffer.DisplayName).transform;
            _candle.position = _coffer.transform.position + _coffer.transform.forward * 0.8f;
            Assert.IsTrue(_raid.BeginEphemeralRaid(PlayerClass.Ranger));
            Player.SetInput(new ScriptedFighterInput());
            yield return null;
            _mini = new ScriptedMinigameInput();
            _raid.LootHost.SetInput(_mini);
            _raid.Carry.Gear.Add(Loot.DisarmKitId, 3);
            _rig = _coffer.GetComponentInChildren<TrapRig>();
            Assert.IsNotNull(_rig, "the coffer's trap is ready once a raid has begun");
            var body = Player.GetComponent<CharacterController>();
            body.enabled = false;
            Player.transform.position = _coffer.transform.position + _coffer.transform.forward * 1.5f + Vector3.up * 0.02f;
            body.enabled = true;
            Player.SetViewAngles(_coffer.transform.eulerAngles.y + 180f, 20f);
            yield return Wait(0.6f);
        }

        private IEnumerator Open()
        {
            Assert.IsTrue(_raid.TryStartLoot(_coffer), "the coffer opens for the ranger");
            yield return Until(() => CloseUp.Of(Player).Arrived, 2f, "the eyes come up to the coffer");
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        private static IEnumerator Until(System.Func<bool> so, float most, string what)
        {
            for (float t = 0f; !so(); t += Time.deltaTime)
            {
                Assert.Less(t, most, what);
                yield return null;
            }
        }

        // Feels a cord to the end, and says how far it was drawn off its line at most.
        private IEnumerator Feel(int cord, System.Action<float> gave)
        {
            float most = 0f;
            _mini.PressNumber(cord + 1);
            yield return null;
            _mini.PressPrimary();
            yield return Until(() => { most = Mathf.Max(most, _rig.CordOff(cord).magnitude); return Game.Model.IsProbed(cord); }, 3f, $"cord {cord + 1} is felt");
            gave(most);
        }

        private Mesh Shown(int cord) => _coffer.GetComponentsInChildren<MeshFilter>().Where(f => f.name == "Cord").OrderByDescending(f => _rig.transform.InverseTransformPoint(f.transform.position).x).ElementAt(cord).sharedMesh;

        [UnityTest]
        public IEnumerator TheCords_AreCountedAsTheyAreSeen_ByTheKeysAndByTheMouse()
        {
            yield return Begin();
            yield return Open();
            var seen = Enumerable.Range(0, Game.Model.Wires).Select(i => Eye.WorldToViewportPoint(_rig.transform.TransformPoint(_rig.CordAt(i)))).ToArray();
            for (int i = 0; i < seen.Length; i++)
            {
                Assert.That(seen[i].x, Is.InRange(0.1f, 0.9f), $"cord {i + 1} is in view, across");
                Assert.That(seen[i].y, Is.InRange(0.2f, 0.8f), $"cord {i + 1} is in view, up");
                if (i > 0) Assert.Greater(seen[i].x, seen[i - 1].x, $"cord {i + 1} is to the right of cord {i}");
            }
            foreach (int cord in new[] { 3, 0, 2, 1 })
            {
                _mini.PressNumber(cord + 1);
                yield return Wait(0.5f);
                Assert.AreEqual(cord, Game.Chosen, $"the key {cord + 1}");
                Transform shears = CloseUp.Of(Player).Tool;
                Vector3 points = Eye.WorldToViewportPoint(shears.TransformPoint(0f, ModelFit.LocalBounds(shears, shears.gameObject).max.y, 0f));
                Assert.AreEqual(seen[cord].x, points.x, 0.04f, $"the shears are at cord {cord + 1}");
            }
            yield return Slide(1f);
            Assert.AreEqual(seen.Length - 1, Game.Chosen, "the mouse goes to the right");
            yield return Slide(-1f);
            Assert.AreEqual(0, Game.Chosen, "the mouse goes to the left");
        }

        // The mouse goes 1200 pixels to one side.
        private IEnumerator Slide(float side)
        {
            for (int i = 0; i < 30; i++)
            {
                _mini.Pointer = new Vector2(40f * side, 0f);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator OnlyFeelingACord_TellsWhetherItIsSlack()
        {
            yield return Begin();
            yield return Open();
            int slack = Game.Model.Slack, taut = (slack + 1) % Game.Model.Wires;
            for (int i = 1; i < Game.Model.Wires; i++) Assert.AreSame(Shown(0), Shown(i), $"cord {i + 1} looks like the first before anyone has felt it");
            float gave = 0f;
            yield return Feel(taut, most => gave = most);
            Assert.That(gave, Is.InRange(0.002f, TautGives), "how far a tight cord gives, metres");
            yield return Feel(slack, most => gave = most);
            Assert.Greater(gave, SlackGives, "how far a slack cord gives, metres");
            yield return Wait(2f);
            Assert.Less(_rig.CordOff(taut).magnitude, 0.0002f, "a tight cord comes back to its line");
            Assert.Greater(_rig.CordOff(slack).magnitude, SlackHangs, "a slack one hangs off it");
        }

        [UnityTest]
        public IEnumerator AClick_WhileTheHandIsAtAnotherCord_IsRemembered()
        {
            yield return Begin();
            yield return Open();
            _mini.PressNumber(1);
            yield return null;
            _mini.PressPrimary();
            yield return null;
            _mini.PressNumber(3);
            yield return null;
            _mini.PressPrimary();
            yield return null;
            Assert.IsFalse(Game.Model.IsProbed(0), "the hand is still at the first");
            yield return Until(() => Game.Model.IsProbed(0), 3f, "the first is felt to the end");
            Assert.IsFalse(Game.Model.IsProbed(2), "one after the other");
            yield return Until(() => Game.Model.IsProbed(2), 3f, "then the hand goes to the one that was clicked meanwhile");
        }

        [UnityTest]
        public IEnumerator TheRightCut_IsShown_AndThenPays()
        {
            yield return Begin();
            yield return Open();
            float health = Health;
            WireTrapModel model = Game.Model;
            int slack = model.Slack;
            Transform lid = _coffer.GetComponentsInChildren<Transform>().First(t => t.name == LootInteractable.LidName);
            Quaternion shut = lid.localRotation;
            _mini.PressNumber(slack + 1);
            yield return null;
            _mini.PressAlternate();
            yield return null;
            yield return null;
            Assert.AreEqual(PuzzleState.Solved, model.State, "it is decided at once");
            yield return Wait(0.35f);
            Assert.IsTrue(_raid.LootHost.IsActive, "but one sees what comes of it first");
            Assert.AreEqual(0, _raid.Carry.LootGold);
            Assert.IsTrue(_rig.Safe);
            Mesh cut = Shown(slack);
            Vector3[] points = cut.vertices;
            int[] corners = cut.triangles;
            for (int t = 0; t < corners.Length; t += 3)
                Assert.Less(Mathf.Max((points[corners[t]] - points[corners[t + 1]]).magnitude, (points[corners[t]] - points[corners[t + 2]]).magnitude), 0.03f, "no face goes on from one piece of the cord to the other");
            yield return Until(() => !_raid.LootHost.IsActive, 2.5f, "it ends by itself");
            Assert.Greater(Quaternion.Angle(shut, lid.localRotation), 90f, "the lid is up");
            Assert.IsTrue(_coffer.Done);
            Assert.GreaterOrEqual(_raid.Carry.LootGold, Loot.TrappedChestGold.x);
            Assert.AreEqual(health, Health, 0.01f, "nobody was hurt");
            Assert.IsTrue(_rig.GetComponentsInChildren<Transform>().Any(t => t.name == TrapRig.MatchPart), "what is left of the match lies there");
        }

        [UnityTest]
        public IEnumerator TheWrongCut_SendsTheFireToThePowder_WhichHurts()
        {
            yield return Begin();
            yield return Open();
            float health = Health;
            _mini.PressNumber((Game.Model.Slack + 1) % Game.Model.Wires + 1);
            yield return null;
            _mini.PressAlternate();
            yield return Wait(0.3f);
            Assert.IsTrue(_raid.LootHost.IsActive, "the fire has some way to go");
            Assert.AreEqual(health, Health, 0.01f, "nobody is hurt before it is there");
            Vector3 end = _rig.MatchEnd;
            yield return Until(() => !_raid.LootHost.IsActive, 1.5f, "it goes off");
            Assert.Greater(Vector3.Distance(end, _rig.MatchEnd), 0.02f, "the fire ran on");
            Assert.AreEqual(health - Loot.TrapDamage, Health, 0.5f, "what the powder does");
            Assert.IsTrue(_coffer.Done);
            Assert.That(_raid.Carry.LootGold, Is.InRange(Mathf.FloorToInt(Loot.TrappedChestGold.x * 0.5f), Mathf.CeilToInt(Loot.TrappedChestGold.y * 0.5f)), "half the loot");
            Assert.IsFalse(_rig.GetComponentsInChildren<Transform>().Any(t => t.name == TrapRig.MatchPart), "nothing is left of the match");
        }

        [UnityTest]
        public IEnumerator TheMatch_BurnsFromWhenTheEyesAreThere_AndGoesOffWhenItIsBurntDown()
        {
            Loot.TrapFuse = 4f;
            yield return Begin();
            Vector3 lit = _rig.MatchEnd;
            float health = Health;
            Assert.IsTrue(_raid.TryStartLoot(_coffer));
            yield return null;
            yield return Until(() => { bool there = CloseUp.Of(Player).Arrived; if (!there) Assert.AreEqual(4f, Game.Model.FuseLeft, 1e-4f, "no time is lost on the way"); return there; }, 2f, "the eyes come up to the coffer");
            float whole = 0f;
            yield return Wait(1f);
            float far = Vector3.Distance(lit, _rig.MatchEnd), left = Game.Model.FuseLeft;
            yield return Wait(1f);
            whole = Vector3.Distance(lit, _rig.MatchEnd);
            Assert.AreEqual((4f - Game.Model.FuseLeft) / (4f - left), whole / far, 0.05f, "as much is gone of the match as of the time");
            yield return Until(() => !_raid.LootHost.IsActive, 2.5f, "it goes off");
            Assert.AreEqual(health - Loot.TrapDamage, Health, 0.5f);
        }

        [UnityTest]
        public IEnumerator WhoLeavesIt_FindsEverythingAsItWas()
        {
            yield return Begin();
            var weapon = Player.GetComponent<WeaponView>();
            var hud = Object.FindFirstObjectByType<CombatHud>();
            Vector3 stood = _candle.position;
            Assert.IsTrue(Bow(weapon), "the bow is in hand");
            yield return Open();
            yield return Wait(0.3f);
            Assert.Less(Vector3.Distance(Eye.transform.position, _coffer.transform.position), 1.4f, "the eyes are at the coffer");
            Assert.Greater(Vector3.Distance(stood, _candle.position), 0.2f, "the candle is held up");
            Assert.IsFalse(Bow(weapon), "the bow is put away");
            Assert.IsTrue(hud == null || hud.Quiet, "no crosshair");
            yield return Feel(0, _ => { });
            _mini.PressCancel();
            yield return null;
            yield return null;
            Assert.IsFalse(_raid.LootHost.IsActive);
            yield return Wait(1.2f);
            Assert.IsFalse(_coffer.Done);
            Assert.Less(Eye.transform.localPosition.magnitude, 1e-4f, "the eyes are where they belong");
            Assert.Less(Quaternion.Angle(Quaternion.identity, Eye.transform.localRotation), 0.01f);
            Assert.AreEqual(Player.OwnViewAngle, Eye.fieldOfView, 0.01f, "they see as much as before");
            Assert.IsTrue(Bow(weapon), "the bow is in hand again");
            Assert.IsTrue(hud == null || !hud.Quiet);
            Assert.Less(Vector3.Distance(stood, _candle.position), 1e-4f, "the candle stands where it stood");
            Assert.IsNull(Eye.transform.Find("CloseUp"), "no hands are left behind");
            yield return Open();   // and one may try again
            Assert.AreEqual(Loot.TrapFuse, Game.Model.FuseLeft, 0.2f, "with a whole match");
        }

        // Whether anything of the weapon is before the eyes.
        private bool Bow(WeaponView weapon) => Eye.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy && r.transform.root == weapon.transform.root && !InKit(r.transform));

        private static bool InKit(Transform part)
        {
            for (; part != null; part = part.parent) if (part.name == "CloseUp") return true;
            return false;
        }

        [UnityTest]
        public IEnumerator ABlow_TearsThePlayerAway_ButWhatWasDecidedStands()
        {
            yield return Begin();
            yield return Open();
            Player.ReceiveHit(new Hit(5f, Player.transform.position + Vector3.right, null));
            Assert.IsFalse(_raid.LootHost.IsActive, "a blow ends it");
            Assert.IsFalse(_coffer.Done);
            yield return Wait(1f);
            Assert.Less(Eye.transform.localPosition.magnitude, 1e-4f, "the eyes are back");

            yield return Open();
            _mini.PressNumber(Game.Model.Slack + 1);
            yield return null;
            _mini.PressAlternate();
            yield return Wait(0.1f);
            Player.ReceiveHit(new Hit(5f, Player.transform.position + Vector3.right, null));
            Assert.IsFalse(_raid.LootHost.IsActive);
            Assert.IsTrue(_coffer.Done, "the right cord was cut before the blow fell");
            Assert.GreaterOrEqual(_raid.Carry.LootGold, Loot.TrappedChestGold.x);
            Transform lid = _coffer.GetComponentsInChildren<Transform>().First(t => t.name == LootInteractable.LidName);
            Assert.AreEqual(LootInteractable.LidTurn, Quaternion.Angle(Quaternion.identity, lid.localRotation), 0.5f, "the lid is up");
        }
    }
}
