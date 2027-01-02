using System.Collections;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>The step-4 loot interactions in the greybox manor, played through the real raid flow with scripted input.</summary>
    public class LootInteractionTests
    {
        private const float Tolerance = 0.01f;

        private ArenaRefs _manor;
        private ArenaConfigs _configs;
        private ScriptedMinigameInput _input;
        private Object[] _owned;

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
                Manor = ScriptableObject.CreateInstance<ManorConfig>(),
                Raid = ScriptableObject.CreateInstance<RaidConfig>(),
                Lockpick = ScriptableObject.CreateInstance<LockpickConfig>(),
                Roster = ScriptableObject.CreateInstance<ClassRoster>(),
                Loot = ScriptableObject.CreateInstance<LootConfig>(),
            };
            _configs.Fighter.MaxHealth = 100000f;
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Bandit.DetectionRadius = 0.5f;   // they only stir when something makes them
            _configs.Raid.FindsShare = Vector2.zero;     // gold is gold here, not things worth as much
            ClassConfig fighter = Class(PlayerClass.Fighter, "longsword");
            ClassConfig rogue = Class(PlayerClass.Rogue, "daggers");
            ClassConfig wizard = Class(PlayerClass.Wizard, "staff");
            _configs.Roster.Classes = new[] { fighter, rogue, wizard };
            _owned = new Object[]
            {
                _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena, _configs.Hud,
                _configs.Manor, _configs.Raid, _configs.Lockpick, _configs.Roster, _configs.Loot, fighter, rogue, wizard,
            };
        }

        private ClassConfig Class(PlayerClass c, string weapon)
        {
            var cfg = ScriptableObject.CreateInstance<ClassConfig>();
            cfg.Class = c;
            cfg.Weapon = _configs.Longsword;
            cfg.WeaponItemId = weapon;
            cfg.StarterWeapons = 3;
            return cfg;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (_manor?.Root != null) Object.Destroy(_manor.Root);
            foreach (Object o in _owned) Object.Destroy(o);
        }

        private RaidSession StartRaid(PlayerClass playerClass)
        {
            _manor = ManorBuilder.Build(_configs, default);
            RaidSession raid = _manor.Raid;
            raid.TakesAllAtOnce = true;      // the page with the finds has tests of its own
            Assert.IsTrue(raid.BeginEphemeralRaid(playerClass));
            _manor.Player.SetInput(new ScriptedFighterInput());
            return raid;
        }

        private IEnumerator Open(RaidSession raid, LootKind kind, string name = null)
        {
            yield return null;   // let the raid finish its Start (UI, minigame host)
            _input = new ScriptedMinigameInput();
            raid.LootHost.SetInput(_input);
            LootInteractable loot = Find(raid, kind, name);
            Assert.IsTrue(raid.TryStartLoot(loot), $"{kind} should open");
            yield return null;
        }

        private static LootInteractable Find(RaidSession raid, LootKind kind, string name = null)
        {
            foreach (LootInteractable l in raid.LootSpots)
                if (l.Kind == kind && (name == null || l.DisplayName == name)) return l;
            Assert.Fail($"no {kind} in the manor");
            return null;
        }

        [UnityTest]
        public IEnumerator WrongClass_IsRefused_AndOnlyTheRightClassSeesTheGlint()
        {
            RaidSession raid = StartRaid(PlayerClass.Fighter);
            yield return null;
            LootInteractable safe = Find(raid, LootKind.Safe);
            Assert.IsFalse(raid.TryStartLoot(safe), "a fighter cannot crack a strongbox");
            Assert.IsFalse(raid.LootHost.IsActive);
            Assert.IsFalse(safe.transform.Find("Glint").GetComponent<Renderer>().enabled, "no glint for the wrong class");
            Assert.IsTrue(Find(raid, LootKind.PuzzleBox).transform.Find("Glint").GetComponent<Renderer>().enabled, "the fighter sees the puzzle box");
        }

        [UnityTest]
        public IEnumerator Safe_CrackedByTheRogue_GivesGold()
        {
            RaidSession raid = StartRaid(PlayerClass.Rogue);
            yield return Open(raid, LootKind.Safe);
            Transform visual = Find(raid, LootKind.Safe).transform.Find("Visual");
            Quaternion turnBefore = visual.rotation;
            Vector3 placeBefore = visual.position;
            yield return CrackTheSafe(raid);
            Assert.IsFalse(raid.LootHost.IsActive);
            Assert.IsTrue(Find(raid, LootKind.Safe).Done);
            Assert.GreaterOrEqual(raid.Carry.LootGold, _configs.Loot.SafeGold.x);
            // Playtest 2026-12-04: the box itself stays put when it opens.
            Assert.Less(Quaternion.Angle(turnBefore, visual.rotation), 0.01f, "the strongbox did not turn");
            Assert.Less((visual.position - placeBefore).magnitude, 0.001f, "the strongbox did not move");
        }

        private IEnumerator CrackTheSafe(RaidSession raid)
        {
            var game = (SafeGame)raid.LootHost.Game;
            for (int n = 0; n < game.Model.Length; n++)
            {
                for (int i = 0; i < game.Model.DialSize && !game.Model.OnTarget; i++) game.Model.Turn(1f);
                _input.PressPrimary();
                yield return null;
            }
        }

        // The brooch has blue stones, so it is called a sapphire one. Only its id still says ruby, and what is found was called by its id.
        [UnityTest]
        public IEnumerator AFoundTreasure_IsCalledByItsName_NotByItsId()
        {
            _configs.Loot.TreasureChance = 1f;
            _configs.Loot.Treasures = new[] { "ruby_brooch" };
            RaidSession raid = StartRaid(PlayerClass.Rogue);
            yield return Open(raid, LootKind.Safe);
            yield return CrackTheSafe(raid);
            Assert.AreEqual(1, raid.Carry.LootItems.Count("ruby_brooch"), "the brooch was in the strongbox");
            StringAssert.EndsWith(" gold, " + raid.ItemName("ruby_brooch").ToLowerInvariant(), raid.LastMessage);
            Assert.AreEqual("Sapphire brooch", raid.ItemName("ruby_brooch"));
        }

        [UnityTest]
        public IEnumerator Winch_RaisesThePortcullis_AndTheNoiseDrawsABandit()
        {
            RaidSession raid = StartRaid(PlayerClass.Fighter);
            yield return Open(raid, LootKind.Winch);
            LootInteractable winch = Find(raid, LootKind.Winch);
            var game = (WinchGame)raid.LootHost.Game;
            float start = Time.time;
            while (raid.LootHost.IsActive && Time.time - start < 20f)
            {
                if (game.Model.Bar.InWindow) _input.PressPrimary();
                yield return null;
            }
            Assert.IsTrue(winch.Portcullis.IsOpen);
            BanditAI librarian = Nearest(new Vector3(22f, 0f, -8f));
            Assert.IsTrue(librarian.IsAware, "the cranking was heard");
        }

        [UnityTest]
        public IEnumerator Pickpocket_ClumsyLift_WakesTheSleeper()
        {
            RaidSession raid = StartRaid(PlayerClass.Rogue);
            yield return null;
            LootInteractable pocket = Find(raid, LootKind.Pickpocket);
            BanditAI victim = pocket.Victim;
            Assert.IsTrue(victim.IsAsleep);
            // Stand behind the sleeper.
            Vector3 behind = victim.transform.position - victim.transform.forward * 1.2f;
            var cc = _manor.Player.GetComponent<CharacterController>();
            cc.enabled = false;
            _manor.Player.transform.position = behind;
            cc.enabled = true;
            Assert.IsTrue(pocket.IsOffered(_manor.Player, _configs.Loot));

            yield return Open(raid, LootKind.Pickpocket);
            var game = (PickpocketGame)raid.LootHost.Game;
            while (game.Bar.InWindow) yield return null;
            _input.PressPrimary();
            yield return null;
            yield return null;
            Assert.IsFalse(victim.IsAsleep);
            Assert.IsTrue(victim.IsAware);
            Assert.IsTrue(pocket.Done);
        }

        [UnityTest]
        public IEnumerator Seal_WrongMixHurtsAndUsesAReagent_TheNotesOrderOpensIt()
        {
            RaidSession raid = StartRaid(PlayerClass.Wizard);
            yield return null;
            LootInteractable seal = Find(raid, LootKind.AlchemistSeal);
            seal.Clue.Read();
            int reagents = raid.Carry.Gear.Count(_configs.Loot.ReagentsId);
            float health = _manor.Player.Health.Current;
            yield return Open(raid, LootKind.AlchemistSeal);
            var game = (SequenceGame)raid.LootHost.Game;

            int wrongFirst = (game.Model.Answer[0] + 1) % game.Model.Options;
            _input.PressNumber(wrongFirst + 1);
            yield return null;
            for (int i = 1; i < game.Model.Length; i++)
            {
                _input.PressNumber(game.Model.Answer[i] + 1);
                yield return null;
            }
            Assert.Less(_manor.Player.Health.Current, health, "the fumes hurt");
            Assert.AreEqual(reagents - 1, raid.Carry.Gear.Count(_configs.Loot.ReagentsId));

            for (int i = 0; i < game.Model.Length; i++)
            {
                _input.PressNumber(game.Model.Answer[i] + 1);
                yield return null;
            }
            Assert.IsTrue(seal.Done);
            Assert.AreEqual(reagents - 2, raid.Carry.Gear.Count(_configs.Loot.ReagentsId));
        }

        [UnityTest]
        public IEnumerator Skulls_AreARiddle_NotTheSealsSequence_TheNoteSaysHowManyLie()
        {
            RaidSession raid = StartRaid(PlayerClass.Wizard);
            yield return null;
            LootInteractable skulls = Find(raid, LootKind.RitualSkulls);
            StringAssert.Contains("skulls", skulls.Clue.Read(), "the note tells how many speak true");
            int candles = raid.Carry.Gear.Count(_configs.Loot.CandlesId);
            float health = _manor.Player.Health.Current;
            yield return Open(raid, LootKind.RitualSkulls);
            Assert.IsInstanceOf<SkullRiddleGame>(raid.LootHost.Game, "the skulls have their own minigame");
            var game = (SkullRiddleGame)raid.LootHost.Game;

            SkullRiddleModel first = game.Riddle;
            _input.PressNumber((first.Target + 1) % first.Skulls + 1);   // the wrong skull
            yield return null;
            Assert.Less(_manor.Player.Health.Current, health, "the liar's curse bites");
            Assert.AreEqual(candles - 1, raid.Carry.Gear.Count(_configs.Loot.CandlesId));
            Assert.AreNotSame(first, game.Riddle, "the skulls whisper a new riddle");
            Assert.IsFalse(skulls.Done);

            _input.PressNumber(game.Riddle.Target + 1);
            yield return null;
            yield return null;
            Assert.IsTrue(skulls.Done);
            Assert.AreEqual(candles - 2, raid.Carry.Gear.Count(_configs.Loot.CandlesId));
        }

        [UnityTest]
        public IEnumerator PosternDoor_LetsAnyClassIntoTheTreasury_ByPickingAMasterLock()
        {
            RaidSession raid = StartRaid(PlayerClass.Wizard);
            yield return null;
            Assert.AreEqual(1, raid.Doors.Count, "one postern into the treasury");
            LockedDoor door = raid.Doors[0];
            Assert.AreEqual(LockTier.Master, door.Tier);
            Vector3 from = door.transform.position + new Vector3(0f, 1f, -1.5f);   // library side
            Assert.IsTrue(Physics.Raycast(from, Vector3.forward, 3f), "the closed door blocks the doorway");

            var minigame = Object.FindFirstObjectByType<LockpickMinigame>();
            var picks = new ScriptedLockpickInput { Speed = 600f };
            minigame.SetInput(picks);
            Assert.IsTrue(raid.TryStartLockpicking(door), "a wizard may pick it");
            yield return null;
            picks.TargetAngle = minigame.Model.SweetSpotAngle;
            yield return new WaitForSeconds(0.4f);
            picks.TensionHeld = true;
            float start = Time.time;
            while (!door.IsOpen && Time.time - start < 4f) yield return null;
            Assert.IsTrue(door.IsOpen, "the Master lock gives");
            yield return new WaitForSeconds(1.2f);
            Physics.SyncTransforms();
            Assert.IsFalse(Physics.Raycast(from, Vector3.forward, 3f), "the doorway is clear");
            Assert.AreEqual("Treasury", _manor.Navigator.RoomName(door.transform.position + new Vector3(0f, 0f, 1f)));
        }

        [UnityTest]
        public IEnumerator RuneVault_OpensForAnyone_AndUsesUpTheLegendaryRelic()
        {
            RaidSession raid = StartRaid(PlayerClass.Rogue);
            yield return null;
            Assert.AreEqual(1, raid.Carry.Gear.Count(_configs.Loot.LegendaryId), "the relic came along from the stash");
            yield return Open(raid, LootKind.RuneVault);
            var game = (RuneVaultGame)raid.LootHost.Game;
            float start = Time.time;
            while (raid.LootHost.IsActive && Time.time - start < 30f)
            {
                if (!game.Model.Showing)
                {
                    _input.PressNumber(game.Model.Sequence[game.Model.Entered] + 1);
                }
                yield return null;
            }
            Assert.IsTrue(Find(raid, LootKind.RuneVault).Done);
            Assert.AreEqual(0, raid.Carry.Gear.Count(_configs.Loot.LegendaryId));
            Assert.GreaterOrEqual(raid.Carry.LootGold, _configs.Loot.VaultGold.x);
        }

        private static BanditAI Nearest(Vector3 point)
        {
            BanditAI best = null;
            float bestSqr = float.MaxValue;
            foreach (BanditAI b in BanditAI.Living)
            {
                float sqr = (b.transform.position - point).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = b;
                }
            }
            return best;
        }
    }
}
