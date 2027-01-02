using System;
using System.Collections.Generic;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Config
{
    /// <summary>One item stack the shop sells.</summary>
    [Serializable]
    public struct ItemOffer
    {
        public string ItemId;
        [Min(0)] public int Price;
        [Min(1)] public int Count;

        public ItemOffer(string itemId, int price, int count = 1)
        {
            ItemId = itemId;
            Price = price;
            Count = count;
        }
    }

    /// <summary>What a skill costs to unlock.</summary>
    [Serializable]
    public struct SkillPrice
    {
        public SkillId Skill;
        [Min(0)] public int Price;

        public SkillPrice(SkillId skill, int price)
        {
            Skill = skill;
            Price = price;
        }
    }

    /// <summary>What a perk costs to unlock.</summary>
    [Serializable]
    public struct PerkPrice
    {
        public PerkId Perk;
        [Min(0)] public int Price;

        public PerkPrice(PerkId perk, int price)
        {
            Perk = perk;
            Price = price;
        }
    }

    /// <summary>What the shop pays for one treasure.</summary>
    [Serializable]
    public struct TreasurePrice
    {
        public string ItemId;
        [Min(0)] public int Price;

        public TreasurePrice(string itemId, int price)
        {
            ItemId = itemId;
            Price = price;
        }
    }

    /// <summary>
    /// The shop between raids (build step 7): prices for tools, ammo and replacement weapons, what
    /// treasure sells for, and the cost of unlocking a skill or perk. Rationale for every number:
    /// design/balance/economy.md.
    /// </summary>
    /// <summary>A job the trader offers: bring items, get paid. Done once.</summary>
    [Serializable]
    public struct QuestOffer
    {
        public string Id;
        [Tooltip("Shown as the quest's name.")]
        public string Title;
        [Tooltip("One line from the trader about why they want it.")]
        public string Pitch;
        public string ItemId;
        [Min(1)] public int Count;
        [Tooltip("Gold paid. Rule of thumb: about twice what the items sell for, so a quest beats selling.")]
        [Min(0)] public int Reward;

        public QuestOffer(string id, string title, string pitch, string itemId, int count, int reward)
        {
            Id = id;
            Title = title;
            Pitch = pitch;
            ItemId = itemId;
            Count = count;
            Reward = reward;
        }

        /// <summary>The quest as the rules see it.</summary>
        public QuestDef ToDef() => new QuestDef(Id, ItemId, Count, Reward);
    }

    /// <summary>What a merchant deals in.</summary>
    public enum MerchantKind
    {
        /// <summary>Sells the items listed on the merchant.</summary>
        Wares,
        /// <summary>Buys treasure.</summary>
        Fence,
        /// <summary>Teaches the chosen class's skills and perks.</summary>
        Trainer,
        /// <summary>Gives out the quests.</summary>
        Quests,
    }

    /// <summary>One merchant between raids: who they are, what they deal in, and the item on their sign.</summary>
    [Serializable]
    public struct Merchant
    {
        public string Name;
        [Tooltip("What they are, under the name (\"Quartermaster\").")]
        public string Title;
        [Tooltip("One line they greet you with.")]
        public string Greeting;
        public MerchantKind Kind;
        [Tooltip("The item whose picture is on their card.")]
        public string SignItemId;
        [Tooltip("Wares only: the item ids they sell, from Items above. Items no merchant lists go to the first Wares merchant.")]
        public string[] ItemIds;

        public Merchant(string name, string title, string greeting, MerchantKind kind, string signItemId, params string[] itemIds)
        {
            Name = name;
            Title = title;
            Greeting = greeting;
            Kind = kind;
            SignItemId = signItemId;
            ItemIds = itemIds;
        }
    }

    [CreateAssetMenu(menuName = "Gravelight/Shop Config", fileName = "ShopConfig")]
    public sealed class ShopConfig : ScriptableObject
    {
        [Header("Items")]
        public ItemOffer[] Items =
        {
            new ItemOffer("lockpick", 30, 3),
            new ItemOffer("arrows", 25, 20),
            new ItemOffer("holy_water", 25),
            new ItemOffer("disarm_kit", 40),
            new ItemOffer("pry_bar", 35),
            new ItemOffer("reagents", 30, 3),
            new ItemOffer("ritual_candles", 30, 3),
            new ItemOffer("legendary_relic", 220),
            new ItemOffer("longsword", 80),
            new ItemOffer("daggers", 80),
            new ItemOffer("staff", 80),
            new ItemOffer("longbow", 90),
            new ItemOffer("leather_cap", 20),
            new ItemOffer("leather_jerkin", 45),
            new ItemOffer("leather_gloves", 15),
            new ItemOffer("leather_boots", 20),
            new ItemOffer("mail_coif", 50),
            new ItemOffer("mail_hauberk", 110),
            new ItemOffer("mail_gauntlets", 40),
            new ItemOffer("mail_chausses", 50),
            new ItemOffer("great_helm", 90),
            new ItemOffer("steel_cuirass", 220),
            new ItemOffer("steel_gauntlets", 70),
            new ItemOffer("steel_greaves", 100),
        };

        [Header("Merchants (in the order their cards are shown)")]
        public Merchant[] Merchants =
        {
            new Merchant("Hale", "Quartermaster", "Steel and tools. Bring them back if you can.", MerchantKind.Wares, "longsword",
                "longsword", "daggers", "staff", "longbow", "arrows", "lockpick", "pry_bar", "disarm_kit"),
            new Merchant("Sister Ilse", "Apothecary", "Water from the chapel font, and what the dead fear.", MerchantKind.Wares, "holy_water",
                "holy_water", "reagents", "ritual_candles", "legendary_relic"),
            new Merchant("Mott", "Fence", "No questions about where it came from.", MerchantKind.Fence, "golden_idol"),
            new Merchant("Old Brannoc", "Trainer", "Gold first. Then I show you.", MerchantKind.Trainer, "staff"),
            new Merchant("Captain Wendt", "The Watch", "The town has work, if you have the nerve.", MerchantKind.Quests, "cursed_relic"),
            new Merchant("Hedda", "Armourer", "It only has to hold once. Mine does.", MerchantKind.Wares, "great_helm",
                "leather_cap", "leather_jerkin", "leather_gloves", "leather_boots", "mail_coif", "mail_hauberk", "mail_gauntlets", "mail_chausses",
                "great_helm", "steel_cuirass", "steel_gauntlets", "steel_greaves"),
        };

        /// <summary>
        /// The item offers a Wares merchant sells, in their listed order; the first Wares merchant also
        /// gets every item no merchant lists.
        /// </summary>
        public List<ItemOffer> WaresOf(int merchant)
        {
            var wares = new List<ItemOffer>();
            if (Merchants == null || merchant < 0 || merchant >= Merchants.Length || Merchants[merchant].Kind != MerchantKind.Wares) return wares;
            if (Merchants[merchant].ItemIds != null)
                foreach (string id in Merchants[merchant].ItemIds)
                    if (TryGetItem(id, out ItemOffer offer)) wares.Add(offer);
            int firstWares = Array.FindIndex(Merchants, m => m.Kind == MerchantKind.Wares);
            if (merchant != firstWares || Items == null) return wares;
            foreach (ItemOffer o in Items)
            {
                if (string.IsNullOrEmpty(o.ItemId)) continue;
                bool listed = false;
                foreach (Merchant m in Merchants)
                    if (m.Kind == MerchantKind.Wares && m.ItemIds != null && Array.IndexOf(m.ItemIds, o.ItemId) >= 0) listed = true;
                if (!listed) wares.Add(o);
            }
            return wares;
        }

        [Header("Treasure the shop buys")]
        public TreasurePrice[] Treasures =
        {
            new TreasurePrice("silver_chalice", 60),
            new TreasurePrice("gold_candlestick", 75),
            new TreasurePrice("jeweled_ring", 90),
            new TreasurePrice("ruby_brooch", 110),
            new TreasurePrice("ancient_coin", 50),
            new TreasurePrice("bone_dice", 8),
            new TreasurePrice("pewter_tankard", 15),
            new TreasurePrice("bronze_bell", 30),
            new TreasurePrice("silver_goblet", 40),
            new TreasurePrice("illuminated_book", 70),
            new TreasurePrice("pearl_necklace", 95),
            new TreasurePrice("golden_idol", 140),
            new TreasurePrice("cursed_relic", 140),
        };
        [Tooltip("The fence takes armour too, for this share of what it costs new.")]
        [Range(0f, 1f)] public float ArmourSellsFor = 0.4f;
        [Tooltip("From how much gold on a treasure lies on a green, a blue, a purple and an orange tile. Below the first it is grey.")]
        public int[] WorthTiers = { 25, 55, 80, 120 };

        [Header("Quests (offered in this order, a few at a time)")]
        [Tooltip("Rewards are about twice the items' sale price (see Treasures above).")]
        public QuestOffer[] Quests =
        {
            new QuestOffer("garrison_dice", "Dice for the garrison", "The night watch lost theirs down a well.", "bone_dice", 3, 50),
            new QuestOffer("chaplain_cup", "A cup for the chaplain", "He will not say mass from a tankard.", "silver_chalice", 1, 120),
            new QuestOffer("watch_bells", "Bells for the watch", "Two, so the gates can answer each other.", "bronze_bell", 2, 120),
            new QuestOffer("collector_coins", "The collector's coins", "An old man pays well for older money.", "ancient_coin", 2, 200),
            new QuestOffer("baroness_gift", "A gift for the baroness", "Pearls smooth over a great many debts.", "pearl_necklace", 1, 190),
            new QuestOffer("the_idol", "The idol", "Do not ask who wants it. Just bring it.", "golden_idol", 1, 280),
        };
        [Tooltip("How many unfinished quests the trader shows at once.")]
        [Min(1)] public int QuestsShown = 3;

        [Header("Unlocks")]
        [Tooltip("Price of a skill not listed below.")]
        [Min(0)] public int SkillUnlockPrice = 200;
        [Tooltip("Price of a perk not listed below.")]
        [Min(0)] public int PerkUnlockPrice = 150;
        [Tooltip("Stronger skills cost more to learn (designer, 2026-11-30). Starting picks are free and not listed.")]
        public SkillPrice[] SkillPrices =
        {
            new SkillPrice(SkillId.BattleCry, 150), new SkillPrice(SkillId.Charge, 200), new SkillPrice(SkillId.WhirlwindCleave, 250),
            new SkillPrice(SkillId.SnareTrap, 150), new SkillPrice(SkillId.HuntersMark, 200), new SkillPrice(SkillId.WolfCompanion, 300),
            new SkillPrice(SkillId.Caltrops, 150), new SkillPrice(SkillId.PoisonedBlades, 200), new SkillPrice(SkillId.Shadowstep, 250),
            new SkillPrice(SkillId.FrostNova, 200), new SkillPrice(SkillId.ArcaneWard, 200), new SkillPrice(SkillId.ChainLightning, 300),
        };
        [Tooltip("Stronger perks cost more to learn. Starting picks are free and not listed.")]
        public PerkPrice[] PerkPrices =
        {
            new PerkPrice(PerkId.Bulwark, 125), new PerkPrice(PerkId.HeavyHitter, 175), new PerkPrice(PerkId.SecondWind, 200),
            new PerkPrice(PerkId.Tracker, 125), new PerkPrice(PerkId.LightStep, 150), new PerkPrice(PerkId.Scavenger, 175),
            new PerkPrice(PerkId.LightFingers, 125), new PerkPrice(PerkId.FleetFoot, 150), new PerkPrice(PerkId.EscapeArtist, 200),
            new PerkPrice(PerkId.ArcaneSight, 125), new PerkPrice(PerkId.ElementalAttunement, 200), new PerkPrice(PerkId.SpellEcho, 250),
        };

        /// <summary>What <paramref name="skill"/> costs to unlock.</summary>
        public int PriceOf(SkillId skill)
        {
            if (SkillPrices != null)
                foreach (SkillPrice p in SkillPrices)
                    if (p.Skill == skill) return p.Price;
            return SkillUnlockPrice;
        }

        /// <summary>What <paramref name="perk"/> costs to unlock.</summary>
        public int PriceOf(PerkId perk)
        {
            if (PerkPrices != null)
                foreach (PerkPrice p in PerkPrices)
                    if (p.Perk == perk) return p.Price;
            return PerkUnlockPrice;
        }

        /// <summary>The offer for an item, if the shop sells it.</summary>
        public bool TryGetItem(string itemId, out ItemOffer offer)
        {
            foreach (ItemOffer o in Items)
                if (o.ItemId == itemId)
                {
                    offer = o;
                    return true;
                }
            offer = default;
            return false;
        }

        /// <summary>What the fence gives for a piece of armour: a share of what it costs new, to the nearest 5 gold. 0 when nobody sells it.</summary>
        public int SecondHand(string itemId) =>
            TryGetItem(itemId, out ItemOffer offer) ? Mathf.Max(1, Mathf.RoundToInt(offer.Price * ArmourSellsFor / 5f) * 5) : 0;

        /// <summary>Treasure prices by item id.</summary>
        public Dictionary<string, int> TreasurePrices()
        {
            var d = new Dictionary<string, int>();
            foreach (TreasurePrice t in Treasures)
                if (!string.IsNullOrEmpty(t.ItemId)) d[t.ItemId] = t.Price;
            return d;
        }

        /// <summary>The Core offer for an item stack.</summary>
        public static ShopOffer ToOffer(ItemOffer o) => new ShopOffer(ShopKind.Item, o.ItemId, o.Price, o.Count);
    }
}
