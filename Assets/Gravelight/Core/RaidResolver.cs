using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>What the player owns between raids. Never touched by a death.</summary>
    public sealed class StashModel
    {
        /// <summary>Banked gold.</summary>
        public int Gold { get; private set; }
        /// <summary>Banked gear and treasure.</summary>
        public ItemLedger Items { get; } = new ItemLedger();
        /// <summary>Skills and perks bought at the shop (build step 7).</summary>
        public UnlockSet Unlocks { get; } = new UnlockSet();

        /// <summary>Adds gold. Negative amounts are ignored.</summary>
        public void AddGold(int amount)
        {
            if (amount > 0) Gold += amount;
        }

        /// <summary>Spends gold if there is enough.</summary>
        /// <returns>False, with no change, when the stash holds less than <paramref name="amount"/>.</returns>
        public bool TrySpendGold(int amount)
        {
            if (amount < 0 || Gold < amount) return false;
            Gold -= amount;
            return true;
        }
    }

    /// <summary>Everything the player has on them during a raid: all of it is at risk.</summary>
    public sealed class RaidCarry
    {
        /// <summary>Gear taken out of the stash for this raid (weapon, lockpicks).</summary>
        public ItemLedger Gear { get; } = new ItemLedger();
        /// <summary>Items found during the raid.</summary>
        public ItemLedger LootItems { get; } = new ItemLedger();
        /// <summary>Gold found during the raid.</summary>
        public int LootGold { get; private set; }
        /// <summary>True once the raid ended by extracting or dying.</summary>
        public bool IsResolved { get; internal set; }

        /// <summary>Adds found gold. Ignored for negative amounts or after the raid ended.</summary>
        public void AddLootGold(int amount)
        {
            if (amount > 0 && !IsResolved) LootGold += amount;
        }

        internal void ClearLootGold() => LootGold = 0;
    }

    /// <summary>How a raid ended and what it banked or lost.</summary>
    public readonly struct RaidSummary
    {
        /// <summary>Creates a summary.</summary>
        public RaidSummary(bool extracted, int gold, int gearItems, int lootItems)
        {
            Extracted = extracted;
            Gold = gold;
            GearItems = gearItems;
            LootItems = lootItems;
        }

        /// <summary>True = reached an exit; false = died.</summary>
        public bool Extracted { get; }
        /// <summary>Raid gold banked (extracted) or lost (died).</summary>
        public int Gold { get; }
        /// <summary>Gear items returned to the stash (extracted) or lost (died).</summary>
        public int GearItems { get; }
        /// <summary>Loot items banked (extracted) or lost (died).</summary>
        public int LootItems { get; }
    }

    /// <summary>
    /// The raid-and-escape rule from the brief: gear leaves the stash when a raid starts;
    /// extracting banks the loot and returns the gear; dying loses the raid's loot and
    /// everything carried. The stash itself is always safe.
    /// </summary>
    public static class RaidResolver
    {
        /// <summary>Takes the loadout out of the stash and starts a raid.</summary>
        /// <returns>False, with the stash unchanged, when the stash lacks any requested item.</returns>
        public static bool TryStartRaid(StashModel stash, IReadOnlyDictionary<string, int> loadout, out RaidCarry carry)
        {
            if (stash == null) throw new ArgumentNullException(nameof(stash));
            if (loadout == null) throw new ArgumentNullException(nameof(loadout));
            carry = null;

            foreach (KeyValuePair<string, int> want in loadout)
                if (want.Value > 0 && stash.Items.Count(want.Key) < want.Value) return false;

            carry = new RaidCarry();
            foreach (KeyValuePair<string, int> want in loadout)
            {
                if (want.Value <= 0) continue;
                stash.Items.TryRemove(want.Key, want.Value);
                carry.Gear.Add(want.Key, want.Value);
            }
            return true;
        }

        /// <summary>Reached an exit: bank the loot and put the surviving gear back in the stash.</summary>
        public static RaidSummary Extract(StashModel stash, RaidCarry carry)
        {
            Guard(stash, carry);
            var summary = new RaidSummary(true, carry.LootGold, carry.Gear.TotalCount, carry.LootItems.TotalCount);
            stash.AddGold(carry.LootGold);
            carry.ClearLootGold();
            carry.Gear.TransferAllTo(stash.Items);
            carry.LootItems.TransferAllTo(stash.Items);
            carry.IsResolved = true;
            return summary;
        }

        /// <summary>Died: the raid's loot and all carried gear are gone. The stash is untouched.</summary>
        public static RaidSummary Die(StashModel stash, RaidCarry carry)
        {
            Guard(stash, carry);
            var summary = new RaidSummary(false, carry.LootGold, carry.Gear.TotalCount, carry.LootItems.TotalCount);
            carry.ClearLootGold();
            carry.Gear.Clear();
            carry.LootItems.Clear();
            carry.IsResolved = true;
            return summary;
        }

        private static void Guard(StashModel stash, RaidCarry carry)
        {
            if (stash == null) throw new ArgumentNullException(nameof(stash));
            if (carry == null) throw new ArgumentNullException(nameof(carry));
            if (carry.IsResolved) throw new InvalidOperationException("This raid has already ended.");
        }
    }
}
