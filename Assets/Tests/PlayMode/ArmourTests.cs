using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.Skills;
using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>Armour as it is put on and taken off, brought along, lost, found, sold and felt: between raids and in one.</summary>
    public class ArmourTests
    {
        private const string Cap = "leather_cap", Jerkin = "leather_jerkin", Gloves = "leather_gloves", Boots = "leather_boots";
        private const string Coif = "mail_coif", Hauberk = "mail_hauberk", MailGloves = "mail_gauntlets", Cuirass = "steel_cuirass";
        private const string Sword = "longsword", Mace = "mace", Daggers = "daggers", Idol = "golden_idol";

        private readonly List<Object> _owned = new List<Object>();
        private ArenaRefs _manor;
        private ArenaConfigs _configs;
        private ClassConfig _fighter, _rogue;
        private string _saved;

        [SetUp]
        public void SetUp()
        {
            _configs = new ArenaConfigs
            {
                Fighter = Own<FighterConfig>(), Longsword = Own<LongswordConfig>(), Bandit = Own<BanditConfig>(), Overwhelmed = Own<OverwhelmedConfig>(),
                Arena = Own<ArenaConfig>(), Hud = Own<HudConfig>(), Manor = Own<ManorConfig>(), Raid = Own<RaidConfig>(), Lockpick = Own<LockpickConfig>(),
                Roster = Own<ClassRoster>(), Loot = Own<LootConfig>(), Shop = Own<ShopConfig>(), FighterSkills = Own<FighterSkillsConfig>(), Perks = Own<PerkConfig>(),
            };
            _configs.Fighter.MaxHealth = 1000f;
            _configs.Bandit.DetectionRadius = 0.5f;
            (_configs.Raid.FindsShare, _configs.Raid.SupplyChance, _configs.Raid.SearchSeconds) = (Vector2.zero, 0f, 0.1f);
            _configs.Raid.Armour = Own<ArmourConfig>();
            _configs.Raid.Armour.ChestChance = 0f;
            _fighter = Own<ClassConfig>();
            (_fighter.Class, _fighter.Weapon, _fighter.WeaponItemId, _fighter.HeaviestArmour) = (PlayerClass.Fighter, _configs.Longsword, Sword, ArmourWeight.Mail);
            _rogue = Own<ClassConfig>();
            (_rogue.Class, _rogue.Weapon, _rogue.WeaponItemId, _rogue.HeaviestArmour) = (PlayerClass.Rogue, _configs.Longsword, Daggers, ArmourWeight.Leather);
            _configs.Roster.Classes = new[] { _fighter, _rogue };
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            foreach (GroundSack sack in Object.FindObjectsByType<GroundSack>(FindObjectsSortMode.None)) Object.Destroy(sack.gameObject);
            if (_manor?.Root != null) Object.Destroy(_manor.Root);
            foreach (Object o in _owned) Object.Destroy(o);
            _owned.Clear();
            if (_saved != null && File.Exists(_saved)) File.Delete(_saved);
            _saved = null;
        }

        private T Own<T>() where T : ScriptableObject
        {
            T made = ScriptableObject.CreateInstance<T>();
            _owned.Add(made);
            return made;
        }

        private RaidSession Raid => _manor.Raid;
        private FighterController Player => _manor.Player;
        private PackScreen Page => Raid.StashPage;

        private static StashModel Stash(params string[] items)
        {
            var stash = new StashModel();
            foreach (string id in items) stash.Items.Add(id, 1);
            return stash;
        }

        private void Build(StashModel stash)
        {
            _manor = ManorBuilder.Build(_configs, default);
            Player.SetInput(new ScriptedFighterInput());
            Raid.UseEphemeralStash(stash);
        }

        // On the stash page, as the fighter.
        private IEnumerator AtHome(params string[] items)
        {
            Build(Stash(items));
            yield return null;
            Raid.SelectClass(PlayerClass.Fighter);
            Raid.ShowTab(HubTab.Stash);
            yield return null;
        }

        // In the manor, in what is worn between raids, with nobody about.
        private IEnumerator InTheManor(params string[] items)
        {
            yield return AtHome(items);
            yield return Begin();
        }

        private IEnumerator Begin()
        {
            Assert.IsTrue(Raid.BeginRaid());
            foreach (BanditAI enemy in BanditAI.Living.ToArray()) enemy.gameObject.SetActive(false);
            yield return null;
        }

        private static string[] Names(ItemGrid grid) => Enumerable.Range(0, grid.Count).Select(i => grid.ItemAt(i).Name).ToArray();

        private static int IndexOf(ItemGrid grid, string name)
        {
            int at = System.Array.IndexOf(Names(grid), name);
            Assert.GreaterOrEqual(at, 0, $"{name} is shown among {string.Join(", ", Names(grid))}");
            return at;
        }

        private IEnumerator Click(ItemGrid grid, string name)
        {
            grid.Block(IndexOf(grid, name)).onClick.Invoke();
            yield return null;
        }

        private static Vector2 Middle(ItemGrid grid, int column, int row)
        {
            float cell = grid.Root.rect.width / grid.Columns;
            return RectTransformUtility.WorldToScreenPoint(null, grid.Root.TransformPoint(new Vector3((column + 0.5f) * cell, -(row + 0.5f) * cell, 0f)));
        }

        private static IEnumerator Drag(ItemGrid from, string name, ItemGrid onto, int column = 0, int row = 0)
        {
            int index = IndexOf(from, name);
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

        private GridStore.Block IntoTheBag(string itemId)
        {
            Assert.AreEqual(1, Raid.Bag.Take(itemId, 1), $"the {itemId} has room");
            return Raid.Bag.Store.Blocks.Last(b => b.Id == itemId);
        }

        // ---------- between raids ----------

        [UnityTest]
        public IEnumerator ANewStash_HasASetOfLeather_ThatIsWorn_AndGoesAlong()
        {
            Build(null);
            yield return null;
            string[] set = { Cap, Jerkin, Gloves, Boots };
            CollectionAssert.AreEqual(set, Enumerable.Range(0, Outfit.Places).Select(p => Raid.WornAt((ArmourPlace)p)));

            yield return Begin();

            CollectionAssert.AreEqual(set, Player.Outfit.Items);
            foreach (string id in set)
            {
                Assert.AreEqual(0, Raid.Stash.Items.Count(id), $"{id} has left the stash");
                Assert.AreEqual(1, Raid.Carry.Gear.Count(id), $"{id} is brought along");
                Assert.IsNull(Raid.Bag.Store.Find(id), $"{id} takes no room in the bag");
            }
        }

        [UnityTest]
        public IEnumerator OnTheStashPage_AClick_PutsAPieceOn_AndOneOnItsPlace_TakesItOff()
        {
            yield return AtHome(Sword, Cap, Coif);
            ItemGrid head = Page.Worn.Place(ArmourPlace.Head);
            Assert.AreEqual("Leather cap", head.ItemAt(0).Name);

            Assert.IsFalse(Raid.Wear(Hauberk), "the stash has none");
            yield return Click(Page.StashGrid, "Mail coif");
            Assert.AreEqual(Coif, Raid.WornAt(ArmourPlace.Head));
            Assert.AreEqual("Mail coif", head.ItemAt(0).Name);
            CollectionAssert.DoesNotContain(Names(Page.StashGrid), "Mail coif");
            CollectionAssert.Contains(Names(Page.StashGrid), "Leather cap");

            yield return Click(head, "Mail coif");
            Assert.IsNull(Raid.WornAt(ArmourPlace.Head));
            Assert.AreEqual(0, head.Count);
            CollectionAssert.IsSubsetOf(new[] { "Mail coif", "Leather cap" }, Names(Page.StashGrid));

            yield return Begin();
            Assert.IsNull(Player.Outfit.At(ArmourPlace.Head), "what was taken off stays at home");
            Assert.AreEqual(1, Raid.Stash.Items.Count(Coif));
        }

        [UnityTest]
        public IEnumerator APiece_IsDraggedOntoItsPlace_AndBackOntoACell_ButNotIntoTheBag()
        {
            yield return AtHome(Sword, Cap, Jerkin, Hauberk);
            ItemGrid body = Page.Worn.Place(ArmourPlace.Body), head = Page.Worn.Place(ArmourPlace.Head);

            yield return Drag(Page.StashGrid, "Mail hauberk", head);
            Assert.AreEqual(Jerkin, Raid.WornAt(ArmourPlace.Body), "it does not belong on the head");
            Assert.AreEqual(Cap, Raid.WornAt(ArmourPlace.Head));
            yield return Drag(Page.StashGrid, "Mail hauberk", body);
            Assert.AreEqual(Hauberk, Raid.WornAt(ArmourPlace.Body));

            yield return Drag(body, "Mail hauberk", Page.StashGrid, 7, 5);
            Assert.IsNull(Raid.WornAt(ArmourPlace.Body));
            Assert.IsTrue(Raid.ItemSpot(false, Hauberk, out int column, out int row));
            Assert.AreEqual((7, 5), (column, row));

            yield return Drag(Page.StashGrid, "Mail hauberk", Page.BagGrid, 2, 1);
            CollectionAssert.DoesNotContain(Names(Page.BagGrid), "Mail hauberk");
            StringAssert.Contains("worn, not packed", Raid.LastMessage);
        }

        [UnityTest]
        public IEnumerator WhatIsTooHeavyForAClass_StaysOff_AndItSaysWhy()
        {
            yield return AtHome(Sword, Jerkin, Cuirass);

            yield return Click(Page.StashGrid, "Steel cuirass");

            Assert.AreEqual(Jerkin, Raid.WornAt(ArmourPlace.Body));
            StringAssert.Contains("cannot wear plate", Raid.LastMessage);
            Assert.IsFalse(Raid.Wear(Cuirass));
            _fighter.HeaviestArmour = ArmourWeight.Plate;
            Assert.IsTrue(Raid.Wear(Cuirass));
        }

        [UnityTest]
        public IEnumerator WhatEachClassWears_IsItsOwn_AndIsSaved()
        {
            _configs.Raid.StashFileName = "gravelight-armour-test.json";
            _saved = StashStore.PathFor(_configs.Raid);
            StashStore.Save(Stash(Sword, Daggers, Cap, Coif, Boots), _configs.Raid);
            _manor = ManorBuilder.Build(_configs, default);
            yield return null;
            Raid.SelectClass(PlayerClass.Fighter);
            Assert.IsTrue(Raid.Wear(Coif));
            Assert.IsTrue(Raid.TakeOff(ArmourPlace.Feet));
            Raid.SelectClass(PlayerClass.Rogue);
            Assert.AreEqual((Cap, Boots), (Raid.WornAt(ArmourPlace.Head), Raid.WornAt(ArmourPlace.Feet)));
            Object.Destroy(_manor.Root);
            yield return null;

            _manor = ManorBuilder.Build(_configs, default);
            yield return null;

            Raid.SelectClass(PlayerClass.Fighter);
            Assert.AreEqual((Coif, (string)null), (Raid.WornAt(ArmourPlace.Head), Raid.WornAt(ArmourPlace.Feet)));
            Raid.SelectClass(PlayerClass.Rogue);
            Assert.AreEqual((Cap, Boots), (Raid.WornAt(ArmourPlace.Head), Raid.WornAt(ArmourPlace.Feet)));
        }

        [UnityTest]
        public IEnumerator AStashFromBeforeThereWasArmour_GetsASetOfIt_Once([Values(5, 6)] int version)
        {
            _configs.Raid.StashFileName = "gravelight-armour-test.json";
            _saved = StashStore.PathFor(_configs.Raid);
            StashStore.Save(Stash(Sword), _configs.Raid);
            File.WriteAllText(_saved, File.ReadAllText(_saved).Replace($"\"Version\": {StashStore.CurrentVersion}", $"\"Version\": {version}"));

            StashModel stash = StashStore.LoadOrCreate(_configs.Raid);

            foreach (string id in _configs.Raid.Armour.StarterSet) Assert.AreEqual(version < 6 ? 1 : 0, stash.Items.Count(id), id);
            yield break;
        }

        // ---------- the weapon beside it ----------

        // Until 2027-01-01 whoever owned just one of a weapon went with the class's own: the stash was asked for it after it had been given out.
        [UnityTest]
        public IEnumerator TheOnlyOneOfAWeapon_GoesAlong_AndIsInHand()
        {
            _fighter.Weapons = new[] { Weapon(Sword), Weapon(Mace) };
            yield return AtHome(Sword, Mace);
            Assert.IsTrue(Raid.SelectWeapon(Mace));

            yield return Begin();

            Assert.AreEqual(Mace, Raid.ChosenClass.WeaponItemId);
            Assert.AreEqual(Mace, Player.GetComponent<SkillCaster>().CurrentClass.WeaponItemId, "what is in hand");
            Assert.AreEqual((0, 1), (Raid.Carry.Gear.Count(Sword), Raid.Carry.Gear.Count(Mace)));
        }

        // Until 2027-01-01 a weapon of five cells did not show in its place, which is four wide.
        [UnityTest]
        public IEnumerator AWeaponLongerThanItsPlace_IsShownThere()
        {
            _configs.Raid.ItemSizes = _configs.Raid.ItemSizes.Where(s => s.ItemId != Sword).Append(new ItemSize { ItemId = Sword, Width = 5, Height = 1 }).ToArray();
            yield return AtHome(Sword);

            Assert.IsNotNull(Page.WeaponPlace.Block(0), "the sword is there");
            var block = (RectTransform)Page.WeaponPlace.Block(0).transform;
            Assert.LessOrEqual(block.rect.width, Page.WeaponPlace.Root.rect.width + 0.5f);
            Assert.Greater(block.rect.width, Page.WeaponPlace.Root.rect.width * 0.8f);
        }

        private WeaponConfig Weapon(string itemId)
        {
            WeaponConfig weapon = Own<WeaponConfig>();
            (weapon.ItemId, weapon.DisplayName, weapon.Melee) = (itemId, itemId, _configs.Longsword);
            return weapon;
        }

        // ---------- in a raid ----------

        [UnityTest]
        public IEnumerator APieceInTheBag_IsPutOn_AndWhatWasWornLiesInItsPlace()
        {
            yield return InTheManor(Sword, Cap);
            Assert.AreEqual(1, Raid.Bag.TakeTo(Coif, 1, 4, 2, false));

            Assert.IsTrue(Raid.PutOn(Raid.Bag.Store.Find(Coif)));

            Assert.AreEqual(Coif, Player.Outfit.At(ArmourPlace.Head));
            Assert.IsNull(Raid.Bag.Store.Find(Coif));
            GridStore.Block cap = Raid.Bag.Store.Find(Cap);
            Assert.AreEqual((4, 2), (cap.Column, cap.Row));
            Assert.AreEqual((1, 1), (Raid.Carry.Gear.Count(Cap), Raid.Carry.Gear.Count(Coif)), "both are still carried");
            Assert.IsFalse(Raid.PutOn(IntoTheBag(Coif)), "one like it is worn");
            StringAssert.Contains("wear one already", Raid.LastMessage);
            Assert.IsFalse(Raid.PutOn(IntoTheBag(Cuirass)), "plate is too heavy for this fighter");
            StringAssert.Contains("cannot wear plate", Raid.LastMessage);
        }

        [UnityTest]
        public IEnumerator APieceInAChest_IsPutOn_AndTheOldOneStaysThere()
        {
            yield return InTheManor(Sword, Cap);
            LockedChest chest = Raid.Chests.First(c => c != null && c.gameObject.activeInHierarchy);
            yield return Open(chest, Coif);

            Assert.IsTrue(Raid.PutOn(Raid.Box.Store.Find(Coif)));

            Assert.AreEqual(Coif, Player.Outfit.At(ArmourPlace.Head));
            Assert.IsNotNull(Raid.BoxOf(chest).Store.Find(Cap));
            Assert.IsNull(Raid.BoxOf(chest).Store.Find(Coif));
            Assert.AreEqual((0, 1), (Raid.Carry.Gear.Count(Cap), Raid.Carry.Gear.Count(Coif)));
        }

        [UnityTest]
        public IEnumerator TakingAPieceOff_NeedsRoomInTheBag()
        {
            yield return InTheManor(Sword, Jerkin);
            while (Raid.Bag.Take(Idol, 1) > 0) { }
            while (Raid.Bag.Take("bone_dice", 1) > 0) { }

            Assert.IsFalse(Raid.TakeOff(ArmourPlace.Body));
            Assert.AreEqual(Jerkin, Player.Outfit.At(ArmourPlace.Body));
            StringAssert.Contains("No room in your bag for the leather jerkin", Raid.LastMessage);

            GridStore.Block idol = Raid.Bag.Store.Find(Idol);
            Raid.Bag.PutOut(idol, 1);
            Assert.IsTrue(Raid.TakeOff(ArmourPlace.Body));
            Assert.IsNull(Player.Outfit.At(ArmourPlace.Body));
            Assert.IsNotNull(Raid.Bag.Store.Find(Jerkin));
            Assert.AreEqual(1, Raid.Carry.Gear.Count(Jerkin));
        }

        [UnityTest]
        public IEnumerator OnTheBagPage_WhatIsWorn_IsShown_AndAClickTakesItOff()
        {
            yield return InTheManor(Sword, Cap);
            var page = Raid.GetComponent<InventoryScreen>();
            page.Open();
            yield return null;
            ItemGrid head = page.Worn.Place(ArmourPlace.Head);
            Assert.AreEqual("Leather cap", head.ItemAt(0).Name);

            yield return Click(head, "Leather cap");
            Assert.IsNull(Player.Outfit.At(ArmourPlace.Head));
            yield return null;
            yield return Drag(page.BagGrid, "Leather cap", head);
            Assert.AreEqual(Cap, Player.Outfit.At(ArmourPlace.Head));
            Assert.IsNull(Raid.Bag.Store.Find(Cap));
        }

        [UnityTest]
        public IEnumerator HowMuchItStops_StandsOnDarkGround_WhereThereIsRoomForIt()
        {
            yield return AtHome(Sword, Cap, Coif);
            (Text number, Image ground) = Corner(Page.Worn.Place(ArmourPlace.Head), 0);
            Assert.AreEqual((true, "15%", true), (number.enabled, number.text, ground.enabled));
            Assert.Less(ground.transform.GetSiblingIndex(), number.transform.GetSiblingIndex(), "the ground lies under the number");
            RectTransform words = number.rectTransform, under = ground.rectTransform;
            Assert.LessOrEqual(under.offsetMin.x, words.offsetMin.x, "where the ground begins");
            Assert.GreaterOrEqual(under.offsetMax.x, words.offsetMin.x + number.preferredWidth, "where it ends");
            Assert.GreaterOrEqual(-under.offsetMin.y, -words.offsetMax.y + number.fontSize, "how far down it goes");
            (number, ground) = Corner(Page.StashGrid, IndexOf(Page.StashGrid, "Mail coif"));
            Assert.AreEqual((false, false), (number.enabled, ground.enabled), "in the stash there is no number, and no ground for one");

            yield return Begin();
            var page = Raid.GetComponent<InventoryScreen>();
            page.Open();
            yield return null;
            (number, ground) = Corner(page.Worn.Place(ArmourPlace.Head), 0);
            Assert.AreEqual((false, false), (number.enabled, ground.enabled), "a small place shows the piece alone");
        }

        private static (Text, Image) Corner(ItemGrid grid, int index)
        {
            Transform block = grid.Block(index).transform;
            return (block.Find("Corner").GetComponent<Text>(), block.Find("CornerGround").GetComponent<Image>());
        }

        [UnityTest]
        public IEnumerator ABlow_LosesAPart_WhereArmourIsWorn([Values(HitZone.Head, HitZone.Torso, HitZone.Arm, HitZone.Leg)] HitZone zone)
        {
            yield return InTheManor(Sword, Cap, Jerkin, Gloves, Boots);
            float Hurt(DamageKind kind)
            {
                float before = Player.Health.Current;
                Player.ReceiveHit(new Hit(40f, Player.transform.position + Player.transform.forward * 2f, null, kind, zone, null));
                return before - Player.Health.Current;
            }
            float inLeather = Hurt(DamageKind.Physical);
            Assert.AreEqual(ArmourWeight.Leather, Player.StruckArmour);
            float magic = Hurt(DamageKind.Fire);
            Assert.IsNull(Player.StruckArmour, "fire does not land on it");
            Player.Outfit.Clear();
            float bare = Hurt(DamageKind.Physical);
            Assert.IsNull(Player.StruckArmour);

            Assert.Greater(bare, 1f);
            Assert.AreEqual(bare * 0.85f, inLeather, 0.01f);
            Assert.AreEqual(bare, magic, 0.01f);
        }

        [UnityTest]
        public IEnumerator HeavyArmour_IsSlower()
        {
            yield return InTheManor(Sword);
            var input = new ScriptedFighterInput();
            Player.SetInput(input);
            float[] walked = new float[2];
            for (int i = 0; i < 2; i++)
            {
                if (i == 1) Player.Outfit.PutOn(new ArmourPiece("anvil", ArmourPlace.Body, ArmourWeight.Plate, 0f, 0.5f, 0f));
                yield return new WaitForSeconds(0.3f);
                Vector3 from = Player.transform.position;
                float began = Time.time;
                input.Move = new Vector2(0f, i == 0 ? 1f : -1f);       // there and back again, so that nothing is in the way
                while (Time.time - began < 0.5f) yield return null;
                input.Move = Vector2.zero;
                walked[i] = Vector3.Distance(from, Player.transform.position) / (Time.time - began);
            }
            Assert.Greater(walked[0], 1f, "metres a second");
            Assert.AreEqual(0.5f, walked[1] / walked[0], 0.12f, "of the speed without it");
        }

        [UnityTest]
        public IEnumerator HeavyArmour_IsHeardFromFarther()
        {
            yield return AtHome(Sword);
            Assert.IsTrue(Raid.BeginRaid());
            BanditAI[] about = BanditAI.Living.ToArray();
            BanditAI guard = about[0];
            foreach (BanditAI other in about.Skip(1)) other.gameObject.SetActive(false);
            _configs.Bandit.DetectionRadius = 4f;
            var body = Player.GetComponent<CharacterController>();
            body.enabled = false;
            Player.transform.position = guard.transform.position + guard.transform.forward * 5f;
            body.enabled = true;
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(guard.IsAware, "five metres are too far");

            Player.Outfit.PutOn(new ArmourPiece("bells", ArmourPlace.Body, ArmourWeight.Plate, 0f, 0f, 0.5f));
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(guard.IsAware, "it is heard half as far again");
        }

        [UnityTest]
        public IEnumerator GlovesAreSeen_OnThePlayersHands()
        {
            var leather = new GameObject("LeatherHands");
            var mail = new GameObject("MailHands");
            _owned.Add(leather);
            _owned.Add(mail);
            ArmourItem[] pieces = _configs.Raid.Armour.Pieces;
            pieces[System.Array.FindIndex(pieces, p => p.Piece.ItemId == Gloves)].Arms = leather;
            pieces[System.Array.FindIndex(pieces, p => p.Piece.ItemId == MailGloves)].Arms = mail;
            yield return InTheManor(Sword, Gloves);
            var caster = Player.GetComponent<SkillCaster>();

            Assert.AreSame(leather, caster.Arms);
            Assert.IsTrue(Raid.PutOn(IntoTheBag(MailGloves)));
            Assert.AreSame(mail, caster.Arms);
            Assert.IsTrue(Raid.TakeOff(ArmourPlace.Hands));
            Assert.IsNull(caster.Arms, "the class's own");
        }

        [UnityTest]
        public IEnumerator AChest_MayHoldAPieceOfIt([Values(0f, 1f)] float chance)
        {
            _configs.Raid.Armour.ChestChance = chance;
            yield return InTheManor(Sword);
            LockedChest chest = Raid.Chests.First(c => c != null && c.gameObject.activeInHierarchy);

            yield return Open(chest);

            Assert.AreEqual((int)chance, Raid.BoxOf(chest).Store.Blocks.Count(b => Raid.IsArmour(b.Id)));
        }

        // ---------- how it ends ----------

        [UnityTest]
        public IEnumerator WhoeverGetsOut_KeepsWhatTheyWear_AndGoesInItAgain()
        {
            _configs.Raid.StashFileName = "gravelight-armour-test.json";
            _saved = StashStore.PathFor(_configs.Raid);
            StashStore.Save(Stash(Sword, Cap, Boots), _configs.Raid);
            _manor = ManorBuilder.Build(_configs, default);
            yield return null;
            Raid.SelectClass(PlayerClass.Fighter);
            yield return Begin();
            Assert.IsTrue(Raid.PutOn(IntoTheBag(Coif)));

            Raid.Extract();

            EndView end = Raid.LastAccount;
            Assert.AreEqual("Leather boots", end.Worn.Places[(int)ArmourPlace.Feet].Name);
            Assert.IsTrue(string.IsNullOrEmpty(end.Worn.Places[(int)ArmourPlace.Head].Name), "what was found is not among what was brought");
            CollectionAssert.Contains(end.Found.Select(f => f.Name), "Mail coif");
            CollectionAssert.Contains(end.Bag.Select(f => f.Name), "Leather cap");
            Object.Destroy(_manor.Root);
            yield return null;
            _manor = ManorBuilder.Build(_configs, default);
            yield return null;
            Raid.SelectClass(PlayerClass.Fighter);
            Assert.AreEqual((Coif, Boots), (Raid.WornAt(ArmourPlace.Head), Raid.WornAt(ArmourPlace.Feet)));
            Assert.AreEqual(1, Raid.Stash.Items.Count(Cap));
        }

        [UnityTest]
        public IEnumerator ADeath_LosesWhatWasWorn_AndAnotherPieceTakesItsPlace()
        {
            _configs.Raid.StashFileName = "gravelight-armour-test.json";
            _saved = StashStore.PathFor(_configs.Raid);
            StashStore.Save(Stash(Sword, Sword, Cap, Coif, Hauberk), _configs.Raid);
            _manor = ManorBuilder.Build(_configs, default);
            yield return null;
            Raid.SelectClass(PlayerClass.Fighter);
            Assert.IsTrue(Raid.Wear(Coif));
            Assert.IsTrue(Raid.Wear(Hauberk));
            yield return Begin();

            Player.ReceiveHit(new Hit(100000f, Player.transform.position + Vector3.forward, null));
            for (float t = 0f; !Raid.End.IsShown && t < 8f; t += Time.unscaledDeltaTime) yield return null;

            Assert.AreEqual((1, 0, 0), (Raid.Stash.Items.Count(Cap), Raid.Stash.Items.Count(Coif), Raid.Stash.Items.Count(Hauberk)));
            CollectionAssert.AreEquivalent(new[] { "Mail coif", "Mail hauberk" }, Raid.LastAccount.Worn.Places.Where(p => !string.IsNullOrEmpty(p.Name)).Select(p => p.Name));
            Object.Destroy(_manor.Root);
            yield return null;
            _manor = ManorBuilder.Build(_configs, default);
            yield return null;
            Raid.SelectClass(PlayerClass.Fighter);
            Assert.AreEqual((Cap, (string)null), (Raid.WornAt(ArmourPlace.Head), Raid.WornAt(ArmourPlace.Body)), "the cap is still there, a second shirt is not");
        }

        // ---------- bought and sold ----------

        [UnityTest]
        public IEnumerator TheFence_BuysArmour_ButNotWhatIsWorn()
        {
            StashModel stash = Stash(Sword, Cap, Coif);
            stash.Items.Add(Coif, 1);
            Build(stash);
            yield return null;
            Raid.SelectClass(PlayerClass.Fighter);
            Assert.IsTrue(Raid.Wear(Coif));
            int pays = _configs.Shop.SecondHand(Coif), before = stash.Gold;
            Assert.Greater(pays, 0);

            Assert.AreEqual(pays, Raid.SellTreasure(Coif, int.MaxValue), "one of the two is worn");
            Assert.AreEqual(1, stash.Items.Count(Coif));
            Assert.AreEqual(0, Raid.SellTreasure(Coif, 1));
            Assert.AreEqual(before + pays, stash.Gold);
            Assert.AreEqual(Coif, Raid.WornAt(ArmourPlace.Head));
        }

        [UnityTest]
        public IEnumerator TheArmourer_SellsEveryPiece()
        {
            StashModel stash = Stash(Sword);
            stash.AddGold(5000);
            Build(stash);
            yield return null;
            foreach (ArmourItem piece in _configs.Raid.Armour.Pieces)
            {
                Assert.AreEqual(Shop.Result.Ok, Raid.BuyItem(piece.Piece.ItemId), piece.DisplayName);
                Assert.AreEqual(1, stash.Items.Count(piece.Piece.ItemId));
            }
            Assert.AreEqual(5000 - 830, stash.Gold, "three whole sets");
        }

        // Picks the lock of a chest and looks into it, with these in it beside what there was.
        private IEnumerator Open(LockedChest chest, params string[] more)
        {
            chest.SetContents(20, "silver_goblet", LockTier.Novice);
            Raid.Carry.Gear.Add("lockpick", 3);
            var body = Player.GetComponent<CharacterController>();
            body.enabled = false;
            Player.transform.position = chest.transform.position + chest.transform.forward * 1.5f;
            body.enabled = true;
            Vector3 to = chest.InteractPoint - Player.Eyes.position;
            Player.SetViewAngles(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
            var picks = new ScriptedLockpickInput { Speed = 3000f };
            Raid.Minigame.SetInput(picks);
            Assert.IsTrue(Raid.TryStartLockpicking(chest));
            picks.TargetAngle = Raid.Minigame.Model.SweetSpotAngle;
            for (float t = 0f; Mathf.Abs(Raid.Minigame.Model.PickAngle - Raid.Minigame.Model.SweetSpotAngle) > 1f && t < 3f; t += Time.unscaledDeltaTime) yield return null;
            picks.TensionHeld = true;
            for (float t = 0f; !chest.IsOpen && t < 6f; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(chest.IsOpen, "the lock gives");
            foreach (string id in more)
            {
                _configs.Raid.SizeOf(id, out int wide, out int high);
                Assert.IsNotNull(Raid.BoxOf(chest).Store.Add(id, 1, wide, high));
            }
            Assert.IsTrue(Raid.LookInto(chest));
            while (Raid.UncoverNext()) { }
            yield return null;
        }
    }
}
