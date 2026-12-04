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
            Assert.AreEqual(90f, _manor.Player.GetComponentInChildren<Camera>().fieldOfView, 0.01f);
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
    }
}
