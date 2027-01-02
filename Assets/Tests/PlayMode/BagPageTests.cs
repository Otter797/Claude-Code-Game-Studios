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
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>What is found in a raid stays where it was found until it is taken into the bag, and only what has room there comes along.</summary>
    public class BagPageTests
    {
        private const string Lockpick = "lockpick", Chalice = "silver_chalice", Idol = "golden_idol", Ring = "jeweled_ring", Candlestick = "gold_candlestick";

        private readonly List<Object> _owned = new List<Object>();
        private ArenaRefs _manor;
        private ArenaConfigs _configs;
        private InventoryScreen _page;
        private Keyboard _keys;
        private InputSettings.EditorInputBehaviorInPlayMode _keysGoTo;
        private InputSettings.BackgroundBehavior _inBackground;

        [SetUp]
        public void SetUp()
        {
            _configs = new ArenaConfigs
            {
                Fighter = Own<FighterConfig>(), Longsword = Own<LongswordConfig>(), Bandit = Own<BanditConfig>(), Overwhelmed = Own<OverwhelmedConfig>(),
                Arena = Own<ArenaConfig>(), Hud = Own<HudConfig>(), Manor = Own<ManorConfig>(), Raid = Own<RaidConfig>(), Lockpick = Own<LockpickConfig>(),
                Roster = Own<ClassRoster>(), Loot = Own<LootConfig>(), Shop = Own<ShopConfig>(), FighterSkills = Own<FighterSkillsConfig>(), Perks = Own<PerkConfig>(),
            };
            _configs.Fighter.MaxHealth = 100000f;
            _configs.Bandit.DetectionRadius = 0.5f;
            // What is in a chest is what the test puts there.
            (_configs.Raid.FindsShare, _configs.Raid.SupplyChance, _configs.Raid.SearchSeconds) = (Vector2.zero, 0f, 0.1f);
            ClassConfig fighter = Own<ClassConfig>();
            (fighter.Class, fighter.Weapon, fighter.WeaponItemId) = (PlayerClass.Fighter, _configs.Longsword, "longsword");
            _configs.Roster.Classes = new[] { fighter };

            InputSettings input = InputSystem.settings;
            (_keysGoTo, _inBackground) = (input.editorInputBehaviorInPlayMode, input.backgroundBehavior);
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _keys = InputSystem.AddDevice<Keyboard>("BagTestKeys");
        }

        [TearDown]
        public void TearDown()
        {
            InputSystem.RemoveDevice(_keys);
            InputSettings input = InputSystem.settings;
            (input.editorInputBehaviorInPlayMode, input.backgroundBehavior) = (_keysGoTo, _inBackground);
            Time.timeScale = 1f;
            foreach (GroundSack sack in Object.FindObjectsByType<GroundSack>(FindObjectsSortMode.None)) Object.Destroy(sack.gameObject);
            if (_manor?.Root != null) Object.Destroy(_manor.Root);
            foreach (Object o in _owned) Object.Destroy(o);
            _owned.Clear();
        }

        private T Own<T>() where T : ScriptableObject
        {
            T made = ScriptableObject.CreateInstance<T>();
            _owned.Add(made);
            return made;
        }

        private RaidSession Raid => _manor.Raid;
        private FighterController Player => _manor.Player;
        private RaidCarry Carry => Raid.Carry;

        // In the manor with a sword in hand and three lockpicks in the bag, and nobody about.
        private IEnumerator Begin(System.Action<RaidSession> pack = null)
        {
            _manor = ManorBuilder.Build(_configs, default);
            Player.SetInput(new ScriptedFighterInput());
            var stash = new StashModel();
            stash.Items.Add("longsword", 2);
            stash.Items.Add(Lockpick, 3);
            Raid.UseEphemeralStash(stash);
            yield return null;
            if (pack != null)
            {
                Raid.ShowTab(HubTab.Stash);
                yield return null;
                pack(Raid);
            }
            Assert.IsTrue(Raid.BeginRaid());
            foreach (BanditAI enemy in BanditAI.Living.ToArray()) enemy.gameObject.SetActive(false);
            _page = Raid.GetComponent<InventoryScreen>();
            yield return null;
        }

        private LockedChest Chest => Raid.Chests.First(c => c != null && c.gameObject.activeInHierarchy);

        private void StandBefore(Transform thing, Vector3 look, float away = 1.5f)
        {
            var body = Player.GetComponent<CharacterController>();
            body.enabled = false;
            Player.transform.position = thing.position + thing.forward * away;
            body.enabled = true;
            LookAt(look);
        }

        private void LookAt(Vector3 point)
        {
            Vector3 to = point - Player.Eyes.position;
            Player.SetViewAngles(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
        }

        // Picks the lock of a chest with so much in it, and stands before it.
        private IEnumerator OpenChest(LockedChest chest, int gold, string treasure, params string[] more)
        {
            chest.SetContents(gold, treasure, LockTier.Novice);
            StandBefore(chest.transform, chest.InteractPoint);
            var picks = new ScriptedLockpickInput { Speed = 3000f };
            Raid.Minigame.SetInput(picks);
            Assert.IsTrue(Raid.TryStartLockpicking(chest));
            picks.TargetAngle = Raid.Minigame.Model.SweetSpotAngle;
            yield return Until(() => Mathf.Abs(Raid.Minigame.Model.PickAngle - Raid.Minigame.Model.SweetSpotAngle) < 1f, 3f, "the pick is where it is to be");     // else it breaks
            picks.TensionHeld = true;
            yield return Until(() => chest.IsOpen && !Raid.Minigame.IsActive, 6f, "the lock gives");
            foreach (string id in more)
            {
                _configs.Raid.SizeOf(id, out int wide, out int high);
                Assert.IsNotNull(Raid.BoxOf(chest).Store.Add(id, 1, wide, high));
            }
        }

        private IEnumerator Seen()
        {
            yield return Until(() => _page.IsOpen, 3f, "the page opens");
            yield return Until(() => !Raid.Box.HasUnseen, 5f, "all has come to light");
            yield return null;
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds, string what)
        {
            for (float t = 0f; !done(); t += Time.unscaledDeltaTime)
            {
                Assert.Less(t, seconds, what);
                yield return null;
            }
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keys, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(_keys, new KeyboardState());
            yield return null;
        }

        private static int IndexOf(IReadOnlyList<GridStore.Block> shown, string id)
        {
            for (int i = 0; i < shown.Count; i++)
                if (shown[i].Id == id) return i;
            Assert.Fail(id + " is not shown");
            return -1;
        }

        private IEnumerator Click(ItemGrid grid, IReadOnlyList<GridStore.Block> shown, string id)
        {
            grid.Block(IndexOf(shown, id)).onClick.Invoke();
            yield return null;
        }

        private static string Ids(IEnumerable<GridStore.Block> blocks) => string.Join(" ", blocks.Select(b => b.Id + (b.Count > 1 ? "x" + b.Count : "")).OrderBy(s => s));

        // ---------- what was opened ----------

        [UnityTest]
        public IEnumerator AChest_KeepsWhatIsInIt_UntilItIsTakenOut()
        {
            yield return Begin();
            LockedChest chest = Chest;
            yield return OpenChest(chest, 40, Chalice);
            yield return new WaitForSeconds(_configs.Raid.LidOpens * 0.5f);
            Assert.IsFalse(_page.IsOpen, "its lid is seen to open first");
            Assert.AreEqual(0, Carry.LootGold);
            yield return Seen();
            Assert.AreEqual("coinsx40 " + Chalice, Ids(_page.InBox));
            Assert.AreEqual((0, 0), (Carry.LootGold, Carry.LootItems.TotalCount), "looking takes nothing");

            yield return Click(_page.BoxGrid, _page.InBox, Chalice);
            Assert.AreEqual(1, Carry.LootItems.Count(Chalice));
            Assert.AreEqual("coinsx40", Ids(_page.InBox));
            Assert.AreEqual(Lockpick + "x3 " + Chalice, Ids(_page.InBag));
            yield return Click(_page.BoxGrid, _page.InBox, LootBox.Coins);
            Assert.AreEqual(40, Carry.LootGold);
            Assert.AreEqual(Lockpick + "x3 " + Chalice, Ids(_page.InBag), "coins go into the purse");
            Assert.AreEqual(40 + _configs.Shop.TreasurePrices()[Chalice], _page.WorthShown);

            yield return Click(_page.BagGrid, _page.InBag, Chalice);
            Assert.AreEqual(0, Carry.LootItems.Count(Chalice), "and back into the chest");
            Assert.AreEqual(Chalice, Ids(_page.InBox));
            Assert.IsEmpty(Object.FindObjectsByType<GroundSack>(FindObjectsSortMode.None), "nothing lies on the floor");

            // Later it can be looked into again.
            yield return Press(Key.Tab);
            Assert.IsFalse(_page.IsOpen);
            yield return null;
            Assert.AreEqual(chest, Raid.Target);
            StringAssert.Contains("Look into the chest\none thing left", Raid.RaidDisplay.Words());
            var hands = (ScriptedFighterInput)Player.CurrentInput;
            hands.PressInteract();
            yield return Until(() => _page.IsOpen, 1f, "it opens again");
            Assert.AreEqual(Chalice, Ids(_page.InBox));
        }

        [UnityTest]
        public IEnumerator AnEmptiedChest_IsNotOfferedAnyMore([Values(false, true)] bool withAKey)
        {
            yield return Begin();
            LockedChest chest = Chest;
            yield return OpenChest(chest, 40, Chalice);
            yield return Seen();
            if (withAKey) yield return Press(Key.F);
            else
            {
                yield return Click(_page.BoxGrid, _page.InBox, Chalice);
                yield return Click(_page.BoxGrid, _page.InBox, LootBox.Coins);
                Assert.IsTrue(_page.IsOpen, "one may still put something into it");
                yield return Press(Key.Escape);
            }
            yield return Until(() => !_page.IsOpen, 2f, "with all taken by F it closes by itself");
            Assert.AreEqual((40, 1), (Carry.LootGold, Carry.LootItems.Count(Chalice)));
            yield return null;
            yield return null;
            Assert.IsFalse(Raid.HasMore(chest));
            Assert.AreNotEqual(chest, Raid.Target);
            Assert.IsFalse(Raid.GetComponent<PauseMenu>().IsOpen, "the key that closed the bag opens nothing else");
        }

        [UnityTest]
        public IEnumerator ThingsComeToLight_OneAfterAnother_AndWhatIsNotSeen_CannotBeTaken()
        {
            _configs.Raid.SearchSeconds = 0.4f;
            yield return Begin();
            yield return OpenChest(Chest, 40, Chalice);
            yield return Until(() => _page.IsOpen, 3f, "the page opens");
            Assert.AreEqual(2, _page.InBox.Count(b => !b.Seen), "what it is cannot be told yet");
            int hidden = IndexOf(_page.InBox, Chalice);
            StringAssert.StartsWith("?", _page.BoxGrid.TipOf(hidden));
            Assert.IsNull(_page.BoxGrid.IconOf(hidden));
            Assert.IsFalse(_page.BoxGrid.Block(hidden).interactable);
            Assert.IsFalse(Raid.TakeOut(_page.InBox[hidden]));
            Assert.AreEqual(0, Raid.TakeAll());
            yield return Until(() => _page.InBox.Any(b => b.Seen), 1f, "the first");
            Assert.AreEqual(1, _page.InBox.Count(b => !b.Seen), "and the other after it");
            yield return Until(() => _page.InBox.All(b => b.Seen), 1f, "the second");
            yield return null;
            StringAssert.StartsWith("Silver chalice", _page.BoxGrid.TipOf(IndexOf(_page.InBox, Chalice)));
        }

        [UnityTest]
        public IEnumerator ThePage_StaysShut_WhenThePlayerWalkedOff_OrWasHit([Values("walks", "is hit")] string what)
        {
            yield return Begin();
            LockedChest chest = Chest;
            yield return OpenChest(chest, 40, null);
            if (what == "walks") StandBefore(chest.transform, chest.InteractPoint, away: 6f);
            else Player.ReceiveHit(new Hit(5f, Player.transform.position + Vector3.forward, null));
            yield return new WaitForSeconds(_configs.Raid.LidOpens + 0.5f);
            Assert.IsFalse(_page.IsOpen);
            Assert.IsTrue(Raid.HasMore(chest), "nothing is lost by it");
        }

        [UnityTest]
        public IEnumerator ABlow_ClosesThePage_AndTheRestStaysWhereItIs()
        {
            yield return Begin();
            LockedChest chest = Chest;
            yield return OpenChest(chest, 40, Chalice);
            yield return Seen();
            yield return Click(_page.BoxGrid, _page.InBox, LootBox.Coins);
            Player.ReceiveHit(new Hit(5f, Player.transform.position + Vector3.forward, null));
            yield return null;
            Assert.IsFalse(_page.IsOpen);
            Assert.AreEqual(40, Carry.LootGold);
            Assert.AreEqual(Chalice, Ids(Raid.BoxOf(chest).Store.Blocks));
        }

        // ---------- what has room ----------

        [UnityTest]
        public IEnumerator TakingAll_BeginsWithTheDearest_AndSaysWhatHasNoRoom()
        {
            (_configs.Raid.BagColumns, _configs.Raid.BagRows) = (4, 3);       // the lockpicks leave room for the idol and small things
            yield return Begin();
            LockedChest chest = Chest;
            yield return OpenChest(chest, 40, Candlestick, Idol, Ring);
            yield return Seen();
            yield return Press(Key.F);
            Assert.AreEqual(40, Carry.LootGold);
            Assert.AreEqual(1, Carry.LootItems.Count(Idol), "the dearest");
            Assert.AreEqual(1, Carry.LootItems.Count(Ring), "what still had room");
            Assert.AreEqual(0, Carry.LootItems.Count(Candlestick));
            StringAssert.Contains("No room in your bag", Raid.LastMessage);
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(_page.IsOpen, "one chooses now");
            Assert.AreEqual(Candlestick, Ids(_page.InBox));
            // One thing out, the other in.
            yield return Click(_page.BoxGrid, _page.InBox, Candlestick);
            StringAssert.Contains("No room in your bag for the gold candlestick", Raid.LastMessage);
            yield return Click(_page.BagGrid, _page.InBag, Idol);
            yield return Click(_page.BoxGrid, _page.InBox, Candlestick);
            Assert.AreEqual((0, 1), (Carry.LootItems.Count(Idol), Carry.LootItems.Count(Candlestick)));
            Assert.AreEqual(Idol, Ids(Raid.BoxOf(chest).Store.Blocks));
        }

        [UnityTest]
        public IEnumerator LooseTreasure_WithoutRoom_StaysWhereItIs_AndThePromptTellsWhy()
        {
            (_configs.Raid.BagColumns, _configs.Raid.BagRows) = (2, 1);       // full of lockpicks
            yield return Begin();
            TreasurePickup treasure = Raid.Pickups.First(p => p.gameObject.activeInHierarchy);
            StandBefore(treasure.transform, treasure.InteractPoint, 0.9f);
            yield return null;
            yield return null;
            Assert.AreEqual(treasure, Raid.Target);
            StringAssert.Contains(treasure.DisplayName + "\nno room for it in your bag", Raid.RaidDisplay.Words());
            Assert.IsFalse(Raid.TryTakeTreasure(treasure));
            Assert.IsFalse(treasure.IsTaken);
            Assert.AreEqual(0, Carry.LootItems.TotalCount);
            Carry.Gear.TryRemove(Lockpick, 3);
            yield return null;
            yield return null;
            _configs.Raid.SizeOf(treasure.ItemId, out int wide, out int high);
            bool fits = Mathf.Min(wide, high) == 1 && Mathf.Max(wide, high) <= 2;
            Assert.AreEqual(fits, Raid.TryTakeTreasure(treasure), "with the lockpicks gone there are two cells");
        }

        [UnityTest]
        public IEnumerator APurse_GoesStraightIntoTheBag_AndWhatHasNoRoom_FallsBeforeTheFeet([Values(true, false)] bool room)
        {
            _configs.Loot.PickpocketGold = new Vector2Int(20, 20);
            (_configs.Loot.TreasureChance, _configs.Loot.PurseTreasures) = (1f, new[] { Ring });
            if (!room) (_configs.Raid.BagColumns, _configs.Raid.BagRows) = (2, 1);
            yield return Begin();
            LootInteractable purse = Raid.LootSpots.First(l => l != null && l.Kind == LootKind.Pickpocket);
            string said = purse.Resolve(PuzzleState.Solved, Raid.LootContext());
            Assert.AreEqual(20, Carry.LootGold);
            Assert.AreEqual(room ? 1 : 0, Carry.LootItems.Count(Ring));
            StringAssert.StartsWith("+20 gold", said);
            StringAssert.Contains(room ? "jeweled ring" : "No room in your bag for the rest: it lies before you.", said);
            yield return new WaitForSeconds(_configs.Raid.LidOpens + 0.3f);
            Assert.IsFalse(_page.IsOpen, "a purse is not looked through");
            Assert.IsFalse(Raid.HasMore(purse), "whoever it was cut from has nothing of it");
            GroundSack[] sacks = Object.FindObjectsByType<GroundSack>(FindObjectsSortMode.None);
            Assert.AreEqual(room ? 0 : 1, sacks.Length);
            if (!room) Assert.AreEqual(Ring, Ids(Raid.BoxOf(sacks[0]).Store.Blocks));
        }

        [UnityTest]
        public IEnumerator TheRelic_IsNotTried_WithoutRoomForIt()
        {
            (_configs.Raid.BagColumns, _configs.Raid.BagRows) = (3, 1);
            yield return Begin();
            LootInteractable altar = Raid.LootSpots.First(l => l != null && l.Kind == LootKind.CursedRelic);
            Assert.IsFalse(Raid.TryStartLoot(altar));
            StringAssert.Contains("no room for it in your bag (2 by 2)", Raid.LastMessage);
            Assert.IsFalse(altar.Done);
        }

        [UnityTest]
        public IEnumerator ARiddlesHoard_IsWorthWhatItsGoldIs_AndWaitsInIt()
        {
            (_configs.Loot.SafeGold, _configs.Loot.TreasureChance, _configs.Raid.FindsShare) = (new Vector2Int(150, 150), 0f, Vector2.one);
            yield return Begin();
            LootInteractable safe = Raid.LootSpots.First(l => l != null && l.Kind == LootKind.Safe);
            Assert.AreEqual("", safe.Resolve(PuzzleState.Solved, Raid.LootContext()), "nothing is said: one sees it");
            Assert.AreEqual((0, 0), (Carry.LootGold, Carry.LootItems.TotalCount));
            LootBox box = Raid.BoxOf(safe);
            Assert.AreEqual(safe.DisplayName, box.Name);
            Dictionary<string, int> prices = _configs.Shop.TreasurePrices();
            Assert.Greater(box.Store.Blocks.Count(b => b.Id != LootBox.Coins), 0);
            Assert.AreEqual(150, box.Store.Blocks.Sum(b => b.Id == LootBox.Coins ? b.Count : prices[b.Id]));
        }

        // ---------- what is put down ----------

        [UnityTest]
        public IEnumerator WhatIsPutDown_LiesInASack_AndStaysBehind()
        {
            yield return Begin();
            StandBefore(Chest.transform, Chest.transform.position + Chest.transform.forward * 5f, 2f);
            yield return Press(Key.Tab);
            Assert.IsTrue(_page.IsOpen);
            Assert.AreEqual(0, _page.InBox.Count);
            yield return Click(_page.BagGrid, _page.InBag, Lockpick);
            Assert.AreEqual(0, Carry.Gear.Count(Lockpick));
            GroundSack sack = Object.FindObjectsByType<GroundSack>(FindObjectsSortMode.None).Single();
            Assert.AreEqual(Player.transform.position.y, sack.transform.position.y, 0.06f, "it lies on the floor");
            Assert.Less(Vector3.Distance(sack.transform.position, Player.transform.position), 1.2f);
            yield return Press(Key.Tab);
            Assert.IsNull(sack.GetComponentInChildren<Collider>(), "nobody stumbles over it");

            LookAt(sack.InteractPoint);
            yield return null;
            yield return null;
            Assert.AreEqual(sack, Raid.Target);
            StringAssert.Contains("Look into the sack", Raid.RaidDisplay.Words());
            Assert.IsTrue(Raid.LookInto(sack));
            yield return null;
            yield return Click(_page.BoxGrid, _page.InBox, Lockpick);
            Assert.AreEqual(3, Carry.Gear.Count(Lockpick), "all three are back");
            _page.Close();
            yield return null;
            Assert.IsTrue(sack == null, "an empty sack does not stay");

            // Put down again, and left there.
            Assert.IsTrue(_page.Open());
            yield return Click(_page.BagGrid, _page.InBag, Lockpick);
            _page.Close();
            Raid.Extract();
            Assert.AreEqual(0, Raid.Stash.Items.Count(Lockpick), "they did not come out with the player");
            Assert.AreEqual("Left there: lockpick \u00D73", Raid.LastAccount.BroughtNote);
        }

        [UnityTest]
        public IEnumerator FoundSupplies_JoinTheirLike_AndCountAsFinds()
        {
            (_configs.Raid.SupplyChance, _configs.Raid.Supplies) = (1f, new[] { new ItemCount(Lockpick, 1) });
            yield return Begin();
            yield return OpenChest(Chest, 40, null);
            yield return Seen();
            int had = Carry.Gear.Count(Lockpick);
            yield return Click(_page.BoxGrid, _page.InBox, Lockpick);
            Assert.AreEqual(had + 1, Carry.Gear.Count(Lockpick));
            Assert.AreEqual(1, _page.InBag.Count, "one block of them");
            Carry.Gear.Add("holy_water", 2);
            _page.Close();
            Raid.Extract();
            EndView end = Raid.LastAccount;
            Assert.AreEqual(3, end.Bag.Single().Count, "as many as were brought");
            CollectionAssert.AreEquivalent(new[] { ("Lockpick", had - 2), ("Holy water", 2) }, end.Found.Select(s => (s.Name, s.Count)).ToList());
            Assert.AreEqual("", end.BroughtNote);
        }

        [UnityTest]
        public IEnumerator WhatWasFoundAndUsedUp_IsToldAsUsedUp()
        {
            (_configs.Raid.SupplyChance, _configs.Raid.Supplies) = (1f, new[] { new ItemCount(Lockpick, 1) });
            yield return Begin();
            yield return OpenChest(Chest, 40, null);
            yield return Seen();
            yield return Click(_page.BoxGrid, _page.InBox, Lockpick);
            _page.Close();
            Carry.Gear.TryRemove(Lockpick, 3);
            Raid.Extract();
            Assert.AreEqual("Used up: lockpick \u00D73", Raid.LastAccount.BroughtNote, "three of the four there were");
            Assert.AreEqual(1, Raid.LastAccount.Bag.Single().Count);
        }

        // ---------- how it lies ----------

        [UnityTest]
        public IEnumerator TheBag_IsPackedInTheRaid_AsItWasInTheStash()
        {
            yield return Begin(raid => Assert.IsTrue(raid.MoveInBag(Lockpick, 8, 2, turned: true)));
            GridStore.Block picks = Raid.Bag.Store.Find(Lockpick);
            Assert.AreEqual((8, 2, true), (picks.Column, picks.Row, picks.Turned));
            Assert.IsTrue(_page.Open());
            int shown = IndexOf(_page.InBag, Lockpick);
            Assert.AreEqual(new Vector2Int(8, 2), _page.BagGrid.CellOf(shown));
            Assert.AreEqual(new Vector2Int(1, 2), _page.BagGrid.SizeOf(shown));
        }

        [UnityTest]
        public IEnumerator R_TurnsTheThingUnderThePointer_AndTheOneThatIsDragged()
        {
            yield return Begin();
            Assert.IsTrue(_page.Open());
            yield return null;
            GridStore.Block picks = _page.InBag[IndexOf(_page.InBag, Lockpick)];
            GameObject block = _page.BagGrid.Block(0).gameObject;
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(block, pointer, ExecuteEvents.pointerEnterHandler);
            yield return Press(Key.R);
            Assert.IsTrue(picks.Turned);
            Assert.AreEqual(new Vector2Int(1, 2), _page.BagGrid.SizeOf(0));
            ExecuteEvents.Execute(block, pointer, ExecuteEvents.pointerExitHandler);
            yield return Press(Key.R);
            Assert.IsTrue(picks.Turned, "nothing is under the pointer now");

            // Taken up by its upper cell, turned in the hand, and laid down with that cell on column 5, row 3.
            RectTransform grid = _page.BagGrid.Root;
            float cell = grid.rect.width / _page.BagGrid.Columns;
            Vector2 At(float column, float row) => RectTransformUtility.WorldToScreenPoint(null, grid.TransformPoint(new Vector3(column * cell, -row * cell, 0f)));
            pointer.position = pointer.pressPosition = At(picks.Column + 0.5f, picks.Row + 0.5f);
            pointer.pointerDrag = block;
            ExecuteEvents.Execute(block, pointer, ExecuteEvents.beginDragHandler);
            yield return Press(Key.R);
            pointer.position = At(5.5f, 3.5f);
            ExecuteEvents.Execute(grid.gameObject, pointer, ExecuteEvents.dropHandler);
            ExecuteEvents.Execute(block, pointer, ExecuteEvents.endDragHandler);
            Assert.AreEqual((5, 3, false), (picks.Column, picks.Row, picks.Turned));
            yield return null;
            Assert.AreEqual(new Vector2Int(2, 1), _page.BagGrid.SizeOf(0));
        }

        [UnityTest]
        public IEnumerator ADraggedThing_LiesWhereItWasDropped_AndNotOverAnother()
        {
            yield return Begin();
            yield return OpenChest(Chest, 40, Chalice);
            yield return Seen();
            int chalice = IndexOf(_page.InBox, Chalice);
            yield return Drop(_page.BoxGrid, chalice, _page.BagGrid, 7, 3);
            GridStore.Block inBag = Raid.Bag.Store.Find(Chalice);
            Assert.AreEqual((7, 3), (inBag.Column, inBag.Row));
            Assert.AreEqual(1, Carry.LootItems.Count(Chalice));
            yield return Drop(_page.BagGrid, IndexOf(_page.InBag, Lockpick), _page.BagGrid, 7, 4);
            Assert.AreEqual((0, 0), (Raid.Bag.Store.Find(Lockpick).Column, Raid.Bag.Store.Find(Lockpick).Row), "the chalice lies there");
            StringAssert.Contains("No room there", Raid.LastMessage);
            yield return Drop(_page.BagGrid, IndexOf(_page.InBag, Chalice), _page.BoxGrid, 4, 2);
            GridStore.Block inBox = Raid.Box.Store.Find(Chalice);
            Assert.AreEqual((4, 2), (inBox.Column, inBox.Row));
            Assert.AreEqual(0, Carry.LootItems.Count(Chalice));
        }

        // Takes a block by its first cell and drops it with that on a cell of a grid.
        private static IEnumerator Drop(ItemGrid from, int index, ItemGrid onto, int column, int row)
        {
            GameObject block = from.Block(index).gameObject;
            Vector2Int lies = from.CellOf(index);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, pointerDrag = block };
            pointer.position = pointer.pressPosition = Middle(from, lies.x, lies.y);
            ExecuteEvents.Execute(block, pointer, ExecuteEvents.beginDragHandler);
            pointer.position = Middle(onto, column, row);
            ExecuteEvents.Execute(onto.Root.gameObject, pointer, ExecuteEvents.dropHandler);
            ExecuteEvents.Execute(block, pointer, ExecuteEvents.endDragHandler);
            yield return null;
        }

        private static Vector2 Middle(ItemGrid grid, int column, int row)
        {
            float cell = grid.Root.rect.width / grid.Columns;
            return RectTransformUtility.WorldToScreenPoint(null, grid.Root.TransformPoint(new Vector3((column + 0.5f) * cell, -(row + 0.5f) * cell, 0f)));
        }
    }
}
