using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>What the screen tells in a raid, and the three ways in which one ends: got out, killed, given up.</summary>
    public class RaidEndTests
    {
        private readonly List<Object> _owned = new List<Object>();
        private ArenaRefs _manor;
        private ArenaConfigs _configs;
        private Keyboard _keys;
        private InputSettings.EditorInputBehaviorInPlayMode _keysGoTo;
        private InputSettings.BackgroundBehavior _inBackground;
        private static int _runs;
        private bool _mapLoaded;

        [SetUp]
        public void SetUp()
        {
            _configs = new ArenaConfigs
            {
                Fighter = Own<FighterConfig>(), Longsword = Own<LongswordConfig>(), Bandit = Own<BanditConfig>(), Overwhelmed = Own<OverwhelmedConfig>(),
                Arena = Own<ArenaConfig>(), Hud = Own<HudConfig>(), Manor = Own<ManorConfig>(), Raid = Own<RaidConfig>(), Lockpick = Own<LockpickConfig>(),
                Roster = Own<ClassRoster>(), Loot = Own<LootConfig>(), Shop = Own<ShopConfig>(), FighterSkills = Own<FighterSkillsConfig>(), Perks = Own<PerkConfig>(),
            };
            _configs.Fighter.MaxHealth = 100f;
            _configs.Bandit.DetectionRadius = 0.5f;
            _configs.Bandit.DisplayName = "Bandit cutthroat";
            _configs.Raid.BellTime = 900f;
            var fighter = Own<ClassConfig>();
            (fighter.Class, fighter.Weapon, fighter.WeaponItemId) = (PlayerClass.Fighter, _configs.Longsword, "longsword");
            fighter.DefaultSkills = new[] { SkillId.ShieldBash, SkillId.IronStance };
            fighter.DefaultPerks = new PerkId[0];
            _configs.Roster.Classes = new[] { fighter };

            // Keys reach the game whether or not its window is in front (a test run has none).
            InputSettings input = InputSystem.settings;
            (_keysGoTo, _inBackground) = (input.editorInputBehaviorInPlayMode, input.backgroundBehavior);
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _keys = InputSystem.AddDevice<Keyboard>("RaidEndTestKeys");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(_keys);
            InputSettings input = InputSystem.settings;
            (input.editorInputBehaviorInPlayMode, input.backgroundBehavior) = (_keysGoTo, _inBackground);
            if (_manor?.Root != null) Object.Destroy(_manor.Root);
            _manor = null;
            foreach (Object o in _owned) Object.Destroy(o);
            _owned.Clear();
            if (_mapLoaded)     // and only then: the scene there is otherwise is the test run's own
            {
                _mapLoaded = false;
                // A map that is left loaded would stop the time and add a second player to every test after this one.
                for (int frame = 0; frame < 4; frame++) yield return null;
                Scene empty = SceneManager.CreateScene("AfterRaidEnd" + _runs++);
                SceneManager.SetActiveScene(empty);
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    Scene scene = SceneManager.GetSceneAt(i);
                    if (scene != empty && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
            Time.timeScale = 1f;
        }

        private T Own<T>() where T : ScriptableObject
        {
            T made = ScriptableObject.CreateInstance<T>();
            _owned.Add(made);
            return made;
        }

        // In the manor, with a sword and three lockpicks of the five in the stash, and 100 gold left there.
        private IEnumerator Begin()
        {
            _manor = ManorBuilder.Build(_configs, default);
            _manor.Player.SetInput(new ScriptedFighterInput());
            var stash = new StashModel();
            stash.AddGold(100);
            stash.Items.Add("longsword", 2);
            stash.Items.Add("lockpick", 5);
            _manor.Raid.UseEphemeralStash(stash);
            yield return null;
            Assert.IsTrue(_manor.Raid.BeginRaid());
            yield return null;
        }

        private RaidSession Raid => _manor.Raid;

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keys, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keys, new KeyboardState());
            yield return null;
        }

        private static string Tells(EndView end) => string.Join("\n", end.Account.Select(l => l.What + ": " + l.Value));

        private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            for (float t = 0f; !done(); t += Time.unscaledDeltaTime)
            {
                Assert.Less(t, seconds, what);
                yield return null;
            }
        }

        // ---------- how it ends ----------

        [UnityTest]
        public IEnumerator GettingOut_TellsWhatWasFound_WhatWasUsedUp_AndWhatTheStashHoldsNow()
        {
            yield return Begin();
            Raid.Carry.AddLootGold(125);
            string treasure = _configs.Shop.Treasures[0].ItemId;
            int price = _configs.Shop.TreasurePrices()[treasure];
            Raid.Carry.LootItems.Add(treasure, 2);
            int picks = Raid.Carry.Gear.Count("lockpick");
            Assert.Greater(picks, 1, "there are lockpicks along");
            Raid.Carry.Gear.TryRemove("lockpick");
            BanditAI felled = BanditAI.Living.First();
            for (int blow = 0; blow < 50 && !felled.IsDead; blow++) felled.ReceiveHit(new Hit(100000f, _manor.Player.transform.position, _manor.Player.gameObject));

            Raid.Extract();

            Assert.IsTrue(Raid.End.IsShown, "at once");
            Assert.IsFalse(Raid.RaidDisplay.Visible, "the raid's own display is gone");
            Assert.IsTrue(_manor.Hud.Hidden, "and the fight's");
            EndView end = Raid.LastAccount;
            Assert.IsTrue(end.GotOut);
            string tells = Tells(end);
            StringAssert.Contains("Enemies felled: 1", tells);
            StringAssert.Contains("Gold found: 125", tells);
            StringAssert.Contains($"prices: {price * 2}", tells);
            StringAssert.Contains($"All in all: {125 + price * 2}", tells);
            StringAssert.DoesNotContain("Killed", tells);
            StringAssert.Contains("225 gold", end.Note, "a hundred were there before");
            StringAssert.Contains("Used up: lockpick", end.BroughtNote);
            Assert.AreEqual("Longsword", end.Weapon.Name);
            Assert.AreEqual(picks - 1, end.Bag.Single(s => s.Name == "Lockpick").Count);
            Assert.AreEqual(2, end.Found.Single().Count);
        }

        [UnityTest]
        public IEnumerator ADeath_IsSeenFirst_AndThePageNamesTheKiller()
        {
            yield return Begin();
            Raid.Carry.AddLootGold(40);
            BanditAI killer = BanditAI.Living.First();
            _manor.Player.ReceiveHit(new Hit(100000f, killer.transform.position, killer.gameObject));

            Assert.AreEqual(RaidSession.Phase.Summary, Raid.CurrentPhase);
            Assert.IsFalse(Raid.End.IsShown, "first the fall is seen");
            yield return Until(() => Raid.End.IsShown, 3f, "the page comes");
            EndView end = Raid.LastAccount;
            Assert.IsFalse(end.GotOut);
            string tells = Tells(end);
            Assert.IsNotEmpty(killer.Config.DisplayName);
            StringAssert.Contains("Killed by: " + killer.Config.DisplayName, tells);
            StringAssert.Contains("Gold lost: 40", tells);
            StringAssert.DoesNotContain("All in all", tells);
            StringAssert.Contains("100 gold", end.Note, "the stash is as it was");
            Assert.AreEqual("Longsword", end.Weapon.Name, "what was lost is still told");
        }

        [UnityTest]
        public IEnumerator ADeath_ByATrap_NamesTheThingItWasOn_AndByAnEarlierBlowDoesNot()
        {
            yield return Begin();
            BanditAI bandit = BanditAI.Living.First();
            _manor.Player.ReceiveHit(new Hit(1f, bandit.transform.position, bandit.gameObject));
            LootInteractable coffer = Raid.LootSpots.First(l => l != null && l.Kind == LootKind.TrappedChest);
            LootContext work = Raid.LootContext();
            work.WorkedOn = coffer.gameObject;
            work.Hurt(100000f);

            Assert.IsTrue(_manor.Player.IsDead);
            StringAssert.Contains("Killed by: " + coffer.DisplayName, Tells(Raid.LastAccount));
        }

        [UnityTest]
        public IEnumerator GivingUp_NamesNobody()
        {
            yield return Begin();
            BanditAI bandit = BanditAI.Living.First();
            _manor.Player.ReceiveHit(new Hit(1f, bandit.transform.position, bandit.gameObject));
            Raid.AbandonRaid();
            Assert.IsTrue(Raid.End.IsShown);
            Assert.AreEqual("You gave up", Raid.LastAccount.Title);
            StringAssert.DoesNotContain("Killed", Tells(Raid.LastAccount));
        }

        [UnityTest]
        public IEnumerator TheTimeInside_StandsStillWhileTheGameIsPaused()
        {
            yield return Begin();
            yield return new WaitForSeconds(0.3f);
            float inside = Raid.TimeInside;
            Assert.Greater(inside, 0.2f);
            Raid.GetComponent<PauseMenu>().Open();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(inside, Raid.TimeInside, 0.05f);
        }

        // From the end page back to the raid page, in the map as it is played.
        [UnityTest]
        public IEnumerator Enter_LeadsToTheRaidPage_ButNotBeforeThePageHasCome()
        {
            _mapLoaded = true;
            yield return SceneManager.LoadSceneAsync("AshfordManorGreybox", LoadSceneMode.Single);
            yield return null;
            var raid = Object.FindFirstObjectByType<RaidSession>();
            Assert.IsTrue(raid.BeginEphemeralRaid(PlayerClass.Fighter));
            for (int frame = 0; frame < 20; frame++) yield return null;       // the first frames of a map are long ones
            raid.AbandonRaid();
            yield return Press(Key.Enter);
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.IsTrue(raid != null && raid.End.IsShown, "pressed too early: it stays");
            Assert.IsTrue(raid.End.CanLeave, "the page has come");
            yield return Press(Key.Enter);
            yield return Until(() => raid == null, 10f, "the map is laid out anew");
            yield return null;
            yield return null;
            var next = Object.FindFirstObjectByType<RaidSession>();
            next.UseEphemeralStash();
            Assert.AreEqual(RaidSession.Phase.Stash, next.CurrentPhase);
            Assert.AreEqual(HubTab.Lobby, next.CurrentTab);
        }

        // ---------- what is told meanwhile ----------

        private static string Written(string canvas) => string.Join("\n", GameObject.Find(canvas).GetComponentsInChildren<Text>().Where(t => t.enabled && t.text.Length > 0).Select(t => t.text));

        [UnityTest]
        public IEnumerator TheFightsDisplay_WarnsOfTooMany_AndSaysNothingOfAFairFight()
        {
            yield return Begin();
            var few = new[] { new object(), new object() };
            foreach (object one in few) _manor.Player.Engagement.Tracker.Engage(one);
            yield return null;
            string fair = Written("HudCanvas");
            StringAssert.DoesNotContain("on you", fair);
            StringAssert.DoesNotContain("ngaged", fair, "the old line that always stood there");
            var more = new[] { new object(), new object(), new object() };
            foreach (object one in more) _manor.Player.Engagement.Tracker.Engage(one);
            yield return null;
            StringAssert.Contains("Overwhelmed\n5 on you", Written("HudCanvas"));
            foreach (object one in more) _manor.Player.Engagement.Tracker.Disengage(one);
            yield return null;
            StringAssert.DoesNotContain("on you", Written("HudCanvas"));
        }

        [UnityTest]
        public IEnumerator WithLittleHealthLeft_TheEdgesTurnRed_AndTheNumberWarns()
        {
            yield return Begin();
            CombatHud hud = _manor.Hud;
            yield return null;
            Assert.AreEqual(0f, hud.LowHealthShown);
            _manor.Player.Suffer(50f, null);
            yield return null;
            Assert.AreEqual(0f, hud.LowHealthShown, "half is not little");
            _manor.Player.Suffer(28f, null);
            yield return null;
            float some = hud.LowHealthShown;
            Assert.Greater(some, 0.1f);
            StringAssert.Contains("22", Written("HudCanvas"));
            _manor.Player.Suffer(20f, null);
            yield return null;
            Assert.Greater(hud.LowHealthShown, some, "the less there is, the redder");
        }

        [UnityTest]
        public IEnumerator AtALock_ThePromptTellsItsKind_AndHowManyLockpicksThereAre()
        {
            yield return Begin();
            LockedChest chest = Raid.Chests.First(c => c != null && c.gameObject.activeInHierarchy);
            var body = _manor.Player.GetComponent<CharacterController>();
            body.enabled = false;
            _manor.Player.transform.position = chest.transform.position + chest.transform.forward * 1.5f;
            body.enabled = true;
            Vector3 to = chest.InteractPoint - _manor.Player.Eyes.position;
            _manor.Player.SetViewAngles(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
            yield return null;
            yield return null;
            Assert.AreEqual(chest, Raid.Target);
            int picks = Raid.Carry.Gear.Count("lockpick");
            string words = Raid.RaidDisplay.Words();
            StringAssert.Contains("F\nPick the lock\n" + LockTiers.Name(chest.Tier) + " lock", words);
            StringAssert.Contains($"{picks} lockpicks", words);
            Raid.Carry.Gear.TryRemove("lockpick", picks - 1);
            yield return null;
            StringAssert.Contains("1 lockpick", Raid.RaidDisplay.Words());
            StringAssert.DoesNotContain("1 lockpicks", Raid.RaidDisplay.Words());

            Assert.IsTrue(Raid.TryStartLockpicking(chest));
            yield return null;
            StringAssert.DoesNotContain("Pick the lock", Raid.RaidDisplay.Words(), "not while it is being picked");
            Raid.Minigame.Close("");
            yield return null;
            yield return null;
            StringAssert.Contains("Pick the lock", Raid.RaidDisplay.Words(), "there again after stepping back from it with nothing used up");
            Raid.Carry.Gear.TryRemove("lockpick");
            yield return null;
            yield return null;
            StringAssert.Contains("no lockpicks left", Raid.RaidDisplay.Words());
            StringAssert.DoesNotContain("Pick the lock", Raid.RaidDisplay.Words());
        }
    }
}
