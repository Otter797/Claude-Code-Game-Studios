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
        private readonly List<string> _shownSell = new List<string>();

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
            _shopScreen.SetOpen(true);
            if (_stashPanel != null) _stashPanel.gameObject.SetActive(false);
            RefreshShop();
        }

        /// <summary>Closes the shop and returns to the stash.</summary>
        public void CloseShop()
        {
            if (_shopScreen == null) return;
            _shopScreen.SetOpen(false);
            if (_built) RefreshStashPanel();
        }

        /// <summary>Buys one stack of <paramref name="itemId"/> (tests and the shop screen).</summary>
        public Shop.Result BuyItem(string itemId)
        {
            if (_shopConfig == null || !_shopConfig.TryGetItem(itemId, out ItemOffer offer)) return Shop.Result.Invalid;
            return AfterPurchase(Shop.Buy(Stash, ShopConfig.ToOffer(offer)), $"Bought {offer.Count} {Pretty(itemId)}.");
        }

        /// <summary>Unlocks a skill for good.</summary>
        public Shop.Result BuyUnlock(SkillId skill) =>
            _shopConfig == null ? Shop.Result.Invalid
                : AfterPurchase(Shop.Buy(Stash, new ShopOffer(ShopKind.Unlock, UnlockIds.Of(skill), _shopConfig.SkillUnlockPrice)),
                    $"Unlocked {ClassKits.DisplayName(skill)}.");

        /// <summary>Unlocks a perk for good.</summary>
        public Shop.Result BuyUnlock(PerkId perk) =>
            _shopConfig == null ? Shop.Result.Invalid
                : AfterPurchase(Shop.Buy(Stash, new ShopOffer(ShopKind.Unlock, UnlockIds.Of(perk), _shopConfig.PerkUnlockPrice)),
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
            Toast($"The quartermaster lends you a battered {Pretty(cls.WeaponItemId)}.", 4f);
        }

        private void BuildShopUi(UnityEngine.RectTransform root)
        {
            _shopScreen = new ShopScreen(root);
            _shopScreen.BuyItemClicked += i => { if (i < _shownItems.Count) BuyItem(_shownItems[i].ItemId); };
            _shopScreen.BuyUnlockClicked += HandleUnlockClicked;
            _shopScreen.SellClicked += HandleSellClicked;
            _shopScreen.SellAllClicked += () => SellAllTreasure();
            _shopScreen.CloseClicked += CloseShop;
        }

        private void HandleUnlockClicked(int i)
        {
            if (i >= _shownUnlocks.Count) return;
            string id = _shownUnlocks[i].Id;
            if (id.StartsWith("skill:") && System.Enum.TryParse(id.Substring(6), out SkillId s)) BuyUnlock(s);
            else if (id.StartsWith("perk:") && System.Enum.TryParse(id.Substring(5), out PerkId p)) BuyUnlock(p);
        }

        private void HandleSellClicked(int i)
        {
            if (_shopConfig == null || i >= _shownSell.Count) return;
            string id = _shownSell[i];
            _shopConfig.TreasurePrices().TryGetValue(id, out int price);
            if (Shop.TrySell(Stash, id, price))
            {
                Save();
                Toast($"Sold a {Pretty(id)} for {price} gold.");
            }
            RefreshShopIfOpen();
        }

        // Stash-phase keys for the shop: M opens it, Esc closes it.
        private bool HandleShopKeys(Keyboard kb)
        {
            if (kb == null || _shopConfig == null) return false;
            if (IsShopOpen)
            {
                if (kb.escapeKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame) CloseShop();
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
            var view = new ShopView { Header = $"SHOP  ·  <color=#FFD15A>{Stash.Gold} gold</color>" };

            _shownItems.Clear();
            var items = new List<ShopRow>();
            foreach (ItemOffer o in _shopConfig.Items)
            {
                if (string.IsNullOrEmpty(o.ItemId)) continue;
                _shownItems.Add(o);
                string count = o.Count > 1 ? $"{o.Count} x " : "";
                items.Add(new ShopRow
                {
                    Text = $"{count}{Pretty(o.ItemId)}  ·  {o.Price} gold  <size=15>(have {Stash.Items.Count(o.ItemId)})</size>",
                    Enabled = Stash.Gold >= o.Price,
                });
            }
            view.Items = items.ToArray();

            _shownUnlocks.Clear();
            var unlocks = new List<ShopRow>();
            ClassConfig cls = ChosenClass;
            if (cls != null)
            {
                foreach (SkillId s in ClassKits.SkillsOf(cls.Class))
                {
                    if (!SkillCaster.IsBuilt(s) || IsUnlocked(cls, s)) continue;
                    _shownUnlocks.Add(new ShopOffer(ShopKind.Unlock, UnlockIds.Of(s), _shopConfig.SkillUnlockPrice));
                    unlocks.Add(new ShopRow
                    {
                        Text = $"Skill: {ClassKits.DisplayName(s)}  ·  {_shopConfig.SkillUnlockPrice} gold",
                        Enabled = Stash.Gold >= _shopConfig.SkillUnlockPrice,
                    });
                }
                foreach (PerkId p in ClassKits.PerksOf(cls.Class))
                {
                    if (!SkillCaster.IsBuilt(p) || IsUnlocked(cls, p)) continue;
                    _shownUnlocks.Add(new ShopOffer(ShopKind.Unlock, UnlockIds.Of(p), _shopConfig.PerkUnlockPrice));
                    unlocks.Add(new ShopRow
                    {
                        Text = $"Perk: {ClassKits.DisplayName(p)}  ·  {_shopConfig.PerkUnlockPrice} gold",
                        Enabled = Stash.Gold >= _shopConfig.PerkUnlockPrice,
                    });
                }
                if (unlocks.Count == 0)
                    unlocks.Add(new ShopRow { Text = $"Every {cls.DisplayName} skill and perk is unlocked", Enabled = false });
            }
            view.Unlocks = unlocks.ToArray();

            _shownSell.Clear();
            var sell = new List<ShopRow>();
            int total = 0;
            foreach (TreasurePrice t in _shopConfig.Treasures)
            {
                int have = Stash.Items.Count(t.ItemId);
                if (have <= 0) continue;
                _shownSell.Add(t.ItemId);
                total += have * t.Price;
                sell.Add(new ShopRow { Text = $"{Pretty(t.ItemId)} x{have}  ·  {t.Price} gold each", Enabled = true });
            }
            if (sell.Count == 0) sell.Add(new ShopRow { Text = "No treasure to sell yet", Enabled = false });
            view.Sell = sell.ToArray();
            view.CanSellAll = total > 0;
            view.SellAllText = total > 0 ? $"Sell all treasure  ·  {total} gold" : "Sell all treasure";

            _shopScreen.Show(view);
        }
    }
}
