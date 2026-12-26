using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Skills;
using UnityEngine;
using UnityEngine.InputSystem;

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
            if (_built && CurrentPhase == Phase.Stash) RefreshStashPanel();
        }

        /// <summary>Buys one stack of <paramref name="itemId"/> (tests and the shop screen).</summary>
        public Shop.Result BuyItem(string itemId)
        {
            if (_shopConfig == null || !_shopConfig.TryGetItem(itemId, out ItemOffer offer)) return Shop.Result.Invalid;
            return AfterPurchase(Shop.Buy(Stash, ShopConfig.ToOffer(offer)), $"Bought {offer.Count} {ItemName(itemId).ToLowerInvariant()}.");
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
            Toast($"The quartermaster lends you a battered {ItemName(cls.WeaponItemId).ToLowerInvariant()}.", 4f);
        }

        private void BuildShopUi(UnityEngine.RectTransform root)
        {
            _shopScreen = new ShopScreen(root, _config.StashColumns, _config.StashRows);
            _shopScreen.MerchantClicked += SelectMerchant;
            _shopScreen.BuyItemClicked += i => { if (i < _shownItems.Count) BuyItem(_shownItems[i].ItemId); };
            _shopScreen.BuyUnlockClicked += HandleUnlockClicked;
            _shopScreen.SellClicked += i => HandleSellClicked(i, 1);
            _shopScreen.SellStackDropped += i => HandleSellClicked(i, int.MaxValue);
            _shopScreen.SellAllClicked += () => SellAllTreasure();
            _shopScreen.StashMoved += (i, c, r) => { if (i < _shownSell.Count && !MoveInStash(_shownSell[i], c, r)) Toast("No room there."); };
            _shopScreen.QuestClicked += i => { if (i < _shownQuests.Count) TurnInQuest(_shownQuests[i].Id); };
        }

        /// <summary>Sells up to <paramref name="count"/> of a treasure from the stash; returns the gold earned.</summary>
        public int SellTreasure(string itemId, int count)
        {
            if (_shopConfig == null || Stash == null || count <= 0) return 0;
            if (!_shopConfig.TreasurePrices().TryGetValue(itemId, out int price)) return 0;
            int sold = 0;
            while (sold < count && Shop.TrySell(Stash, itemId, price)) sold++;
            if (sold > 0)
            {
                Save();
                string name = ItemName(itemId).ToLowerInvariant();
                Toast(sold == 1 ? $"Sold a {name} for {price} gold." : $"Sold {sold} {name} for {sold * price} gold.");
            }
            RefreshShopIfOpen();
            return sold * price;
        }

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

        // Stash-phase keys for the shop: M opens it, Esc closes it.
        private bool HandleShopKeys(Keyboard kb)
        {
            if (kb == null || _shopConfig == null) return false;
            if (IsShopOpen)
            {
                if (kb.escapeKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame) CloseShop();
                Key[] digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
                for (int i = 0; i < digits.Length; i++)
                    if (kb[digits[i]].wasPressedThisFrame) SelectMerchant(i);
                return true;   // the stash's own keys wait while the shop is open
            }
            if (kb.mKey.wasPressedThisFrame)
            {
                OpenShop();
                return true;
            }
            return false;
        }

        private void RefreshShopIfOpen()
        {
            if (IsShopOpen) RefreshShop();
            else if (_built && CurrentPhase == Phase.Stash) RefreshStashPanel();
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
                view.Header = $"{merchants[_merchant].Name.ToUpperInvariant()}  ·  {merchants[_merchant].Title}";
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
                slot.Note = $"<color={(afford ? "#FFD15A" : "#D23A2A")}>{o.Price} gold</color> for {(o.Count > 1 ? $"{o.Count}" : "one")}  ·  you have {Stash.Items.Count(o.ItemId)}";
                slot.Tip = afford ? "Click, or drag it to your stash, to buy." : "Not enough gold.";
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
                    unlocks.Add(new ShopRow
                    {
                        Text = $"Skill: {ClassKits.DisplayName(s)}  ·  {_shopConfig.PriceOf(s)} gold",
                        Enabled = Stash.Gold >= _shopConfig.PriceOf(s),
                    });
                }
                foreach (PerkId p in ClassKits.PerksOf(cls.Class))
                {
                    if (!SkillCaster.IsBuilt(p) || IsUnlocked(cls, p)) continue;
                    _shownUnlocks.Add(new ShopOffer(ShopKind.Unlock, UnlockIds.Of(p), _shopConfig.PriceOf(p)));
                    unlocks.Add(new ShopRow
                    {
                        Text = $"Perk: {ClassKits.DisplayName(p)}  ·  {_shopConfig.PriceOf(p)} gold",
                        Enabled = Stash.Gold >= _shopConfig.PriceOf(p),
                    });
                }
                if (unlocks.Count == 0)
                    unlocks.Add(new ShopRow { Text = $"Every {cls.DisplayName} skill and perk is learned", Enabled = false });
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
            foreach (string id in ids)
            {
                int have = Stash.Items.Count(id);
                if (have <= 0) continue;
                _shownSell.Add(id);
                PackSlot slot = GridSlot(id, have);
                bool sellable = prices.TryGetValue(id, out int price);
                if (sellable) total += have * price;
                slot.Enabled = !fence || sellable;
                if (fence && sellable)
                {
                    slot.Corner = $"{price}g";
                    slot.Note = $"<color=#FFD15A>{price} gold</color> each";
                    slot.Tip = $"Click: sell one.  Drag to {merchants[_merchant].Name}'s board: sell them all.";
                }
                stash.Add(slot);
            }
            PlaceSlots(StashLayout(), _config.StashColumns, _config.StashRows, _shownSell, stash, record: false);
            view.Stash = stash.ToArray();
            view.StashHeader = $"YOUR STASH  ·  <color=#FFD15A>{Stash.Gold}</color> gold";

            _sb.Clear();
            _sb.Append("<color=#C79A3D>WHAT I PAY</color>\n");
            foreach (TreasurePrice t in _shopConfig.Treasures)
            {
                int have = Stash.Items.Count(t.ItemId);
                _sb.Append(ItemName(t.ItemId)).Append("  <color=#FFD15A>").Append(t.Price).Append("g</color>");
                if (have > 0) _sb.Append("  <color=#A89E88>(you have ").Append(have).Append(")</color>");
                _sb.Append('\n');
            }
            view.PriceList = _sb.ToString();
            view.CanSellAll = total > 0;
            view.SellAllText = total > 0 ? $"Sell all treasure  ·  {total} gold" : "No treasure to sell yet";

            _shopScreen.Show(view);
            if (_hubBar != null) _hubBar.Show(true, _tab, Stash.Gold);
        }
    }
}
