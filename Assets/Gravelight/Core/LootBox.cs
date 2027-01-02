using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>A thing's size in cells, upright.</summary>
    public delegate void CellsOf(string itemId, out int wide, out int high);

    /// <summary>
    /// A chest, a niche, a sack or a place on the floor with things in it that are looked through one after another and taken out one by
    /// one. Coins are a thing in it like the others. Pure.
    /// <example><code>
    /// LootBox chest = LootBox.Filled("Chest", 6, 4, 24, things, config.SizeOf);
    /// while (chest.Uncover() != null) { /* one more is seen */ }
    /// </code></example>
    /// </summary>
    public sealed class LootBox
    {
        /// <summary>The id under which coins lie in a box. They go into the purse, not into the bag.</summary>
        public const string Coins = "coins";

        /// <summary>An empty box.</summary>
        public LootBox(string name, int columns, int rows)
        {
            Name = name;
            Store = new GridStore(columns, rows);
        }

        private LootBox(string name, GridStore store)
        {
            (Name, Store) = (name, store);
        }

        /// <summary>What it is called.</summary>
        public string Name { get; }
        /// <summary>What lies in it, and where.</summary>
        public GridStore Store { get; }
        /// <summary>Nothing is left in it.</summary>
        public bool IsEmpty => Store.Blocks.Count == 0;

        /// <summary>Something in it has not been looked at yet.</summary>
        public bool HasUnseen
        {
            get
            {
                foreach (GridStore.Block b in Store.Blocks)
                    if (!b.Seen) return true;
                return false;
            }
        }

        /// <summary>
        /// A box of this size with coins and things in it, none of them seen yet. They lie as a hand would stow them, the biggest
        /// first; a box too small for them is made bigger, by its shorter side first, so that it stays as square as it can.
        /// </summary>
        /// <param name="things">What is in it and how many of each; each entry is a block.</param>
        public static LootBox Filled(string name, int columns, int rows, int coins, IReadOnlyList<(string Id, int Count)> things, CellsOf sizeOf)
        {
            var all = new List<(string Id, int Count, int Wide, int High)>();
            if (coins > 0) all.Add((Coins, coins, 1, 1));
            if (things != null)
                foreach ((string id, int count) in things)
                {
                    int wide = 1, high = 1;
                    sizeOf?.Invoke(id, out wide, out high);
                    all.Add((id, count, Math.Max(1, wide), Math.Max(1, high)));
                    columns = Math.Max(columns, Math.Min(wide, high));
                }
            // The biggest first, else they block each other; those of a size in the order given (List.Sort does not keep it).
            var order = new List<int>();
            for (int i = 0; i < all.Count; i++) order.Add(i);
            order.Sort((a, b) =>
            {
                int bigger = (all[b].Wide * all[b].High).CompareTo(all[a].Wide * all[a].High);
                return bigger != 0 ? bigger : a.CompareTo(b);
            });
            while (true)
            {
                var store = new GridStore(columns, rows);
                bool fits = true;
                foreach (int i in order)
                {
                    GridStore.Block block = store.Add(all[i].Id, all[i].Count, all[i].Wide, all[i].High);
                    if (block == null) fits = false;
                    else store.SetSeen(block, false);
                }
                if (fits) return new LootBox(name, store);
                if (rows < columns) rows++;
                else columns++;
            }
        }

        /// <summary>Looks at one more of the things, from the top left down.</summary>
        /// <returns>What came to light, or null when all has been seen.</returns>
        public GridStore.Block Uncover()
        {
            GridStore.Block next = null;
            foreach (GridStore.Block b in Store.Blocks)
                if (!b.Seen && (next == null || b.Row < next.Row || b.Row == next.Row && b.Column < next.Column)) next = b;
            if (next != null) Store.SetSeen(next, true);
            return next;
        }

        /// <summary>Looks at all of it at once.</summary>
        public void UncoverAll()
        {
            while (Uncover() != null) { }
        }
    }
}
