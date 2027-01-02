using System.Collections;
using System.Collections.Generic;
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
    /// A vault's ward, played on its doors: the player watches its runes light up, touches them in the same order with the relic in their
    /// hand, and sees it break ring by ring. A manor with nothing else to find in it, the game's own loot settings and the game's own classes.
    /// </summary>
    public class WardWorkTests
    {
        private const string Config = "Assets/Gravelight/Config/";
        private const float Frame = 1f / 30f;
        // How bright a rune is that is shown; how near its foot the relic is when it touches it, metres; and how long a touch may take, seconds.
        private const float Shown = 0.9f, Touching = 0.015f, TouchTakes = 1f;

        private ArenaConfigs _configs;
        private ArenaRefs _manor;
        private RaidSession _raid;
        private ScriptedMinigameInput _mini;
        private LootInteractable _vault;
        private Transform _candle;
        private WardRig _rig;
        private List<MinigameSound> _heard;
        private Object[] _owned;

        private FighterController Player => _manor.Player;
        private Camera Eye => Player.GetComponentInChildren<Camera>();
        private RuneVaultGame Game => (RuneVaultGame)_raid.LootHost.Game;
        private LootConfig Loot => _configs.Loot;
        private int Relics => _raid.Carry.Gear.Count(Loot.LegendaryId);
        private float Level(int rune) => _rig.Level(WardFigure.FirstRune + rune);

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
                FighterSkills = ScriptableObject.CreateInstance<FighterSkillsConfig>(),
                RogueSkills = ScriptableObject.CreateInstance<RogueSkillsConfig>(),
                WizardSpells = ScriptableObject.CreateInstance<WizardSpellsConfig>(),
                Vanish = ScriptableObject.CreateInstance<VanishConfig>(),
                Blink = ScriptableObject.CreateInstance<BlinkConfig>(),
                Audio = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<AudioConfig>(Config + "AudioConfig.asset")),
                Loot = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<LootConfig>(Config + "LootConfig.asset")),
            };
            Assume.That(Loot.WardMark != null && Loot.VaultDoorModel != null && Loot.HeldRelicModel != null, "the game has the ward, the doors and the relic");
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Bandit.DetectionRadius = 0.5f;
            _configs.Raid.FindsShare = Vector2.zero;     // gold is gold here, not things worth as much
            _configs.Manor.LootSpots = _configs.Manor.LootSpots.Where(s => s.Kind == LootKind.RuneVault).ToArray();
            _owned = new Object[]
            {
                _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena, _configs.Hud,
                _configs.Manor, _configs.Raid, _configs.Lockpick, _configs.Roster, _configs.Perks, _configs.RangerSkills, _configs.FighterSkills,
                _configs.RogueSkills, _configs.WizardSpells, _configs.Vanish, _configs.Blink, _configs.Audio, _configs.Loot,
            };
            Random.InitState(23);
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

        // A raid, before the vault. A candle stands there, to the left, as in the game's own map.
        private IEnumerator Begin(PlayerClass who = PlayerClass.Ranger)
        {
            _configs.Roster.Classes = new[] { UnityEditor.AssetDatabase.LoadAssetAtPath<ClassConfig>($"{Config}{who}Class.asset") };
            _manor = ManorBuilder.Build(_configs, default);
            _raid = _manor.Raid;
            _raid.TakesAllAtOnce = true;      // the page with the finds has tests of its own
            _vault = _raid.LootSpots.Single();
            GameObject stands = GameObject.Find(LootInteractable.CandleName + _vault.DisplayName);
            _candle = stands != null ? stands.transform : new GameObject(LootInteractable.CandleName + _vault.DisplayName).transform;
            Transform at = _vault.transform;
            _candle.position = at.position + at.right * 0.9f + at.forward * 0.5f;
            Assert.IsTrue(_raid.BeginEphemeralRaid(who));
            Player.SetInput(new ScriptedFighterInput());
            yield return null;
            _mini = new ScriptedMinigameInput();
            _raid.LootHost.SetInput(_mini);
            _heard = new List<MinigameSound>();
            _raid.LootHost.SoundRequested += _heard.Add;
            var body = Player.GetComponent<CharacterController>();
            body.enabled = false;
            Player.transform.position = at.position + at.forward * 1.6f + Vector3.up * 0.02f;
            body.enabled = true;
            Player.SetViewAngles(at.eulerAngles.y + 180f, 0f);
            _rig = _vault.GetComponentInChildren<WardRig>();
            Assert.IsNotNull(_rig, "a raid puts the ward on its doors");
            yield return Wait(0.6f);
        }

        private IEnumerator Open()
        {
            Assert.AreEqual(1, Relics, "the relic came along");
            Assert.IsTrue(_raid.TryStartLoot(_vault), "anyone with the relic may try it");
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

        private IEnumerator MyTurn()
        {
            yield return Until(() => !Game.Model.Showing, 12f, "the runes have been shown");
            yield return null;
        }

        // The mouse goes to a rune and clicks; it is over once the relic has touched it.
        private IEnumerator Touch(int rune)
        {
            RuneMemoryModel model = Game.Model;
            int entered = model.Entered, round = model.Round;
            _mini.Pointer = Game.WayTo(rune);
            yield return null;
            Assert.AreEqual(rune, Game.Chosen, "the mouse chooses it");
            _mini.PressPrimary();
            Vector3 tip = Vector3.zero;
            yield return Until(() =>
            {
                if (_raid.LootHost.IsActive) tip = Game.Tip;
                return model.Entered != entered || model.Round != round || model.State != PuzzleState.Working;
            }, TouchTakes, $"it touches rune {rune}");
            Assert.Less(Vector3.Distance(tip, _rig.World(_rig.On(WardFigure.FootOf(rune)))), Touching, $"the relic is on rune {rune} then, metres");
        }

        private IEnumerator TouchAll()
        {
            yield return MyTurn();
            foreach (int rune in Game.Model.Sequence.ToArray()) yield return Touch(rune);
        }

        private void AssertAllIsBack(Vector3 stood)
        {
            Assert.IsFalse(_raid.LootHost.IsActive);
            Assert.Less(Eye.transform.localPosition.magnitude, 1e-4f, "the eyes are where they belong");
            Assert.Less(Vector3.Distance(stood, _candle.position), 1e-4f, "the candle stands where it stood");
            Assert.IsNull(Eye.transform.Find("CloseUp"), "no hands are left behind");
        }

        [UnityTest]
        public IEnumerator ItsRunesLightUp_InTheOrderToTouchThem_EachWithItsOwnNote()
        {
            yield return Begin();
            Assert.Greater(_rig.Level(WardFigure.OuterRing), 0.2f, "it glows when nobody is at it");
            yield return Open();
            var audio = _manor.Root.GetComponentInChildren<GameAudio>();
            var shown = new List<int>();
            int last = -1;
            yield return Until(() =>
            {
                int lit = Enumerable.Range(0, WardFigure.Runes).Where(r => Level(r) > Shown).DefaultIfEmpty(-1).First();
                Assert.LessOrEqual(Enumerable.Range(0, WardFigure.Runes).Count(r => Level(r) > Shown), 1, "one at a time");
                if (lit >= 0 && lit != last)
                {
                    shown.Add(lit);
                    for (int rune = 0; rune < WardFigure.Runes; rune++)
                    {
                        Vector3 seen = Eye.WorldToViewportPoint(_rig.World(_rig.On(WardFigure.RuneAt(rune))));
                        Assert.That(seen.y, Is.InRange(0.08f, 0.92f), $"rune {rune} is in view");
                    }
                    Vector2 tip = Eye.WorldToViewportPoint(Game.Tip), middle = Eye.WorldToViewportPoint(_rig.World(Vector3.zero));
                    Assert.Greater(tip.x - middle.x, 0.2f, "the hand is out of the way");
                }
                last = lit;
                return !Game.Model.Showing;
            }, 12f, "they have been shown");
            CollectionAssert.AreEqual(Game.Model.Sequence, shown);
            CollectionAssert.AreEqual(Game.Model.Sequence.Select(r => MinigameSound.Rune1 + r), _heard.Where(s => s >= MinigameSound.Rune1 && s <= MinigameSound.Rune6), "each sounds as it lights up");
            float[] notes = audio.GetComponentsInChildren<AudioSource>().Where(s => s.clip != null && s.clip == _configs.Audio.RuneTone).Select(s => s.pitch).ToArray();
            Assert.AreEqual(shown.Distinct().Count(), notes.Distinct().Count(), "no two sound alike");
            Assert.AreEqual(WardFigure.Runes, _configs.Audio.RuneNotes.Distinct().Count());
        }

        [UnityTest]
        public IEnumerator TouchedInThatOrder_ItBreaksRingByRing_AndTheDoorsOpen()
        {
            yield return Begin();
            Vector3 stood = _candle.position;
            Transform[] leaves = LootInteractable.Leaves(_rig.transform).ToArray();
            Quaternion[] shut = leaves.Select(l => l.localRotation).ToArray();
            yield return Open();
            RuneMemoryModel model = Game.Model;
            for (int round = 0; round < Loot.VaultRounds.Length; round++)
            {
                Assert.AreEqual(round, model.Round);
                for (int ring = 0; ring < WardFigure.Rings; ring++) Assert.AreEqual(ring < round, _rig.IsOut(ring), $"ring {ring} in round {round}");
                yield return TouchAll();
            }
            Assert.AreEqual(PuzzleState.Solved, model.State);
            Assert.IsTrue(Enumerable.Range(0, WardFigure.Parts).All(_rig.IsOut), "all of it is broken");
            Assert.IsTrue(_raid.LootHost.IsActive, "one sees the doors open first");
            Assert.AreEqual(0, _raid.Carry.LootGold);
            yield return Until(() => Quaternion.Angle(shut[0], leaves[0].localRotation) > 10f, 3f, "they begin to swing");
            Vector3 eyes = _vault.transform.InverseTransformPoint(Eye.transform.position);
            Assert.Greater(eyes.z, 1.2f, "the eyes are out of their way by then, metres");
            yield return Until(() => !_raid.LootHost.IsActive, 3.5f, "it ends by itself");
            Assert.IsTrue(_rig.Open);
            foreach ((Transform leaf, Quaternion was) in leaves.Zip(shut, (l, s) => (l, s))) Assert.Greater(Quaternion.Angle(was, leaf.localRotation), 80f, "they are wide open, degrees");
            Assert.IsTrue(_vault.Done);
            Assert.AreEqual(0, Relics, "the relic is used up");
            Assert.GreaterOrEqual(_raid.Carry.LootGold, Loot.VaultGold.x);
            yield return Wait(1f);
            AssertAllIsBack(stood);
            Assert.Less(Enumerable.Range(0, WardFigure.Parts).Max(_rig.Level), 0.02f, "nothing glows any more");
        }

        [UnityTest]
        public IEnumerator AWrongRune_ThrowsThePlayerBack_AndTheWardIsWholeAgain()
        {
            yield return Begin();
            Vector3 stood = _candle.position;
            yield return Open();
            yield return TouchAll();
            Assert.IsTrue(_rig.IsOut(WardFigure.OuterRing), "its first ring is broken");
            yield return MyTurn();
            float health = Player.Health.Current;
            yield return Touch((Game.Model.Sequence[0] + 2) % WardFigure.Runes);
            Assert.Greater(_rig.Level(WardFigure.Wheel), 1.5f, "it flares up");
            yield return Until(() => !_raid.LootHost.IsActive, 0.4f, "they are thrown back");
            Assert.AreEqual(health - Loot.VaultFailDamage, Player.Health.Current, 0.01f);
            CollectionAssert.Contains(_heard, MinigameSound.WardFlares);
            yield return Wait(2f);
            AssertAllIsBack(stood);
            Assert.IsFalse(_vault.Done);
            Assert.AreEqual(1, Relics, "the relic is still in hand");
            for (int part = 0; part < WardFigure.Parts; part++)
            {
                Assert.IsFalse(_rig.IsOut(part), $"part {part} is whole again");
                Assert.That(_rig.Level(part), Is.InRange(0.2f, 0.7f), $"part {part} glows as it did");
            }
            yield return Open();
            Assert.AreEqual(0, Game.Model.Round, "it begins anew");
        }

        [UnityTest]
        public IEnumerator ClicksFasterThanTheHand_AreTouchedOneAfterAnother_AndNoneIsLeftOver()
        {
            yield return Begin();
            yield return Open();
            yield return MyTurn();
            RuneMemoryModel model = Game.Model;
            int[] order = model.Sequence.ToArray();
            foreach (int rune in order)
            {
                _mini.Pointer = Game.WayTo(rune);
                _mini.PressPrimary();
                yield return null;
            }
            Assert.Less(model.Entered, order.Length - 1, "the hand is still on its way");
            for (int i = 0; i < 3; i++)
            {
                _mini.PressPrimary();   // more than the round has
                yield return null;
            }
            yield return Until(() => model.Round == 1 || model.State != PuzzleState.Working, 3f, "all of them are touched");
            Assert.AreEqual(PuzzleState.Working, model.State, "in their order");
            yield return MyTurn();
            yield return Wait(0.6f);
            Assert.AreEqual(0, model.Entered, "what was clicked too often is forgotten");
            Assert.AreEqual(PuzzleState.Working, model.State);
        }

        [UnityTest]
        public IEnumerator TheSleeve_IsNeverSeenToEnd([Values(PlayerClass.Fighter, PlayerClass.Ranger, PlayerClass.Rogue, PlayerClass.Wizard)] PlayerClass who)
        {
            yield return Begin(who);
            yield return Open();
            AssertSleeve("while it watches");
            yield return MyTurn();
            for (int rune = 0; rune < WardFigure.Runes; rune++)
            {
                _mini.Pointer = Game.WayTo(rune);
                yield return Wait(1.2f);
                AssertSleeve($"at rune {rune}");
                Vector3 seen = Eye.WorldToViewportPoint(Game.Tip);
                Assert.That(seen.x, Is.InRange(0.1f, 0.9f), $"the relic is in view at rune {rune}, across");
                Assert.That(seen.y, Is.InRange(0.05f, 0.95f), $"and up");
                Assert.Less(Vector3.Distance(Game.Tip, _rig.World(_rig.On(WardFigure.FootOf(rune)))), 0.12f, "it hovers before the rune that is meant");
            }
        }

        // The hand rests on the last rune of a round while the ring breaks. It reaches furthest for the one at the top.
        [UnityTest]
        public IEnumerator TheSleeve_IsNotSeenToEnd_WhileARingBreaks([Values(PlayerClass.Fighter, PlayerClass.Ranger, PlayerClass.Rogue, PlayerClass.Wizard)] PlayerClass who)
        {
            yield return Begin(who);
            Draw(runes => runes.Last() == 0);
            yield return Open();
            yield return MyTurn();
            int[] order = Game.Model.Sequence.ToArray();
            Assert.AreEqual(0, order.Last(), "the last rune of the round is the one at the top");
            foreach (int rune in order) yield return Touch(rune);
            Assert.IsTrue(_rig.IsOut(WardFigure.OuterRing));
            Vector3 rests = Game.Tip;
            yield return Wait(0.2f);
            Assert.Less(Vector3.Distance(rests, Game.Tip), 0.02f, "the relic rests on it");
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                AssertSleeve($"{t + 0.2f:0.00} s after it");
                yield return null;
            }
            Assert.Greater(Vector3.Distance(rests, Game.Tip), 0.4f, "and then makes way");
        }

        // It is written beside the last of them, for at the foot of the screen the lowest rune and the relic are in its way.
        [UnityTest]
        public IEnumerator HowManyAreTouched_CanBeRead_BesideWhicheverRuneItIs()
        {
            (Loot.VaultRounds, Loot.VaultRuneShowTime) = (new[] { 14 }, 0.1f);
            yield return Begin();
            Draw(runes => runes.Take(13).Distinct().Count() == WardFigure.Runes);
            yield return Open();
            yield return MyTurn();
            int[] order = Game.Model.Sequence.ToArray();
            for (int i = 0; i < order.Length - 1; i++)
            {
                yield return Touch(order[i]);
                yield return null;
                string at = $"at rune {order[i]}";
                Text count = _raid.GetComponentsInChildren<Text>().SingleOrDefault(t => t.name == "Count" && t.enabled);
                Assert.IsNotNull(count, $"it is written {at}");
                Assert.AreEqual($"{i + 1} of {order.Length}", count.text);
                Assert.IsEmpty(_raid.GetComponentsInChildren<Text>().Where(t => t.name == "Message" && t.enabled).Select(t => t.text), "what to do is not written across the lowest rune any more");
                var corners = new Vector3[4];
                count.rectTransform.GetWorldCorners(corners);
                Rect words = Around(corners), rune = Around(Corners(WardFigure.RuneAt(order[i]), 0.5f * WardFigure.RuneSize));
                MeshFilter gold = Eye.GetComponentsInChildren<MeshFilter>().Single(f => f.name == "Gold");
                Rect relic = Around(gold.sharedMesh.vertices.Select(p => Eye.WorldToScreenPoint(gold.transform.TransformPoint(p))));
                Assert.Greater(words.height, 0.01f * Eye.pixelHeight, "it is large enough to read, a share of the picture");
                Assert.IsFalse(words.Overlaps(rune), $"it is not on the rune {at}: {words} on {rune}");
                Assert.IsFalse(words.Overlaps(relic), $"nor on the relic {at}: {words} on {relic}");
                Assert.Less(Vector2.Distance(words.center, rune.center), 2f * rune.height, $"it is close by {at}");
                Assert.IsTrue(words.xMin > 0f && words.yMin > 0f && words.xMax < Eye.pixelWidth && words.yMax < Eye.pixelHeight, $"all of it is in the picture {at}: {words}");
            }
            yield return Wait(1.5f);
            Assert.IsEmpty(_raid.GetComponentsInChildren<Text>().Where(t => t.name == "Count" && t.enabled), "it does not stay for long");
        }

        // The corners of a piece of the ward on the screen.
        private IEnumerable<Vector3> Corners(Vector2 middle, Vector2 half) =>
            new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) }.Select(c => Eye.WorldToScreenPoint(_rig.World(_rig.On(middle + Vector2.Scale(c, half)))));

        private static Rect Around(IEnumerable<Vector3> points)
        {
            Vector3[] all = points.ToArray();
            return Rect.MinMaxRect(all.Min(p => p.x), all.Min(p => p.y), all.Max(p => p.x), all.Max(p => p.y));
        }

        // The runes of the first round are drawn anew for each go: this way they come as wanted.
        private void Draw(System.Func<IReadOnlyList<int>, bool> wanted)
        {
            for (int draw = 0; draw < 500; draw++)
            {
                Random.InitState(draw);
                if (!wanted(new RuneMemoryModel(WardFigure.Runes, Loot.VaultRounds, Loot.VaultRuneShowTime, Random.Range(0, int.MaxValue)).Sequence)) continue;
                Random.InitState(draw);
                return;
            }
            Assert.Fail("they can come in such an order");
        }

        // The end of the sleeve is below the picture: so it is not seen however wide that is.
        private void AssertSleeve(string when)
        {
            ArmRig arm = Eye.GetComponentsInChildren<ArmRig>().Single(a => !a.Left);
            var skin = arm.GetComponentInChildren<SkinnedMeshRenderer>();
            var shape = new Mesh();
            skin.BakeMesh(shape, true);
            Vector3[] points = System.Array.ConvertAll(shape.vertices, p => skin.transform.TransformPoint(p));
            Object.Destroy(shape);
            float ends = points.Min(p => arm.Upper.InverseTransformPoint(p).z);
            float highest = points.Where(p => arm.Upper.InverseTransformPoint(p).z < ends + 0.02f).Select(p => Eye.WorldToViewportPoint(p)).Max(p => p.z > 0f ? p.y : -1f);
            Assert.Less(highest, 0f, $"how high in the picture the sleeve ends {when}, as a share of it");
        }

        [UnityTest]
        public IEnumerator WhoLeavesIt_FindsItWhole()
        {
            yield return Begin();
            Vector3 stood = _candle.position;
            yield return Open();
            yield return TouchAll();
            yield return Wait(0.3f);
            _mini.PressCancel();
            yield return null;
            yield return Wait(1.5f);
            AssertAllIsBack(stood);
            Assert.IsFalse(_vault.Done);
            Assert.AreEqual(1, Relics);
            Assert.IsFalse(_rig.Worked);
            Assert.IsFalse(Enumerable.Range(0, WardFigure.Parts).Any(_rig.IsOut), "no part of it is broken");
            Assert.Greater(_rig.Level(WardFigure.OuterRing), 0.2f, "it glows again");
        }

        [UnityTest]
        public IEnumerator ABlow_AfterItIsBroken_LeavesTheDoorsOpen()
        {
            Loot.VaultRounds = new[] { 2 };
            yield return Begin();
            yield return Open();
            yield return TouchAll();
            Assert.AreEqual(PuzzleState.Solved, Game.State);
            Player.ReceiveHit(new Hit(5f, Player.transform.position + Vector3.right, null));
            Assert.IsFalse(_raid.LootHost.IsActive);
            Assert.IsTrue(_vault.Done, "it was broken before the blow fell");
            Assert.IsTrue(_rig.Open);
            Assert.AreEqual(0, Relics);
            Assert.GreaterOrEqual(_raid.Carry.LootGold, Loot.VaultGold.x);
        }
    }
}
