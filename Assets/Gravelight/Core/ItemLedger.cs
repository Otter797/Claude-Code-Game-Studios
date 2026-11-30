using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>Counts of items by id (stash contents, gear carried into a raid, loot found).</summary>
    public sealed class ItemLedger
    {
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();

        /// <summary>Item ids and their counts. Every listed count is above zero.</summary>
        public IReadOnlyDictionary<string, int> Counts => _counts;

        /// <summary>Total number of items of every kind.</summary>
        public int TotalCount
        {
            get
            {
                int total = 0;
                foreach (int n in _counts.Values) total += n;
                return total;
            }
        }

        /// <summary>How many of <paramref name="itemId"/> are held.</summary>
        public int Count(string itemId) => itemId != null && _counts.TryGetValue(itemId, out int n) ? n : 0;

        /// <summary>Adds items. A count of zero or less does nothing.</summary>
        public void Add(string itemId, int count = 1)
        {
            if (string.IsNullOrEmpty(itemId)) throw new ArgumentException("Item id is required.", nameof(itemId));
            if (count <= 0) return;
            _counts[itemId] = Count(itemId) + count;
        }

        /// <summary>Removes items if that many are held.</summary>
        /// <returns>False, with no change, when fewer than <paramref name="count"/> are held.</returns>
        public bool TryRemove(string itemId, int count = 1)
        {
            if (count <= 0) return true;
            int held = Count(itemId);
            if (held < count) return false;
            if (held == count) _counts.Remove(itemId);
            else _counts[itemId] = held - count;
            return true;
        }

        /// <summary>Moves everything into <paramref name="target"/>, leaving this ledger empty.</summary>
        public void TransferAllTo(ItemLedger target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (ReferenceEquals(target, this)) return;
            foreach (KeyValuePair<string, int> pair in _counts) target.Add(pair.Key, pair.Value);
            _counts.Clear();
        }

        /// <summary>Removes everything.</summary>
        public void Clear() => _counts.Clear();
    }
}
