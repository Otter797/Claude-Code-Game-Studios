using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>Loot that needs no lock, tool or class: barrels to search and treasure lying in the open.</summary>
    public sealed partial class RaidSession
    {
        // Serialized: the maps are built in the editor and saved as scenes.
        [SerializeField] private LootBarrel[] _barrels = new LootBarrel[0];
        [SerializeField] private TreasurePickup[] _pickups = new TreasurePickup[0];

        /// <summary>The searchable barrels on this map.</summary>
        public IReadOnlyList<LootBarrel> Barrels => _barrels;
        /// <summary>The loose treasure spots on this map (some are bare each raid).</summary>
        public IReadOnlyList<TreasurePickup> Pickups => _pickups;

        /// <summary>Hands over the map's barrels and loose treasure.</summary>
        public void SetFreeLoot(LootBarrel[] barrels, TreasurePickup[] pickups)
        {
            _barrels = barrels ?? new LootBarrel[0];
            _pickups = pickups ?? new TreasurePickup[0];
        }

        // Called at the start of a raid, after the rest is randomized, from the same seed.
        private void RollFreeLoot()
        {
            var rng = new System.Random(LastSeed ^ 0x2F6E2B1);
            foreach (LootBarrel barrel in _barrels)
                if (barrel != null)
                    barrel.SetContents(BarrelLoot.Gold(rng.NextDouble(), rng.NextDouble(), _config.BarrelEmptyChance, _config.BarrelGold.x, _config.BarrelGold.y));

            int want = _config.ActiveLooseTreasures;
            bool[] keep = want > 0 && want < _pickups.Length ? RaidRandomizer.PickSubset(rng, _pickups.Length, want) : null;
            for (int i = 0; i < _pickups.Length; i++)
                if (_pickups[i] != null) _pickups[i].SetPresent(keep == null || keep[i]);
        }

        /// <summary>Searches a barrel (also used by tests): its few coins go into what the player carries.</summary>
        public bool TrySearchBarrel(LootBarrel barrel)
        {
            if (CurrentPhase != Phase.Raid || barrel == null || barrel.IsSearched) return false;
            int gold = barrel.Search();
            Carry.AddLootGold(gold);
            if (gold > 0) Taken?.Invoke(LootBox.Coins);
            Toast(gold > 0 ? $"You find {gold} gold in the barrel." : "Nothing but stale water.");
            return true;
        }

        /// <summary>Takes a loose treasure item, if the bag has room for it (also used by tests).</summary>
        public bool TryTakeTreasure(TreasurePickup pickup)
        {
            if (CurrentPhase != Phase.Raid || pickup == null) return false;
            if (NoRoomFor(pickup.ItemId) is string why)
            {
                Toast($"{pickup.DisplayName}: {why}");
                return false;
            }
            if (!pickup.Take()) return false;
            Bag.Take(pickup.ItemId, 1);
            Taken?.Invoke(pickup.ItemId);
            Toast($"Taken: {pickup.DisplayName}.");
            return true;
        }

        private void ConsiderFreeLoot(Transform eyes, ref Component best, ref float bestAngle)
        {
            for (int i = 0; i < _barrels.Length; i++)
                if (_barrels[i] != null && !_barrels[i].IsSearched) Consider(_barrels[i], _barrels[i].InteractPoint, eyes, ref best, ref bestAngle);
            for (int i = 0; i < _pickups.Length; i++)
            {
                TreasurePickup p = _pickups[i];
                if (p != null && !p.IsTaken && p.gameObject.activeInHierarchy) Consider(p, p.InteractPoint, eyes, ref best, ref bestAngle);
            }
        }
    }
}
