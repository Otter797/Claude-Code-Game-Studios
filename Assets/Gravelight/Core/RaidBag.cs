using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>
    /// The bag in a raid: where each carried thing lies in it. What is carried, and how many, is kept by the <see cref="RaidCarry"/>;
    /// the bag follows it (<see cref="Follow"/>) and is the way by which more comes in, for only what finds room does. Supplies of a kind
    /// lie together in one block, every treasure has its own, and coins need no room. The weapon in hand is not in the bag. Pure.
    /// <example><code>
    /// var bag = new RaidBag(carry, 9, 5, config.SizeOf, id => !IsTreasure(id), "longsword");
    /// if (bag.Take("golden_idol", 1) == 0) { /* no room for it */ }
    /// bag.PutOut(bag.Store.Blocks[0], 1);
    /// </code></example>
    /// </summary>
    public sealed class RaidBag
    {
        private readonly RaidCarry _carry;
        private readonly CellsOf _sizeOf;
        private readonly Func<string, bool> _isSupply;
        private readonly string _held;

        /// <summary>An empty bag for what <paramref name="carry"/> holds; <see cref="Follow"/> fills it.</summary>
        /// <param name="sizeOf">The size of a thing in cells.</param>
        /// <param name="isSupply">True for what lies together in one block and counts as gear, false for a treasure.</param>
        /// <param name="held">The weapon in hand: one of it is not in the bag. May be null.</param>
        public RaidBag(RaidCarry carry, int columns, int rows, CellsOf sizeOf, Func<string, bool> isSupply, string held)
        {
            _carry = carry ?? throw new ArgumentNullException(nameof(carry));
            _sizeOf = sizeOf;
            _isSupply = isSupply ?? throw new ArgumentNullException(nameof(isSupply));
            _held = held;
            Store = new GridStore(columns, rows);
        }

        /// <summary>What lies in the bag, and where.</summary>
        public GridStore Store { get; }

        /// <summary>How many things are carried that found no room in it. Only what came in some other way than through <see cref="Take"/> can be that.</summary>
        public int Left { get; private set; }

        /// <summary>
        /// Makes the bag agree with what is carried: what has been used up goes, and what is new gets a place.
        /// </summary>
        /// <param name="spotOf">Where a supply is to lie that is not in the bag yet, if that is known. May be null.</param>
        public void Follow(Func<string, (int Column, int Row, bool Turned)?> spotOf = null)
        {
            Left = 0;
            // What is used up goes first: it makes room.
            for (int i = Store.Blocks.Count - 1; i >= 0; i--)
            {
                GridStore.Block b = Store.Blocks[i];
                int carried = Carried(b.Id);
                if (_isSupply(b.Id))
                {
                    if (carried < b.Count) Store.Remove(b, b.Count - carried);
                    else Store.Join(b, carried - b.Count);
                }
                else if (Lying(b.Id) > carried) Store.Remove(b);
            }
            foreach (string id in _carry.Gear.Counts.Keys)
            {
                if (Carried(id) <= 0 || Store.Find(id) != null) continue;
                (int Column, int Row, bool Turned)? spot = spotOf?.Invoke(id);
                Size(id, out int wide, out int high);
                bool placed = spot.HasValue && Store.Put(id, Carried(id), wide, high, spot.Value.Column, spot.Value.Row, spot.Value.Turned) != null;
                if (!placed && Store.Add(id, Carried(id), wide, high) == null) Left++;
            }
            foreach (string id in _carry.LootItems.Counts.Keys)
            {
                Size(id, out int wide, out int high);
                for (int missing = _carry.LootItems.Count(id) - Lying(id); missing > 0; missing--)
                    if (Store.Add(id, 1, wide, high) == null) Left++;
            }
        }

        /// <summary>There is room for one more of it.</summary>
        public bool HasRoomFor(string id)
        {
            if (id == LootBox.Coins || _isSupply(id) && Store.Find(id) != null) return true;
            Size(id, out int wide, out int high);
            return Store.FindRoom(wide, high, out _, out _, out _);
        }

        /// <summary>Puts things into the bag wherever there is room; coins go into the purse.</summary>
        /// <returns>How many went in.</returns>
        public int Take(string id, int count)
        {
            if (count <= 0) return 0;
            if (TakeWithoutRoom(id, count)) return count;
            Size(id, out int wide, out int high);
            if (_isSupply(id))
            {
                if (Store.Add(id, count, wide, high) == null) return 0;
                _carry.Gear.Add(id, count);
                return count;
            }
            int taken = 0;
            while (taken < count && Store.Add(id, 1, wide, high) != null) taken++;
            _carry.LootItems.Add(id, taken);
            return taken;
        }

        /// <summary>Puts things into the bag at a cell. Supplies that lie in it already are joined wherever they are; of a treasure only one goes there.</summary>
        /// <returns>How many went in; 0 when they cannot lie there.</returns>
        public int TakeTo(string id, int count, int column, int row, bool turned)
        {
            if (count <= 0) return 0;
            if (TakeWithoutRoom(id, count)) return count;
            Size(id, out int wide, out int high);
            bool supply = _isSupply(id);
            if (!supply) count = 1;
            if (Store.Put(id, count, wide, high, column, row, turned) == null) return 0;
            (supply ? _carry.Gear : _carry.LootItems).Add(id, count);
            return count;
        }

        /// <summary>Takes some of a block out of the bag: it is not carried any more.</summary>
        /// <returns>How many came out.</returns>
        public int PutOut(GridStore.Block block, int count)
        {
            if (block == null || count <= 0) return 0;
            ItemLedger ledger = _isSupply(block.Id) ? _carry.Gear : _carry.LootItems;
            int gone = Store.Remove(block, Math.Min(count, ledger.Count(block.Id)));
            ledger.TryRemove(block.Id, gone);
            return gone;
        }

        // Coins, and supplies that join others of their kind.
        private bool TakeWithoutRoom(string id, int count)
        {
            if (id == LootBox.Coins)
            {
                _carry.AddLootGold(count);
                return true;
            }
            GridStore.Block there = _isSupply(id) ? Store.Find(id) : null;
            if (there == null) return false;
            Store.Join(there, count);
            _carry.Gear.Add(id, count);
            return true;
        }

        // How many of it belong in the bag.
        private int Carried(string id) => _isSupply(id) ? _carry.Gear.Count(id) - (id == _held ? 1 : 0) : _carry.LootItems.Count(id);

        private int Lying(string id)
        {
            int n = 0;
            foreach (GridStore.Block b in Store.Blocks)
                if (b.Id == id) n++;
            return n;
        }

        private void Size(string id, out int wide, out int high)
        {
            (wide, high) = (1, 1);
            _sizeOf?.Invoke(id, out wide, out high);
        }
    }
}
