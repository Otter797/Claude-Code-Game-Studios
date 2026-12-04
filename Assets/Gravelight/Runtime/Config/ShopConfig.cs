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
        };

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
        };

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
