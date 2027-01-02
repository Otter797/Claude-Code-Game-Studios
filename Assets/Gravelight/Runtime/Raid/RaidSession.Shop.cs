using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Skills;
using Gravelight.UI;
using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>The raid session's shop and unlocks (build step 7).</summary>
    public sealed partial class RaidSession
    {
        [SerializeField] private ShopConfig _shopConfig;
        private ShopScreen _shopScreen;
        private readonly List<ItemOffer> _shownItems = new List<ItemOffer>();
        private readonly List<ShopOffer> _shownUnlocks = new List<ShopOffer>();
        private readonly List<string> _shownSell = new List<string>();   // the stash as shown on the merchants screen
        private int _merchant;

        /// <summary>The merchant being dealt with (index into the shop config's merchants).</summary>
        public int CurrentMerchant => _merchant;

        /// <summary>Deals with the merchant at <paramref name="index"/> (index into the shop config's merchants).</summary>
        public void SelectMerchant(int index)
        {
            if (_shopConfig == null || _shopConfig.Merchants == null || index < 0 || index >= _shopConfig.Merchants.Length) return;
            _merchant = index;
            RefreshShopIfOpen();
        }

        /// <summary>
        /// Uses <paramref name="stash"/> (or a fresh starter stash) in memory, never saved: for tests
        /// and demos. Call before the session's first frame.
        /// </summary>
        public void UseEphemeralStash(StashModel stash = null)
        {
            _persist = false;
            EnsureCaster();
            StashStore.Loot = _loot;
            Stash = stash ?? StashStore.CreateStarter(_config, _caster != null ? _caster.Roster : null);
        }

        /// <summary>Shop prices and unlock costs; null = everything unlocked, no shop.</summary>
        public void SetShop(ShopConfig shop) => _shopConfig = shop;

        /// <summary>The shop's config, or null.</summary>
        public ShopConfig ShopSettings => _shopConfig;

        /// <summary>True while the shop screen is open.</summary>
        public bool IsShopOpen => _shopScreen != null && _shopScreen.IsOpen;

        /// <summary>True when <paramref name="skill"/> may be slotted: a starting pick, bought, or there is no shop.</summary>
        public bool IsUnlocked(ClassConfig cls, SkillId skill) =>
            _shopConfig == null || Shop.IsUnlocked(Stash?.Unlocks, UnlockIds.Of(skill), skill, cls.DefaultSkills);

        /// <summary>True when <paramref name="perk"/> may be slotted: a starting pick, bought, or there is no shop.</summary>
        public bool IsUnlocked(ClassConfig cls, PerkId perk) =>
            _shopConfig == null || Shop.IsUnlocked(Stash?.Unlocks, UnlockIds.Of(perk), perk, cls.DefaultPerks);

        /// <summary>Opens the shop (stash phase only).</summary>
        public void OpenShop()
        {
            if (_shopConfig == null || _shopScreen == null || CurrentPhase != Phase.Stash) return;
            if (!_built)
            {
                _shopScreen.SetOpen(true);
                return;
            }
            ShowTab(HubTab.Trader);
        }

        /// <summary>Closes the shop and returns to the stash.</summary>
        public void CloseShop()
        {
            if (_shopScreen == null) return;
            _shopScreen.SetOpen(false);
            if (_tab == HubTab.Trader) _tab = _tabBeforeTrader;
            if (_built && CurrentPhase == Phase.Stash) RefreshMenus();
        }

        /// <summary>Buys one stack of <paramref name="itemId"/> (tests and the shop screen).</summary>
        public Shop.Result BuyItem(string itemId)
        {
            if (_shopConfig == null || !_shopConfig.TryGetItem(itemId, out ItemOffer offer)) return Shop.Result.Invalid;
            return AfterPurchase(Shop.Buy(Stash, ShopConfig.ToOffer(offer)), $"{ItemName(itemId)}{Times(offer.Count)} bought.");
        }

        /// <summary>Unlocks a skill for good.</summary>
        public Shop.Result BuyUnlock(SkillId skill) =>
            _shopConfig == null ? Shop.Result.Invalid
                : AfterPurchase(Shop.Buy(Stash, new ShopOffer(ShopKind.Unlock, UnlockIds.Of(skill), _shopConfig.PriceOf(skill))),
                    $"Unlocked {ClassKits.DisplayName(skill)}.");

        /// <summary>Unlocks a perk for good.</summary>
        public Shop.Result BuyUnlock(PerkId perk) =>
            _shopConfig == null ? Shop.Result.Invalid
                : AfterPurchase(Shop.Buy(Stash, new ShopOffer(ShopKind.Unlock, UnlockIds.Of(perk), _shopConfig.PriceOf(perk))),
                    $"Unlocked {ClassKits.DisplayName(perk)}.");

        /// <summary>Sells every treasure in the stash; returns the gold earned.</summary>
        public int SellAllTreasure()
        {
            if (_shopConfig == null) return 0;
            int gold = Shop.SellAll(Stash, _shopConfig.TreasurePrices());
            if (gold > 0)
            {
                Save();
                Toast($"Sold your treasure for {gold} gold.");
            }
            RefreshShopIfOpen();
            return gold;
        }

        private Shop.Result AfterPurchase(Shop.Result result, string success)
        {
            if (result == Shop.Result.Ok)
            {
                Save();
                Toast(success);
            }
            else if (result == Shop.Result.NotEnoughGold) Toast("Not enough gold.");
            RefreshShopIfOpen();
            return result;
        }

        // A death can take a class's last weapon; with no gold to replace it, the quartermaster lends one.
        private void EnsureLoanerWeapon()
        {
            ClassConfig cls = ChosenClass;
            if (_shopConfig == null || cls == null || Stash == null || string.IsNullOrEmpty(cls.WeaponItemId)) return;
            int price = _shopConfig.TryGetItem(cls.WeaponItemId, out ItemOffer offer) ? offer.Price : 0;
            if (!Shop.NeedsLoanerWeapon(Stash, cls.WeaponItemId, price)) return;
            Stash.Items.Add(cls.WeaponItemId, 1);
            Save();
            Toast($"On loan from the quartermaster: {ItemName(cls.WeaponItemId).ToLowerInvariant()}.", 4f);
        }

        private void BuildShopUi(RectTransform canvas)
        {
            _shopScreen = new ShopScreen(canvas, _config.StashColumns, _config.StashRows);
            _shopScreen.MerchantClicked += SelectMerchant;
            _shopScreen.BuyItemClicked += i => { if (i < _shownItems.Count) BuyItem(_shownItems[i].ItemId); };
            _shopScreen.BuyUnlockClicked += HandleUnlockClicked;
            _shopScreen.SellClicked += i => HandleSellClicked(i, 1);
            _shopScreen.SellStackDropped += i => HandleSellClicked(i, int.MaxValue);
            _shopScreen.SellAllClicked += () => SellAllTreasure();
            _shopScreen.StashMoved += (i, c, r, turned) => { if (i < _shownSell.Count && !MoveInStash(_shownSell[i], c, r, turned)) Toast("No room there."); };
            _shopScreen.QuestClicked += i => { if (i < _shownQuests.Count) TurnInQuest(_shownQuests[i].Id); };
        }

        /// <summary>
        /// Sells up to <paramref name="count"/> of a treasure or of a piece of armour from the stash; returns the gold earned. What the
        /// chosen class wears is not sold.
        /// </summary>
        public int SellTreasure(string itemId, int count)
        {
            if (_shopConfig == null || Stash == null || count <= 0) return 0;
            if (!_shopConfig.TreasurePrices().TryGetValue(itemId, out int price))
            {
                price = SecondHand(itemId);
                count = Mathf.Min(count, Spare(itemId));
                if (price <= 0) return 0;
            }
            int sold = 0;
            while (sold < count && Shop.TrySell(Stash, itemId, price)) sold++;
            if (sold > 0)
            {
                Save();
                Toast($"{ItemName(itemId)}{Times(sold)} sold for {sold * price} gold.");
            }
            RefreshShopIfOpen();
            return sold * price;
        }

        // What the fence gives for a piece of armour; 0 for anything else.
        private int SecondHand(string itemId) => _shopConfig != null && IsArmour(itemId) ? _shopConfig.SecondHand(itemId) : 0;

        // How many of it are in the stash and not worn.
        private int Spare(string itemId) => Stash.Items.Count(itemId) - (IsWorn(itemId) ? 1 : 0);

        private static string Times(int count) => count > 1 ? $" ×{count}" : "";

        private void HandleUnlockClicked(int i)
        {
            if (i >= _shownUnlocks.Count) return;
            string id = _shownUnlocks[i].Id;
            if (id.StartsWith("skill:") && System.Enum.TryParse(id.Substring(6), out SkillId s)) BuyUnlock(s);
            else if (id.StartsWith("perk:") && System.Enum.TryParse(id.Substring(5), out PerkId p)) BuyUnlock(p);
        }

        private void HandleSellClicked(int i, int count)
        {
            if (i >= _shownSell.Count || CurrentMerchantKind() != MerchantKind.Fence) return;
            SellTreasure(_shownSell[i], count);
        }

        private MerchantKind CurrentMerchantKind() =>
            _shopConfig != null && _shopConfig.Merchants != null && _merchant < _shopConfig.Merchants.Length
                ? _shopConfig.Merchants[_merchant].Kind : MerchantKind.Wares;

        private void RefreshShopIfOpen()
        {
            if (IsShopOpen) RefreshShop();
            else if (_built && CurrentPhase == Phase.Stash) RefreshMenus();
        }

        private void RefreshShop()
        {
            if (_shopScreen == null || _shopConfig == null) return;
            Merchant[] merchants = _shopConfig.Merchants ?? new Merchant[0];
            if (_merchant >= merchants.Length) _merchant = 0;
            var view = new ShopView { Merchants = new MerchantCard[Mathf.Min(merchants.Length, ShopScreen.MaxMerchants)] };
            for (int i = 0; i < view.Merchants.Length; i++)
                view.Merchants[i] = new MerchantCard
                {
                    Name = merchants[i].Name, Title = merchants[i].Title, Selected = i == _merchant,
                    Sign = string.IsNullOrEmpty(merchants[i].SignItemId) ? null : ItemIcon(merchants[i].SignItemId),
                };
            MerchantKind kind = merchants.Length > 0 ? merchants[_merchant].Kind : MerchantKind.Wares;
            view.Kind = kind;
            if (merchants.Length > 0)
            {
                (view.Name, view.Title) = (merchants[_merchant].Name, merchants[_merchant].Title);
                view.Greeting = $"\u201C{merchants[_merchant].Greeting}\u201D";
            }

            // Wares: what this merchant sells, the price in the corner.
            _shownItems.Clear();
            var wares = new List<PackSlot>();
            foreach (ItemOffer o in merchants.Length > 0 ? _shopConfig.WaresOf(_merchant) : new List<ItemOffer>(_shopConfig.Items))
            {
                if (string.IsNullOrEmpty(o.ItemId)) continue;
                _shownItems.Add(o);
                bool afford = Stash.Gold >= o.Price;
                PackSlot slot = GridSlot(o.ItemId, o.Count);
                slot.Enabled = afford;
                slot.Corner = $"{o.Price}g";
                (slot.PriceOf, slot.Price) = (o.Count > 1 ? $"{o.Count} for" : "Costs", $"{o.Price} gold");
                string have = $"You have {Stash.Items.Count(o.ItemId)}.";
                slot.Note = string.IsNullOrEmpty(slot.Note) ? have : $"{slot.Note}\n{have}";
                slot.Tip = afford ? "Click to buy." : $"<color={MenuKit.Tag(MenuKit.Warning)}>You cannot pay for it.</color>";
                wares.Add(slot);
            }
            view.Wares = wares.ToArray();

            // The trainer: the chosen class's skills and perks still to learn.
            _shownUnlocks.Clear();
            var unlocks = new List<ShopRow>();
            ClassConfig cls = ChosenClass;
            if (cls != null)
            {
                foreach (SkillId s in ClassKits.SkillsOf(cls.Class))
                {
                    if (!SkillCaster.IsBuilt(s) || IsUnlocked(cls, s)) continue;
                    _shownUnlocks.Add(new ShopOffer(ShopKind.Unlock, UnlockIds.Of(s), _shopConfig.PriceOf(s)));
                    unlocks.Add(Lesson(ClassKits.DisplayName(s), "Skill", KitText.Describe(s), _shopConfig.PriceOf(s)));
                }
                foreach (PerkId p in ClassKits.PerksOf(cls.Class))
                {
                    if (!SkillCaster.IsBuilt(p) || IsUnlocked(cls, p)) continue;
                    _shownUnlocks.Add(new ShopOffer(ShopKind.Unlock, UnlockIds.Of(p), _shopConfig.PriceOf(p)));
                    unlocks.Add(Lesson(ClassKits.DisplayName(p), "Perk", KitText.Describe(p), _shopConfig.PriceOf(p)));
                }
                if (unlocks.Count == 0)
                    unlocks.Add(new ShopRow { Title = $"The {cls.DisplayName.ToLowerInvariant()} knows it all", Text = "There is nothing left for me to teach.", Enabled = false });
            }
            view.Unlocks = unlocks.ToArray();
            view.Quests = QuestRows();

            // The stash, and at the fence what each treasure fetches.
            Dictionary<string, int> prices = _shopConfig.TreasurePrices();
            bool fence = kind == MerchantKind.Fence;
            var ids = new List<string>(Stash.Items.Counts.Keys);
            ids.Sort((a, b) => string.CompareOrdinal(ItemName(a), ItemName(b)));
            _shownSell.Clear();
            var stash = new List<PackSlot>();
            int total = 0;
            const string many = "Click to sell one, with Shift to sell all.";
            foreach (string id in ids)
            {
                int have = Stash.Items.Count(id);
                if (have <= 0) continue;
                _shownSell.Add(id);
                PackSlot slot = GridSlot(id, have);
                bool treasure = prices.TryGetValue(id, out int price);
                if (treasure) total += have * price;
                else price = SecondHand(id);
                int spare = Spare(id);
                bool sellable = treasure || price > 0 && spare > 0;
                if (spare < have) slot.Note += have > 1 ? "\nYou wear one of them." : "\nYou wear it.";
                slot.Enabled = !fence || sellable;
                if (fence && sellable)
                {
                    slot.Corner = $"{price}g";
                    slot.Tip = spare > 1 ? many : "Click to sell it.";
                }
                stash.Add(slot);
            }
            PlaceSlots(StashLayout(), _config.StashColumns, _config.StashRows, _shownSell, stash, record: false);
            view.Stash = stash.ToArray();
            view.StashNote = StashNote();

            // What the fence pays, dearest first.
            var paid = new List<TreasurePrice>(_shopConfig.Treasures);
            paid.Sort((a, b) => b.Price.CompareTo(a.Price));
            view.Prices = new ShopRow[paid.Count];
            for (int i = 0; i < paid.Count; i++)
            {
                int have = Stash.Items.Count(paid[i].ItemId);
                PackSlot item = GridSlot(paid[i].ItemId, have);
                view.Prices[i] = new ShopRow { Title = item.Name, Icon = item.Icon, Look = item.Look, Price = item.Price, Have = have > 0 ? $"you have {have}" : "", Enabled = have > 0 };
            }
            view.CanSellAll = total > 0;
            view.SellAllText = total > 0 ? $"Sell all your treasure for {total} gold" : "You have no treasure to sell";

            _shopScreen.Show(view);
            if (_hubBar != null) _hubBar.Show(true, _tab, Stash.Gold);
        }

        private ShopRow Lesson(string title, string kind, string what, int price) =>
            new ShopRow { Title = title, Text = $"{kind}. {what}", Price = $"{price} gold", Enabled = Stash.Gold >= price };
    }
}
