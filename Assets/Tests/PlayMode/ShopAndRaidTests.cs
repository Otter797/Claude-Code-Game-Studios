using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Image = UnityEngine.UI.Image;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>Build step 7 in the greybox manor: the shop and unlocks, randomized raids, and the bells.</summary>
    public class ShopAndRaidTests
    {
        private ArenaRefs _manor;
        private ArenaConfigs _configs;
        private ClassConfig _fighter;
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
                Shop = ScriptableObject.CreateInstance<ShopConfig>(),
                FighterSkills = ScriptableObject.CreateInstance<FighterSkillsConfig>(),
                Perks = ScriptableObject.CreateInstance<PerkConfig>(),
            };
            _configs.Fighter.MaxHealth = 100000f;
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);
            _configs.Bandit.DetectionRadius = 0.5f;
            _fighter = ScriptableObject.CreateInstance<ClassConfig>();
            _fighter.Class = PlayerClass.Fighter;
            _fighter.Weapon = _configs.Longsword;
            _fighter.WeaponItemId = "longsword";
            _fighter.StarterWeapons = 3;
            _fighter.DefaultSkills = new[] { SkillId.ShieldBash, SkillId.IronStance };
            _fighter.DefaultPerks = new[] { PerkId.ThickHide, PerkId.Relentless };
            _configs.Roster.Classes = new[] { _fighter };
            _owned = new Object[]
            {
                _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena, _configs.Hud,
                _configs.Manor, _configs.Raid, _configs.Lockpick, _configs.Roster, _configs.Loot, _configs.Shop, _configs.FighterSkills, _configs.Perks, _fighter,
            };
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (_manor?.Root != null) Object.Destroy(_manor.Root);
            foreach (Object o in _owned) Object.Destroy(o);
        }

        private RaidSession Build(StashModel stash = null)
        {
            _manor = ManorBuilder.Build(_configs, default);
            _manor.Player.SetInput(new ScriptedFighterInput());
            _manor.Raid.UseEphemeralStash(stash);
            return _manor.Raid;
        }

        private static StashModel Stash(int gold, params (string id, int count)[] items)
        {
            var s = new StashModel();
            s.AddGold(gold);
            foreach ((string id, int count) in items) s.Items.Add(id, count);
            return s;
        }

        [UnityTest]
        public IEnumerator LockedSkill_CannotBeSlotted_UntilBought()
        {
            RaidSession raid = Build(Stash(500, ("longsword", 1), ("lockpick", 6)));
            yield return null;
            Assert.IsTrue(raid.SelectClass(PlayerClass.Fighter));
            Assert.IsFalse(raid.IsUnlocked(_fighter, SkillId.Charge));
            Assert.IsFalse(raid.ToggleSkill(SkillId.Charge), "locked");
            CollectionAssert.DoesNotContain(raid.ChosenSkills.ToList(), SkillId.Charge);

            Assert.AreEqual(Shop.Result.Ok, raid.BuyUnlock(SkillId.Charge));
            Assert.AreEqual(500 - _configs.Shop.PriceOf(SkillId.Charge), raid.Stash.Gold);
            Assert.IsTrue(raid.ToggleSkill(SkillId.Charge), "unlocked now");
            CollectionAssert.Contains(raid.ChosenSkills.ToList(), SkillId.Charge);
            Assert.IsTrue(raid.IsUnlocked(_fighter, SkillId.ShieldBash), "starting picks are always open");
        }

        [UnityTest]
        public IEnumerator StrongerSkills_CostMore_AndEachUnlockChargesItsOwnPrice()
        {
            ShopConfig shop = _configs.Shop;
            Assert.Greater(shop.PriceOf(SkillId.WolfCompanion), shop.PriceOf(SkillId.SnareTrap));
            Assert.Greater(shop.PriceOf(SkillId.ChainLightning), shop.PriceOf(SkillId.FrostNova));
            Assert.Greater(shop.PriceOf(PerkId.SpellEcho), shop.PriceOf(PerkId.ArcaneSight));
            Assert.AreEqual(shop.SkillUnlockPrice, shop.PriceOf(SkillId.Vanish), "an unlisted skill uses the default price");

            RaidSession raid = Build(Stash(1000, ("longsword", 1)));
            yield return null;
            raid.SelectClass(PlayerClass.Fighter);
            Assert.AreEqual(Shop.Result.Ok, raid.BuyUnlock(SkillId.WhirlwindCleave));
            Assert.AreEqual(1000 - shop.PriceOf(SkillId.WhirlwindCleave), raid.Stash.Gold);
            Assert.AreEqual(Shop.Result.Ok, raid.BuyUnlock(PerkId.Bulwark));
            Assert.AreEqual(1000 - shop.PriceOf(SkillId.WhirlwindCleave) - shop.PriceOf(PerkId.Bulwark), raid.Stash.Gold);
        }

        [UnityTest]
        public IEnumerator HubMusic_PlaysOnTheHubScreens_AndFadesOutInARaid()
        {
            AudioConfig audio = ScriptableObject.CreateInstance<AudioConfig>();
            audio.HubMusic = AudioClip.Create("tavern", 44100, 1, 44100, false);
            audio.MusicVolume = 0.4f;
            audio.MusicFadeSeconds = 0.2f;
            audio.DripInterval = new Vector2(1000f, 1000f);
            _configs.Audio = audio;
            _owned = _owned.Append(audio).Append(audio.HubMusic).ToArray();

            RaidSession raid = Build(Stash(0, ("longsword", 1)));
            GameAudio sound = _manor.Root.GetComponentInChildren<GameAudio>();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsNotNull(sound.Music, "the hub music has a looping source");
            Assert.IsTrue(sound.Music.isPlaying && sound.Music.loop);
            Assert.AreEqual(0f, sound.Music.spatialBlend, "it plays everywhere, not from a spot");
            Assert.AreEqual(0.4f, sound.Music.volume, 0.001f, "faded up on the hub screens");
            Assert.IsNull(sound.transform.Find("Wind"), "no wind (static) loop any more");

            Assert.IsTrue(raid.BeginRaid());
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(0f, sound.Music.volume, 0.001f, "faded out in the raid");
        }

        [UnityTest]
        public IEnumerator NewStash_StartsWithTheStarterGold()
        {
            _configs.Raid.StarterGold = 150;
            RaidSession raid = Build();
            yield return null;
            Assert.AreEqual(150, raid.Stash.Gold);
        }

        [UnityTest]
        public IEnumerator BuyItem_AndSellTreasure_MoveGold()
        {
            RaidSession raid = Build(Stash(100, ("longsword", 1), ("jeweled_ring", 2)));
            yield return null;
            Assert.AreEqual(Shop.Result.Ok, raid.BuyItem("lockpick"));
            Assert.AreEqual(70, raid.Stash.Gold);
            Assert.AreEqual(3, raid.Stash.Items.Count("lockpick"));
            Assert.AreEqual(180, raid.SellAllTreasure());
            Assert.AreEqual(250, raid.Stash.Gold);
            Assert.IsTrue(_configs.Shop.TryGetItem("longbow", out ItemOffer bow));
            while (raid.Stash.Gold >= bow.Price) Assert.AreEqual(Shop.Result.Ok, raid.BuyItem("longbow"));
            Assert.AreEqual(Shop.Result.NotEnoughGold, raid.BuyItem("longbow"), "gold below the price");
        }

        [UnityTest]
        public IEnumerator ShopScreen_OpensAndCloses()
        {
            RaidSession raid = Build(Stash(100, ("longsword", 1)));
            yield return null;
            raid.OpenShop();
            Assert.IsTrue(raid.IsShopOpen);
            raid.CloseShop();
            Assert.IsFalse(raid.IsShopOpen);
        }

        [UnityTest]
        public IEnumerator BrokeAndUnarmed_GetsALoanerWeapon()
        {
            RaidSession raid = Build(Stash(0, ("lockpick", 3)));
            yield return null;   // Start refreshes the stash screen, which checks for a weapon
            Assert.AreEqual(1, raid.Stash.Items.Count("longsword"));
            Assert.IsTrue(raid.BeginRaid(), "the loaner is enough to raid");
        }

        [UnityTest]
        public IEnumerator Raid_RollsChestsAndKeepsEveryRoomOccupied()
        {
            RaidSession raid = Build();
            yield return null;
            var before = BanditAI.Living.ToList();
            var rooms = new HashSet<string>(before.Select(b => _manor.Navigator.RoomName(b.transform.position)));
            raid.SetSeed(42);
            Assert.IsTrue(raid.BeginRaid());
            yield return null;

            int chests = Object.FindObjectsByType<LockedChest>(FindObjectsSortMode.None).Length;
            Assert.AreEqual(Mathf.Min(_configs.Raid.ActiveChests, _configs.Manor.Chests.Length), chests);
            var after = BanditAI.Living.Where(b => raid.Hunters.All(h => h != b)).ToList();
            Assert.Less(after.Count, before.Count + 1);
            foreach (string room in rooms)
                Assert.IsTrue(after.Any(b => _manor.Navigator.RoomName(b.transform.position) == room), $"{room} keeps an enemy");
        }

        [UnityTest]
        public IEnumerator HiddenChest_CannotBeTargetedOrPicked()
        {
            RaidSession raid = Build();
            yield return null;
            var all = Object.FindObjectsByType<LockedChest>(FindObjectsSortMode.None).ToList();
            raid.SetSeed(42);
            Assert.IsTrue(raid.BeginRaid());
            yield return null;
            LockedChest hidden = all.FirstOrDefault(c => !c.gameObject.activeInHierarchy);
            Assert.IsNotNull(hidden, "the raid hid some chest spots");

            // Stand right in front of the hidden chest, looking at it.
            Vector3 front = hidden.transform.position + hidden.transform.forward * 1.4f;
            var cc = _manor.Player.GetComponent<CharacterController>();
            cc.enabled = false;
            _manor.Player.transform.position = new Vector3(front.x, 0f, front.z);
            cc.enabled = true;
            Vector3 look = hidden.InteractPoint - _manor.Player.Eyes.position;
            _manor.Player.SetViewAngles(Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg,
                -Mathf.Atan2(look.y, new Vector2(look.x, look.z).magnitude) * Mathf.Rad2Deg);
            yield return null;
            yield return null;
            Assert.AreNotSame(hidden, raid.Target, "an invisible chest is not offered");
            Assert.IsFalse(raid.TryStartLockpicking(hidden), "and cannot be picked");
        }

        [UnityTest]
        public IEnumerator PauseMenu_StopsTheRaid_AndResumes()
        {
            RaidSession raid = Build();
            yield return null;
            Assert.IsTrue(raid.BeginRaid());
            yield return null;
            var pause = raid.GetComponent<UI.PauseMenu>();
            Assert.IsNotNull(pause, "the raid has a pause menu");
            Assert.IsTrue(raid.CanPause);
            pause.Open();
            Assert.IsTrue(pause.IsOpen);
            Assert.AreEqual(0f, Time.timeScale, "the world stops");
            pause.Close();
            Assert.IsFalse(pause.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator PauseMenu_CannotOpenOverTheLockScreen()
        {
            RaidSession raid = Build();
            yield return null;
            Assert.IsTrue(raid.BeginRaid());
            yield return null;
            LockedChest chest = Object.FindObjectsByType<LockedChest>(FindObjectsSortMode.None).First();
            Assert.IsTrue(raid.TryStartLockpicking(chest));
            Assert.IsFalse(raid.CanPause, "Esc belongs to the lock screen");
        }

        [UnityTest]
        public IEnumerator AbandonRaid_CountsAsADeath()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("lockpick", 3)));
            yield return null;
            Assert.IsTrue(raid.BeginRaid());
            yield return null;
            raid.AbandonRaid();
            Assert.AreEqual(RaidSession.Phase.Summary, raid.CurrentPhase);
            Assert.IsFalse(raid.LastSummary.Extracted);
            Assert.AreEqual(0, raid.Stash.Items.Count("longsword"), "the carried sword is lost");
        }

        [UnityTest]
        public IEnumerator Settings_ApplyFieldOfViewAndLookSpeed()
        {
            RaidSession raid = Build();
            yield return null;
            var settings = new GameSettings { FieldOfView = 90f, Sensitivity = 1.5f };
            SettingsStore.Apply(settings, _manor.Player);
            Camera cam = _manor.Player.GetComponentInChildren<Camera>();
            Assert.AreEqual(ViewAngle.Vertical(90f, cam.aspect), cam.fieldOfView, 0.01f);
            Assert.AreEqual(1.5f, _manor.Player.LookSensitivityScale, 0.0001f);
        }

        [UnityTest]
        public IEnumerator SameSeed_SameRaid()
        {
            string first = null;
            for (int run = 0; run < 2; run++)
            {
                RaidSession raid = Build();
                yield return null;
                raid.SetSeed(7);
                Assert.IsTrue(raid.BeginRaid());
                yield return null;
                string layout = Layout();
                if (first == null) first = layout;
                else Assert.AreEqual(first, layout);
                Object.Destroy(_manor.Root);
                _manor = null;
                yield return null;
            }
        }

        private static string Layout()
        {
            var chests = Object.FindObjectsByType<LockedChest>(FindObjectsSortMode.None).Select(c => c.name).OrderBy(n => n);
            var enemies = BanditAI.Living.Select(b => b.Home.ToString("F1")).OrderBy(p => p);
            return string.Join(",", chests) + "|" + string.Join(";", enemies);
        }

        [UnityTest]
        public IEnumerator Bells_ReleaseTheHunters()
        {
            _configs.Raid.BellTime = 1f;
            RaidSession raid = Build();
            yield return null;
            Assert.IsTrue(raid.Hunters.Count > 0);
            Assert.IsTrue(raid.Hunters.All(h => !h.gameObject.activeSelf), "hidden before the bells");
            bool tolled = false;
            raid.BellsTolled += () => tolled = true;
            Assert.IsTrue(raid.BeginRaid());
            yield return new WaitForSeconds(1.3f);
            Assert.IsTrue(tolled);
            Assert.IsTrue(raid.Clock.BellsTolled);
            Assert.IsTrue(raid.Hunters.All(h => h.gameObject.activeSelf && h.IsAware), "loose and hunting");
        }

        [UnityTest]
        public IEnumerator Barrels_AreSearchedOnceForAFewCoins_WithNoLockpicks()
        {
            // Arrange
            RaidSession raid = Build(Stash(0, ("longsword", 1)));
            yield return null;
            raid.SetSeed(7);
            Assert.IsTrue(raid.BeginEphemeralRaid(PlayerClass.Fighter));
            yield return null;
            Assert.Greater(raid.Barrels.Count, 0, "the manor has barrels");
            int expected = raid.Barrels.Sum(b => b.Gold);
            Assert.Greater(expected, 0, "some barrel holds coins");
            Assert.IsTrue(raid.Barrels.All(b => b.Gold <= _configs.Raid.BarrelGold.y), "never more than the cap");

            // Act
            foreach (LootBarrel barrel in raid.Barrels) Assert.IsTrue(raid.TrySearchBarrel(barrel));

            // Assert
            Assert.AreEqual(expected, raid.Carry.LootGold);
            Assert.IsFalse(raid.TrySearchBarrel(raid.Barrels[0]), "a barrel is searched only once");
            Assert.AreEqual(expected, raid.Carry.LootGold);
            Assert.Less(expected, _configs.Raid.ChestGold.y, "every barrel together is worth less than one good chest");
        }

        [UnityTest]
        public IEnumerator LooseTreasure_IsTakenIntoTheCarry_AndOnlySomeSpotsAreFilledEachRaid()
        {
            // Arrange
            RaidSession raid = Build(Stash(0, ("longsword", 1)));
            yield return null;
            raid.SetSeed(11);
            Assert.IsTrue(raid.BeginEphemeralRaid(PlayerClass.Fighter));
            yield return null;
            TreasurePickup[] present = raid.Pickups.Where(p => p.gameObject.activeInHierarchy).ToArray();
            Assert.AreEqual(_configs.Raid.ActiveLooseTreasures, present.Length);
            Assert.Less(present.Length, raid.Pickups.Count, "some spots are bare");
            var prices = _configs.Shop.TreasurePrices();
            foreach (TreasurePickup p in raid.Pickups) Assert.IsTrue(prices.ContainsKey(p.ItemId), $"the shop buys {p.ItemId}");

            // Act
            TreasurePickup first = present[0];
            bool took = raid.TryTakeTreasure(first);
            bool again = raid.TryTakeTreasure(first);
            TreasurePickup bare = raid.Pickups.First(p => !present.Contains(p));

            // Assert
            Assert.IsTrue(took);
            Assert.IsFalse(again, "an item is taken once");
            Assert.AreEqual(1, raid.Carry.LootItems.Count(first.ItemId));
            Assert.IsFalse(first.gameObject.activeInHierarchy, "it is gone from the room");
            Assert.IsFalse(raid.TryTakeTreasure(bare), "a bare spot gives nothing");
        }

        [UnityTest]
        public IEnumerator LookingAtABarrel_OffersTheSearch_AndInteractTakesTheCoins()
        {
            // Arrange
            RaidSession raid = Build(Stash(0, ("longsword", 1)));
            yield return null;
            var input = new ScriptedFighterInput();
            _manor.Player.SetInput(input);
            raid.SetSeed(7);
            Assert.IsTrue(raid.BeginEphemeralRaid(PlayerClass.Fighter));
            _manor.Player.SetInput(input);
            foreach (BanditAI b in _manor.Bandits) if (b != null) b.gameObject.SetActive(false);
            LootBarrel barrel = raid.Barrels.First(b => b.Gold > 0);
            var cc = _manor.Player.GetComponent<CharacterController>();
            cc.enabled = false;
            string roomName = _manor.Navigator.RoomName(barrel.transform.position);
            ManorRoom room = _configs.Manor.Rooms.First(r => r.Name == roomName);
            Vector3 stand = Vector3.MoveTowards(barrel.transform.position, new Vector3(room.Center.x, 0f, room.Center.y), 1.4f);
            _manor.Player.transform.position = new Vector3(stand.x, 0f, stand.z);
            cc.enabled = true;
            Vector3 d = barrel.InteractPoint - (_manor.Player.transform.position + Vector3.up * 1.6f);
            _manor.Player.SetViewAngles(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
            yield return new WaitForSeconds(0.3f);
            Assert.AreSame(barrel, raid.Target, "the barrel is what the player is offered");

            // Act
            input.PressInteract();
            yield return null;
            yield return null;

            // Assert
            Assert.IsTrue(barrel.IsSearched);
            Assert.AreEqual(barrel.Gold, raid.Carry.LootGold);
        }
        [UnityTest]
        public IEnumerator Inventory_ShowsGearAndLoot_AndWhatTheHaulIsWorth()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("lockpick", 3)));
            yield return null;
            raid.SelectClass(PlayerClass.Fighter);
            Assert.IsTrue(raid.BeginRaid());
            yield return null;
            var inventory = raid.GetComponent<UI.InventoryScreen>();
            const int goldFound = 25;
            raid.Carry.AddLootGold(goldFound);
            raid.Carry.LootItems.Add("bone_dice", 2);
            raid.Carry.LootItems.Add("golden_idol");
            Dictionary<string, int> prices = _configs.Shop.TreasurePrices();

            Assert.IsTrue(inventory.Open());

            CollectionAssert.AreEqual(new[] { "Lockpick", "Longsword" }, inventory.GearShown.ToList());
            CollectionAssert.AreEqual(new[] { "Golden idol", "Bone dice" }, inventory.LootShown.ToList(), "the most valuable first");
            Assert.AreEqual(goldFound + 2 * prices["bone_dice"] + prices["golden_idol"], inventory.WorthShown);
            Assert.AreEqual(1f, Time.timeScale, "the world does not stop");
        }

        [UnityTest]
        public IEnumerator Inventory_HoldsThePlayerStill_BlocksThePauseMenu_AndClosesOnABlow()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1)));
            yield return null;
            raid.SelectClass(PlayerClass.Fighter);
            Assert.IsTrue(raid.BeginRaid());
            yield return null;
            var inventory = raid.GetComponent<UI.InventoryScreen>();
            IFighterInput mine = _manor.Player.CurrentInput;

            Assert.IsTrue(inventory.Open());
            Assert.AreNotSame(mine, _manor.Player.CurrentInput, "the player's controls are set aside");
            Assert.IsFalse(raid.CanPause, "nothing else opens over it");

            _manor.Player.ReceiveHit(new Gravelight.Combat.Hit(5f, _manor.Player.transform.position + Vector3.forward, null));
            yield return null;

            Assert.IsFalse(inventory.IsOpen, "a blow closes it");
            Assert.AreSame(mine, _manor.Player.CurrentInput);
            Assert.IsTrue(raid.CanPause);
        }

        [UnityTest]
        public IEnumerator Inventory_DoesNotOpen_OutsideARaid()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1)));
            yield return null;

            Assert.IsFalse(raid.GetComponent<UI.InventoryScreen>().Open());
        }
        [UnityTest]
        public IEnumerator MainMenu_HasFourScreens_AndTheTraderIsTheShop()
        {
            RaidSession raid = Build(Stash(100, ("longsword", 1)));
            yield return null;

            Assert.AreEqual(HubTab.Home, raid.CurrentTab, "the game opens on the main menu");
            foreach (HubTab tab in new[] { HubTab.Stash, HubTab.Character, HubTab.Trader, HubTab.Lobby, HubTab.Home })
            {
                raid.ShowTab(tab);
                Assert.AreEqual(tab, raid.CurrentTab);
                Assert.AreEqual(tab == HubTab.Trader, raid.IsShopOpen);
            }
        }

        [UnityTest]
        public IEnumerator Merchants_ShowWaresAndTreasureAsBlocks_WithTheirPictures()
        {
            // A photo for the quartermaster's first ware and for the bone dice, as the real configs carry.
            var tex = new Texture2D(4, 4);
            Sprite warePhoto = Sprite.Create(tex, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            Sprite dicePhoto = Sprite.Create(tex, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            string firstWare = _configs.Shop.WaresOf(0)[0].ItemId;
            _configs.Raid.ItemIcons = new[] { new ItemIcon { ItemId = firstWare, Icon = warePhoto } };
            for (int i = 0; i < _configs.Raid.LooseTreasures.Length; i++)
                if (_configs.Raid.LooseTreasures[i].ItemId == "bone_dice") _configs.Raid.LooseTreasures[i].Icon = dicePhoto;
            RaidSession raid = Build(Stash(100, ("longsword", 1), ("bone_dice", 3)));
            yield return null;

            raid.ShowTab(HubTab.Trader);
            yield return null;
            Image ware = Square("WareSlot0");
            Assert.IsTrue(ware.enabled, "the first ware shows a picture");
            Assert.AreSame(warePhoto, ware.sprite);

            int fence = System.Array.FindIndex(_configs.Shop.Merchants, m => m.Kind == MerchantKind.Fence);
            raid.SelectMerchant(fence);
            yield return null;
            Image dice = Square("ShopStashSlot0");      // the stash is in name order: Bone dice first
            Assert.IsTrue(dice.enabled, "the bone dice show a picture");
            Assert.AreSame(dicePhoto, dice.sprite);
            StringAssert.Contains("g", GameObject.Find("ShopStashSlot0").transform.Find("Corner").GetComponent<UnityEngine.UI.Text>().text,
                "the fence shows what the dice fetch");
        }

        [UnityTest]
        public IEnumerator Fence_DraggedStack_SellsThemAll_ClickSellsOne()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("bone_dice", 3)));
            yield return null;
            raid.ShowTab(HubTab.Trader);
            raid.SelectMerchant(System.Array.FindIndex(_configs.Shop.Merchants, m => m.Kind == MerchantKind.Fence));
            int each = _configs.Shop.TreasurePrices()["bone_dice"];

            Assert.AreEqual(each, raid.SellTreasure("bone_dice", 1));
            Assert.AreEqual(2 * each, raid.SellTreasure("bone_dice", int.MaxValue));
            Assert.AreEqual(0, raid.Stash.Items.Count("bone_dice"));
            Assert.AreEqual(3 * each, raid.Stash.Gold);
        }

        [UnityTest]
        public IEnumerator ASoldTreasure_IsCalledByItsName_NotByItsId()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("ruby_brooch", 3)));
            yield return null;
            raid.SellTreasure("ruby_brooch", 1);
            StringAssert.Contains("Sapphire brooch sold for ", raid.LastMessage);
            raid.SellTreasure("ruby_brooch", int.MaxValue);
            StringAssert.Contains("Sapphire brooch ×2 sold for ", raid.LastMessage);
        }

        [UnityTest]
        public IEnumerator Bag_EquippedWeapon_TakesNoRoom()
        {
            // A bag one row of four: the 4 x 1 longsword would fill it, but it is in the hand, not the bag.
            _configs.Raid.BagColumns = 4;
            _configs.Raid.BagRows = 1;
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("test_trinket", 2)));
            yield return null;
            raid.ShowTab(HubTab.Stash);

            Assert.IsTrue(raid.BagHasRoomFor("test_trinket"));
            Assert.IsTrue(raid.PackAdd("test_trinket"));
            Assert.AreEqual(1, raid.CurrentLoadout()["longsword"], "the weapon still comes on the raid");
            Assert.IsFalse(raid.ItemSpot(true, "longsword", out _, out _), "the weapon has no spot in the bag");
        }

        [UnityTest]
        public IEnumerator Bag_WhenANewItemsBlockDoesNotFit_RefusesIt()
        {
            // A bag one row of three: the 3 x 1 pry bar fills it.
            _configs.Raid.BagColumns = 3;
            _configs.Raid.BagRows = 1;
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("pry_bar", 1), ("test_trinket", 2)));
            yield return null;
            raid.ShowTab(HubTab.Stash);
            Assert.IsTrue(raid.PackAdd("pry_bar"));

            Assert.IsFalse(raid.BagHasRoomFor("test_trinket"));
            Assert.IsFalse(raid.PackAdd("test_trinket"));
            Assert.IsFalse(raid.CurrentLoadout().ContainsKey("test_trinket"));
        }

        [UnityTest]
        public IEnumerator Bag_WithRoom_TakesAWholeStackAtOnce()
        {
            _configs.Raid.BagColumns = 5;
            _configs.Raid.BagRows = 1;
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("test_trinket", 2)));
            yield return null;
            raid.ShowTab(HubTab.Stash);

            Assert.AreEqual(2, raid.PackAdd("test_trinket", int.MaxValue));
            Assert.AreEqual(2, raid.CurrentLoadout()["test_trinket"]);
            Assert.AreEqual(2, raid.PackRemove("test_trinket", int.MaxValue));
            Assert.IsFalse(raid.CurrentLoadout().ContainsKey("test_trinket"));
        }

        [UnityTest]
        public IEnumerator StashScreen_PryBarBlock_TakesThreeCellsAcross()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("pry_bar", 1)));
            yield return null;
            raid.ShowTab(HubTab.Stash);
            Assert.IsTrue(raid.PackAdd("pry_bar"));
            yield return null;

            var block = (RectTransform)GameObject.Find("PackSlot0").transform;   // the bag: the weapon is in hand, not here
            Assert.AreEqual(3f * PackScreen.Cell - 4f, block.sizeDelta.x, 0.01f);
            Assert.AreEqual(PackScreen.Cell - 4f, block.sizeDelta.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator Bag_MovedItem_StaysWhereItWasPut()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("test_trinket", 2)));
            yield return null;
            raid.ShowTab(HubTab.Stash);
            Assert.IsTrue(raid.PackAdd("test_trinket"));

            Assert.IsTrue(raid.MoveInBag("test_trinket", 8, 4), "the bottom-right cell is free");
            raid.ShowTab(HubTab.Lobby);
            raid.ShowTab(HubTab.Stash);
            yield return null;

            Assert.IsTrue(raid.ItemSpot(true, "test_trinket", out int c, out int r));
            Assert.AreEqual(new Vector2Int(8, 4), new Vector2Int(c, r));
            var block = (RectTransform)GameObject.Find("PackSlot0").transform;   // the trinket: the weapon is in hand
            Assert.AreEqual(8f * PackScreen.Cell + 2f, block.anchoredPosition.x, 0.01f, "the block is drawn on its cell");
            Assert.AreEqual(-4f * PackScreen.Cell - 2f, block.anchoredPosition.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator Bag_MoveOntoAnotherItem_IsRefused()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("test_trinket", 2), ("pry_bar", 1)));
            yield return null;
            raid.ShowTab(HubTab.Stash);
            raid.PackAdd("pry_bar");
            raid.PackAdd("test_trinket");
            Assert.IsTrue(raid.ItemSpot(true, "pry_bar", out int sc, out int sr));

            Assert.IsFalse(raid.MoveInBag("test_trinket", sc + 1, sr), "the pry bar is there");
            Assert.IsTrue(raid.ItemSpot(true, "test_trinket", out int c, out int r));
            Assert.AreNotEqual(new Vector2Int(sc + 1, sr), new Vector2Int(c, r));
        }

        [UnityTest]
        public IEnumerator DragIntoBag_LandsOnTheCellDroppedOn_OrIsRefusedWhenTaken()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("test_trinket", 2), ("pry_bar", 1)));
            yield return null;
            raid.ShowTab(HubTab.Stash);
            Assert.IsTrue(raid.PackAdd("pry_bar"));
            Assert.IsTrue(raid.ItemSpot(true, "pry_bar", out int sc, out int sr));

            Assert.AreEqual(0, raid.PackAddAt("test_trinket", sc, sr), "dropped on the pry bar");
            Assert.IsFalse(raid.CurrentLoadout().ContainsKey("test_trinket"));

            Assert.AreEqual(2, raid.PackAddAt("test_trinket", 3, 2), "the whole stack goes in");
            Assert.IsTrue(raid.ItemSpot(true, "test_trinket", out int c, out int r));
            Assert.AreEqual(new Vector2Int(3, 2), new Vector2Int(c, r));
        }

        [UnityTest]
        public IEnumerator DragBackToStash_LandsOnTheCellDroppedOn()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("test_trinket", 2)));
            yield return null;
            raid.ShowTab(HubTab.Stash);
            raid.PackAdd("test_trinket", int.MaxValue);

            Assert.AreEqual(2, raid.PackRemoveAt("test_trinket", 10, 6));

            Assert.IsTrue(raid.ItemSpot(false, "test_trinket", out int c, out int r));
            Assert.AreEqual(new Vector2Int(10, 6), new Vector2Int(c, r));
        }

        [UnityTest]
        public IEnumerator Bag_NewItem_IsRefused_WhenThePlacedItemsLeaveNoGapForIt()
        {
            // A 5 x 1 bag (the weapon is in hand, not in it): a trinket moved to the middle leaves two
            // cells either side of it, so the 3 x 1 pry bar has no gap, though five cells less one
            // taken would hold it if everything were repacked.
            _configs.Raid.BagColumns = 5;
            _configs.Raid.BagRows = 1;
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("test_trinket", 1), ("pry_bar", 1)));
            yield return null;
            raid.ShowTab(HubTab.Stash);
            raid.PackAdd("test_trinket");
            Assert.IsTrue(raid.MoveInBag("test_trinket", 2, 0));

            Assert.IsFalse(raid.BagHasRoomFor("pry_bar"));
            Assert.IsFalse(raid.PackAdd("pry_bar"));
            Assert.IsTrue(raid.MoveInBag("test_trinket", 4, 0), "moving the trinket to the end opens a gap");
            Assert.IsTrue(raid.PackAdd("pry_bar"));
        }

        [UnityTest]
        public IEnumerator MouseDrag_FromStashOntoABagCell_PacksTheStackOnThatCell()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("test_trinket", 2)));
            yield return null;
            raid.ShowTab(HubTab.Stash);
            yield return null;

            // The only longsword is packed, so the stash shows just the trinket.
            GameObject block = GameObject.Find("StashSlot0");
            var bag = (RectTransform)GameObject.Find("PackGrid").transform;
            Vector2 press = RectTransformUtility.WorldToScreenPoint(null, ((RectTransform)block.transform).TransformPoint(((RectTransform)block.transform).rect.center));
            Vector2 cell = RectTransformUtility.WorldToScreenPoint(null, bag.TransformPoint(new Vector3(5.5f * PackScreen.Cell, -3.5f * PackScreen.Cell, 0f)));
            var e = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
            {
                position = press, pressPosition = press, button = UnityEngine.EventSystems.PointerEventData.InputButton.Left,
            };

            UnityEngine.EventSystems.ExecuteEvents.Execute(block, e, UnityEngine.EventSystems.ExecuteEvents.beginDragHandler);
            e.pointerDrag = block;
            e.position = cell;
            UnityEngine.EventSystems.ExecuteEvents.Execute(bag.gameObject, e, UnityEngine.EventSystems.ExecuteEvents.dropHandler);
            UnityEngine.EventSystems.ExecuteEvents.Execute(block, e, UnityEngine.EventSystems.ExecuteEvents.endDragHandler);

            Assert.AreEqual(2, raid.CurrentLoadout()["test_trinket"], "the whole stack is packed");
            Assert.IsTrue(raid.ItemSpot(true, "test_trinket", out int c, out int r));
            Assert.AreEqual(new Vector2Int(5, 3), new Vector2Int(c, r));
        }

        // The picture inside an item block.
        private static Image Square(string name)
        {
            GameObject slot = GameObject.Find(name);
            Assert.IsNotNull(slot, name);
            return slot.transform.Find("Icon").GetComponent<Image>();
        }

        [UnityTest]
        public IEnumerator Stash_PackingAnItem_BringsItOnTheRaid_AndPuttingItBackLeavesItBehind()
        {
            // A second class in the roster, so its weapon counts as a class weapon.
            var rogue = ScriptableObject.CreateInstance<ClassConfig>();
            rogue.Class = PlayerClass.Rogue;
            rogue.WeaponItemId = "daggers";
            _configs.Roster.Classes = new[] { _fighter, rogue };
            _owned = _owned.Append(rogue).ToArray();
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("lockpick", 3), ("reagents", 2), ("silver_chalice", 1), ("daggers", 1)));
            yield return null;
            raid.SelectClass(PlayerClass.Fighter);
            Assert.IsFalse(raid.CurrentLoadout().ContainsKey("reagents"), "not in the usual kit");

            Assert.IsTrue(raid.PackAdd("reagents"));
            Assert.IsTrue(raid.PackAdd("reagents"));
            Assert.IsFalse(raid.PackAdd("reagents"), "the stash has only two");
            Assert.IsTrue(raid.PackRemove("lockpick"));
            Assert.IsFalse(raid.PackRemove("longsword"), "the weapon always comes");
            Assert.IsFalse(raid.PackAdd("silver_chalice"), "treasure stays home");
            Assert.IsFalse(raid.PackAdd("daggers"), "another class's weapon");

            Assert.IsTrue(raid.BeginRaid());
            Assert.AreEqual(2, raid.Carry.Gear.Count("reagents"));
            Assert.AreEqual(2, raid.Carry.Gear.Count("lockpick"));
            Assert.AreEqual(1, raid.Carry.Gear.Count("longsword"));
            Assert.AreEqual(1, raid.Stash.Items.Count("lockpick"), "the one put back stays in the stash");
        }

        [UnityTest]
        public IEnumerator Stash_PackTheUsualKit_ForgetsThePlayersPacking()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1), ("lockpick", 3), ("holy_water", 1)));
            yield return null;
            raid.SelectClass(PlayerClass.Fighter);
            Dictionary<string, int> usual = raid.CurrentLoadout();
            raid.PackAdd("holy_water");
            Assert.IsTrue(raid.HasCustomPack);

            raid.PackUsualKit();

            Assert.IsFalse(raid.HasCustomPack);
            CollectionAssert.AreEquivalent(usual, raid.CurrentLoadout());
        }

        [UnityTest]
        public IEnumerator Trader_HandingInAQuest_TakesTheItems_Pays_AndOffersTheNextOne()
        {
            QuestOffer first = _configs.Shop.Quests[0];
            RaidSession raid = Build(Stash(0, ("longsword", 1), (first.ItemId, first.Count)));
            yield return null;
            Assert.AreEqual(_configs.Shop.QuestsShown, raid.OpenQuests().Count);
            Assert.AreEqual(first.Id, raid.OpenQuests()[0].Id);

            Assert.IsTrue(raid.TurnInQuest(first.Id));

            Assert.AreEqual(first.Reward, raid.Stash.Gold);
            Assert.AreEqual(0, raid.Stash.Items.Count(first.ItemId));
            Assert.IsFalse(raid.OpenQuests().Exists(q => q.Id == first.Id), "done quests are not offered again");
            Assert.AreEqual(_configs.Shop.QuestsShown, raid.OpenQuests().Count, "the next one takes its place");
            Assert.IsFalse(raid.TurnInQuest(first.Id));
        }

        [UnityTest]
        public IEnumerator Trader_Quest_WithoutTheItems_IsRefused()
        {
            RaidSession raid = Build(Stash(0, ("longsword", 1)));
            yield return null;

            Assert.IsFalse(raid.TurnInQuest(_configs.Shop.Quests[0].Id));

            Assert.AreEqual(0, raid.Stash.Gold);
        }

        [UnityTest]
        public IEnumerator Quests_PayMoreThanSellingTheItems()
        {
            yield return null;
            Dictionary<string, int> prices = _configs.Shop.TreasurePrices();
            foreach (QuestOffer q in _configs.Shop.Quests)
                Assert.Greater(q.Reward, q.Count * prices[q.ItemId], $"'{q.Id}' should beat selling");
        }
    }
}
