using System.Collections;
using System.Linq;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// A hidden mechanism, played on the thing itself: the player feels along a portrait with a bare hand, presses where they think that its
    /// catch is, and sees it swing open. A manor with nothing else to find in it, the game's own loot settings and the game's own ranger.
    /// </summary>
    public class LatchWorkTests
    {
        private const string Config = "Assets/Gravelight/Config/";
        private const float Frame = 1f / 30f;
        // How deep the skin may go into what it lies on, and how near a fingertip has to come to it, metres.
        private const float Sinks = 0.006f, Touches = 0.003f;

        private ArenaConfigs _configs;
        private ArenaRefs _manor;
        private RaidSession _raid;
        private ScriptedMinigameInput _mini;
        private LootInteractable _portrait;
        private Transform _candle, _visual;
        private Flipbook _flame;
        private LatchRig _rig;
        private Object[] _owned;

        private FighterController Player => _manor.Player;
        private Camera Eye => Player.GetComponentInChildren<Camera>();
        private LatchGame Game => (LatchGame)_raid.LootHost.Game;
        private LootConfig Loot => _configs.Loot;
        private Vector2 Catch => new Vector2(Game.Model.LatchAcross, Game.Model.LatchUp);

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
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Bandit.DetectionRadius = 0.5f;
            _configs.Raid.FindsShare = Vector2.zero;     // gold is gold here, not things worth as much
            _configs.Manor.LootSpots = _configs.Manor.LootSpots.Where(s => s.Kind == LootKind.HiddenMechanism && s.Name == "Portrait").ToArray();
            _configs.Roster.Classes = new[] { UnityEditor.AssetDatabase.LoadAssetAtPath<ClassConfig>(Config + "RangerClass.asset") };
            _owned = new Object[]
            {
                _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena, _configs.Hud,
                _configs.Manor, _configs.Raid, _configs.Lockpick, _configs.Roster, _configs.Perks, _configs.RangerSkills, _configs.Loot,
            };
            Random.InitState(11);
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

        // A raid as the ranger, before the portrait. A candle stands there, to the left, as in the game's own map.
        private IEnumerator Begin()
        {
            _manor = ManorBuilder.Build(_configs, default);
            _raid = _manor.Raid;
            _raid.TakesAllAtOnce = true;      // the page with the finds has tests of its own
            _portrait = _raid.LootSpots.Single();
            _visual = _portrait.transform.Find("Visual");
            GameObject stands = GameObject.Find(LootInteractable.CandleName + _portrait.DisplayName);
            _candle = stands != null ? stands.transform : new GameObject(LootInteractable.CandleName + _portrait.DisplayName).transform;
            Transform at = _portrait.transform;
            _candle.position = at.position + at.right * 0.7f + at.forward * 0.4f;
            _flame = _candle.GetComponentInChildren<Flipbook>();
            if (_flame == null) _flame = Flipbook.Make(_candle, null, 1, 1, 0.05f, 1f, loop: true, foot: 0f);
            Assert.IsTrue(_raid.BeginEphemeralRaid(PlayerClass.Ranger));
            Player.SetInput(new ScriptedFighterInput());
            yield return null;
            _mini = new ScriptedMinigameInput();
            _raid.LootHost.SetInput(_mini);
            var body = Player.GetComponent<CharacterController>();
            body.enabled = false;
            Player.transform.position = at.position + at.forward * 1.5f + Vector3.up * 0.02f;
            body.enabled = true;
            Player.SetViewAngles(at.eulerAngles.y + 180f, 0f);
            yield return Wait(0.6f);
        }

        private IEnumerator Open()
        {
            Assert.IsTrue(_raid.TryStartLoot(_portrait), "the ranger may search it");
            _rig = _visual.GetComponent<LatchRig>();
            Assert.IsNotNull(_rig, "it can be felt");
            yield return Until(() => CloseUp.Of(Player).Arrived, 2f, "the eyes come up to it");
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

        private IEnumerator Go(Vector2 place)
        {
            _mini.Pointer = Game.WayTo(place);
            yield return Wait(0.9f);
            Assert.Less(Vector2.Distance(place, Game.Hand), 0.005f, $"the hand goes with the mouse, to {place:F2}");
        }

        // A place so far from the catch, on the way from there to the middle and beyond.
        private Vector2 Off(float far) => Catch + (Game.Middle - Catch).normalized * far;

        [UnityTest]
        public IEnumerator TheFingertips_LieOnIt_WhereverTheHandGoes()
        {
            yield return Begin();
            yield return Open();
            Rect area = _rig.Area;
            foreach (Vector2 place in new[] { area.center, new Vector2(area.xMax, 1.7f), new Vector2(0f, area.yMax), new Vector2(area.xMin, 1.6f), new Vector2(0.1f, area.yMin) })
            {
                yield return Go(place);
                Vector3 seen = Eye.WorldToViewportPoint(_rig.At(place));
                Assert.That(seen.x, Is.InRange(0.1f, 0.9f), $"{place:F2} is in view, across");
                Assert.That(seen.y, Is.InRange(0.1f, 0.9f), $"{place:F2} is in view, up");
                (float skin, float tip) = Over();
                Assert.Greater(skin, -Sinks, $"no part of the hand is in it at {place:F2}, metres");
                Assert.Less(tip, Touches, $"the middle finger touches it at {place:F2}, metres");
            }
        }

        // How far over the portrait's front the hand's skin is: where it is nearest to that, and at the tip of the middle finger.
        private (float skin, float tip) Over()
        {
            ArmRig arm = Eye.GetComponentsInChildren<ArmRig>().Single(a => !a.Left);
            var skin = arm.GetComponentInChildren<SkinnedMeshRenderer>();
            var shape = new Mesh();
            skin.BakeMesh(shape, true);
            Transform last = arm.Joints[2 * ArmRig.FingerJoints + 2];
            Vector3 tip = last.TransformPoint(0f, 0f, arm.Tips[2] - arm.Thick[2]);
            float nearest = float.MaxValue, atTip = float.MaxValue;
            foreach (Vector3 point in shape.vertices)
            {
                Vector3 world = skin.transform.TransformPoint(point), here = _rig.Front.Here(world);
                float over = here.z - _rig.Front.Out(here);
                nearest = Mathf.Min(nearest, over);
                if (Vector3.Distance(world, tip) < arm.Thick[2] * 1.4f) atTip = Mathf.Min(atTip, over);
            }
            Object.Destroy(shape);
            return (nearest, atTip);
        }

        [UnityTest]
        public IEnumerator TheNearerTheCatchIs_TheMoreItGives_AndTheMoreTheFlameLeansToIt()
        {
            yield return Begin();
            yield return Open();
            float gave = 0f, far = 0f, leant = 0f;
            yield return Press(Off(0.45f), (most, _) => far = most);
            Assert.AreEqual(0f, CloseUp.Of(Player).Draught, 0.01f, "far off the air is still");
            Assert.That(far, Is.InRange(0.0005f, 0.003f), "how far it gives far from its catch, metres");
            yield return Press(Off(0.08f), (most, lean) => (gave, leant) = (most, lean));
            Assert.That(gave, Is.InRange(0.006f, 0.012f), "and right beside it");
            Assert.Greater(Eye.WorldToViewportPoint(_rig.At(Catch)).x, Eye.WorldToViewportPoint(_candle.position).x + 0.02f, "the catch is to the right of the candle");
            Assert.Less(leant, -15f, "so the flame leans to the right, degrees");
            string[] told = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Where(t => t.name == "Pressed").Select(t => t.text).ToArray();
            CollectionAssert.AreEquivalent(new[] { "gives a little", "loose" }, told, "what was felt stands where it was felt");
            Assert.AreEqual(PuzzleState.Working, Game.Model.State);
            Assert.Less(_rig.Moved(Game.Hand).magnitude, 0.0005f, "it is shut");
        }

        // Presses there, and says how far it gave at most and how far the flame leant to the left on the whole.
        private IEnumerator Press(Vector2 place, System.Action<float, float> gave)
        {
            yield return Go(place);
            int before = Game.Model.Presses, frames = 0;
            float most = 0f, lean = 0f;
            _mini.PressPrimary();
            yield return null;
            yield return Until(() =>
            {
                (most, lean, frames) = (Mathf.Max(most, _rig.Moved(place).magnitude), lean + _flame.Lean, frames + 1);
                return Game.Model.Presses > before && !Game.Model.Pressing;
            }, 2f, "it is pressed");
            gave(most, lean / frames);
            yield return Wait(1f);
        }

        [UnityTest]
        public IEnumerator AClick_WhileTheHandPressesElsewhere_IsRemembered()
        {
            yield return Begin();
            yield return Open();
            Vector2 first = Off(0.4f), second = Off(0.2f);
            _mini.Pointer = Game.WayTo(first);
            yield return null;
            _mini.PressPrimary();
            yield return null;
            _mini.Pointer = Game.WayTo(second);
            yield return null;
            _mini.PressPrimary();
            yield return null;
            Assert.AreEqual(0, Game.Model.Presses, "the hand is still on its way to the first");
            yield return Until(() => Game.Model.Presses == 1, 2f, "the first is pressed");
            Assert.Less(Vector2.Distance(first, Game.Hand), 0.02f, "there");
            yield return Until(() => Game.Model.Presses == 2, 2f, "and then the second");
            Assert.Less(Vector2.Distance(second, Game.Hand), 0.02f, "there");
        }

        [UnityTest]
        public IEnumerator TheCatch_LetsItSwingOpen_AndThenPays()
        {
            yield return Begin();
            Vector3 stood = _candle.position;
            Quaternion shut = _visual.localRotation;
            yield return Open();
            LatchSearchModel model = Game.Model;
            yield return Go(_rig.Front.Nearest(Catch));
            _mini.PressPrimary();
            yield return Until(() => model.State == PuzzleState.Solved, 1f, "it is pressed in");
            yield return Wait(0.2f);
            Assert.IsTrue(_rig.Sprung);
            Assert.That(Quaternion.Angle(shut, _visual.localRotation), Is.InRange(2f, 12f), "it is ajar, degrees");
            Assert.IsTrue(_raid.LootHost.IsActive, "one sees it open first");
            Assert.AreEqual(0, _raid.Carry.LootGold);
            yield return Until(() => Quaternion.Angle(shut, _visual.localRotation) > 20f, 2f, "it swings open");
            Assert.Greater(Vector3.Distance(Eye.transform.position, _portrait.transform.position + Vector3.up * 1.7f), 1.2f, "the eyes are out of its way by then");
            Assert.Less(Vector3.Distance(stood, _candle.position), 0.2f, "and so is the candle");
            yield return Until(() => !_raid.LootHost.IsActive, 2.5f, "it ends by itself");
            Assert.IsTrue(_portrait.Done);
            Assert.That(_raid.Carry.LootGold, Is.InRange(Loot.HiddenGold.x, Loot.HiddenGold.y));
            float open = Quaternion.Angle(shut, _visual.localRotation);
            yield return Wait(0.5f);
            Assert.Greater(open, 60f, "it stands open, degrees");
            Assert.AreEqual(open, Quaternion.Angle(shut, _visual.localRotation), 0.01f, "and stays so");
            Assert.IsNull(Eye.transform.Find("CloseUp"), "no hands are left behind");
        }

        [UnityTest]
        public IEnumerator WhoLeavesIt_FindsEverythingAsItWas_AndTheCatchWhereItWas()
        {
            yield return Begin();
            Vector3 stood = _candle.position;
            var shut = new Pose(_visual.localPosition, _visual.localRotation);
            yield return Open();
            Vector2 hidden = Catch;
            yield return Go(Off(0.1f));
            _mini.PressPrimary();
            yield return Until(() => _rig.Moved(Game.Hand).magnitude > 0.004f, 1f, "it is pressed in");
            _mini.PressCancel();
            yield return null;
            yield return null;
            Assert.IsFalse(_raid.LootHost.IsActive);
            Assert.Less(Vector3.Distance(shut.position, _visual.localPosition), 1e-5f, "it is shut");
            Assert.Less(Quaternion.Angle(shut.rotation, _visual.localRotation), 0.01f);
            yield return Wait(1f);
            Assert.IsFalse(_portrait.Done);
            Assert.Less(Eye.transform.localPosition.magnitude, 1e-4f, "the eyes are where they belong");
            Assert.Less(Vector3.Distance(stood, _candle.position), 1e-4f, "the candle stands where it stood");
            Assert.AreEqual(0f, _flame.Lean, 1e-4f, "its flame stands straight");
            Assert.IsNull(Eye.transform.Find("CloseUp"), "no hands are left behind");
            yield return Open();
            Assert.Less(Vector2.Distance(hidden, Catch), 1e-5f, "what was found out about the catch is still true");
        }

        [UnityTest]
        public IEnumerator ABlow_TearsThePlayerAway_ButASprungCatchStaysSo()
        {
            yield return Begin();
            Quaternion shut = _visual.localRotation;
            yield return Open();
            Player.ReceiveHit(new Hit(5f, Player.transform.position + Vector3.right, null));
            Assert.IsFalse(_raid.LootHost.IsActive, "a blow ends it");
            Assert.IsFalse(_portrait.Done);
            yield return Wait(1f);
            Assert.Less(Eye.transform.localPosition.magnitude, 1e-4f, "the eyes are back");

            yield return Open();
            yield return Go(_rig.Front.Nearest(Catch));
            _mini.PressPrimary();
            yield return Until(() => _rig.Sprung, 1f, "it springs");
            yield return Wait(0.1f);
            Player.ReceiveHit(new Hit(5f, Player.transform.position + Vector3.right, null));
            Assert.IsFalse(_raid.LootHost.IsActive);
            Assert.IsTrue(_portrait.Done, "it was found before the blow fell");
            Assert.GreaterOrEqual(_raid.Carry.LootGold, Loot.HiddenGold.x);
            Assert.Greater(Quaternion.Angle(shut, _visual.localRotation), 60f, "it is open");
        }
    }
}
