using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>What a shop offer gives.</summary>
    public enum ShopKind
    {
        /// <summary>Items into the stash (tools, ammo, weapons).</summary>
        Item,
        /// <summary>A skill or perk unlock, bought once.</summary>
        Unlock,
    }

    /// <summary>One thing the shop sells.</summary>
    public readonly struct ShopOffer
    {
        /// <summary>Creates an offer.</summary>
        public ShopOffer(ShopKind kind, string id, int price, int count = 1)
        {
            Kind = kind;
            Id = id;
            Price = price;
            Count = count;
        }

        /// <summary>Item or unlock.</summary>
        public ShopKind Kind { get; }
        /// <summary>Item id, or an unlock id (see <see cref="UnlockIds"/>).</summary>
        public string Id { get; }
        /// <summary>Gold.</summary>
        public int Price { get; }
        /// <summary>Items per purchase (items only).</summary>
        public int Count { get; }
    }

    /// <summary>Unlock ids for skills and perks: "skill:Volley", "perk:EagleEye".</summary>
    public static class UnlockIds
    {
        /// <summary>The unlock id of a skill.</summary>
        public static string Of(SkillId skill) => "skill:" + skill;
        /// <summary>The unlock id of a perk.</summary>
        public static string Of(PerkId perk) => "perk:" + perk;
    }

    /// <summary>The skills and perks bought so far. Kept in the stash, so a death never loses them.</summary>
    public sealed class UnlockSet
    {
        private readonly HashSet<string> _ids = new HashSet<string>();

        /// <summary>Every unlock id owned.</summary>
        public IEnumerable<string> All => _ids;
        /// <summary>How many unlocks are owned.</summary>
        public int Count => _ids.Count;

        /// <summary>True when <paramref name="id"/> is unlocked.</summary>
        public bool Has(string id) => !string.IsNullOrEmpty(id) && _ids.Contains(id);

        /// <summary>Unlocks <paramref name="id"/>; false when already owned or empty.</summary>
        public bool Add(string id) => !string.IsNullOrEmpty(id) && _ids.Add(id);

        /// <summary>Forgets every unlock.</summary>
        public void Clear() => _ids.Clear();
    }

    /// <summary>
    /// The shop between raids (build step 7): buy items and unlocks with banked gold, sell treasure
    /// for gold, and a free replacement weapon when a broke player has none (so a death can never
    /// leave a class unplayable).
    /// <example><code>
    /// if (Shop.TryBuy(stash, new ShopOffer(ShopKind.Item, "lockpick", 30, 3))) Save();
    /// </code></example>
    /// </summary>
    public static class Shop
    {
        /// <summary>Why a purchase failed, or Ok.</summary>
        public enum Result { Ok, NotEnoughGold, AlreadyOwned, Invalid }

        /// <summary>Buys <paramref name="offer"/> if the stash can pay and does not already own the unlock.</summary>
        public static Result Buy(StashModel stash, ShopOffer offer)
        {
            if (stash == null) throw new ArgumentNullException(nameof(stash));
            if (string.IsNullOrEmpty(offer.Id) || offer.Price < 0 || (offer.Kind == ShopKind.Item && offer.Count <= 0)) return Result.Invalid;
            if (offer.Kind == ShopKind.Unlock && stash.Unlocks.Has(offer.Id)) return Result.AlreadyOwned;
            if (!stash.TrySpendGold(offer.Price)) return Result.NotEnoughGold;
            if (offer.Kind == ShopKind.Item) stash.Items.Add(offer.Id, offer.Count);
            else stash.Unlocks.Add(offer.Id);
            return Result.Ok;
        }

        /// <summary>True when the purchase went through.</summary>
        public static bool TryBuy(StashModel stash, ShopOffer offer) => Buy(stash, offer) == Result.Ok;

        /// <summary>Sells one <paramref name="itemId"/> for <paramref name="price"/> gold; false when the stash has none.</summary>
        public static bool TrySell(StashModel stash, string itemId, int price)
        {
            if (stash == null) throw new ArgumentNullException(nameof(stash));
            if (price < 0 || !stash.Items.TryRemove(itemId)) return false;
            stash.AddGold(price);
            return true;
        }

        /// <summary>Sells every item that has a price in <paramref name="prices"/>; returns the gold earned.</summary>
        public static int SellAll(StashModel stash, IReadOnlyDictionary<string, int> prices)
        {
            if (stash == null) throw new ArgumentNullException(nameof(stash));
            int earned = 0;
            foreach (KeyValuePair<string, int> price in prices)
            {
                int have = stash.Items.Count(price.Key);
                if (have <= 0 || price.Value < 0) continue;
                stash.Items.TryRemove(price.Key, have);
                stash.AddGold(price.Value * have);
                earned += price.Value * have;
            }
            return earned;
        }

        /// <summary>True when the stash has no <paramref name="weaponId"/> and cannot afford one: the quartermaster lends one free.</summary>
        public static bool NeedsLoanerWeapon(StashModel stash, string weaponId, int weaponPrice) =>
            stash != null && !string.IsNullOrEmpty(weaponId) && stash.Items.Count(weaponId) == 0 && stash.Gold < weaponPrice;

        /// <summary>
        /// True when a skill or perk may be taken: it is one of the class's starting picks, or it
        /// was bought.
        /// </summary>
        public static bool IsUnlocked<T>(UnlockSet unlocks, string unlockId, T item, IEnumerable<T> starting)
        {
            if (starting != null)
                foreach (T s in starting)
                    if (EqualityComparer<T>.Default.Equals(s, item)) return true;
            return unlocks != null && unlocks.Has(unlockId);
        }
    }
}
