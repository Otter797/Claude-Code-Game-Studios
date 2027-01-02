using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>
    /// Things lying in a grid of cells, each a block of its own at its own spot, upright or turned on its side: a bag, a chest, a heap
    /// on the floor. Pure.
    /// <example><code>
    /// var chest = new GridStore(6, 4);
    /// GridStore.Block idol = chest.Add("golden_idol", 1, 2, 3);      // null when there is no room for it
    /// bool moved = chest.Move(idol, 3, 0, turned: true);
    /// chest.Remove(idol);
    /// </code></example>
    /// </summary>
    public sealed class GridStore
    {
        /// <summary>One thing, or some of a kind, in one place.</summary>
        public sealed class Block
        {
            internal Block(string id, int count, int wide, int high)
            {
                (Id, Count, Wide, High) = (id, Math.Max(1, count), Math.Max(1, wide), Math.Max(1, high));
            }

            /// <summary>What it is.</summary>
            public string Id { get; }
            /// <summary>How many of it.</summary>
            public int Count { get; internal set; }
            /// <summary>Its size in cells while it stands upright.</summary>
            public int Wide { get; }
            /// <summary>Its size in cells while it stands upright.</summary>
            public int High { get; }
            /// <summary>It lies on its side.</summary>
            public bool Turned { get; internal set; }
            /// <summary>Its top left cell.</summary>
            public int Column { get; internal set; }
            /// <summary>Its top left cell.</summary>
            public int Row { get; internal set; }
            /// <summary>It has been looked at; what has not been is not known yet.</summary>
            public bool Seen { get; internal set; } = true;
            /// <summary>Cells it takes across, as it lies.</summary>
            public int Across => Turned ? High : Wide;
            /// <summary>Cells it takes down, as it lies.</summary>
            public int Down => Turned ? Wide : High;
        }

        private readonly List<Block> _blocks = new List<Block>();

        /// <summary>An empty grid (anything below 1 counts as 1).</summary>
        public GridStore(int columns, int rows)
        {
            (Columns, Rows) = (Math.Max(1, columns), Math.Max(1, rows));
        }

        /// <summary>Cells across.</summary>
        public int Columns { get; }
        /// <summary>Cells down.</summary>
        public int Rows { get; }
        /// <summary>What lies in it, in the order it was put in.</summary>
        public IReadOnlyList<Block> Blocks => _blocks;
        /// <summary>Goes up with every change, so that one can tell whether there was any.</summary>
        public int Changes { get; private set; }

        /// <summary>How many of its cells are taken.</summary>
        public int CellsTaken
        {
            get
            {
                int cells = 0;
                foreach (Block b in _blocks) cells += b.Wide * b.High;
                return cells;
            }
        }

        /// <summary>The first block of <paramref name="id"/>, or null.</summary>
        public Block Find(string id) => _blocks.Find(b => b.Id == id);

        /// <summary>A block of these cells can lie with its top left there: on the grid, and over nothing but <paramref name="but"/>.</summary>
        public bool IsFree(int column, int row, int across, int down, Block but = null)
        {
            if (column < 0 || row < 0 || column + across > Columns || row + down > Rows) return false;
            foreach (Block b in _blocks)
                if (b != but && b.Column < column + across && column < b.Column + b.Across && b.Row < row + down && row < b.Row + b.Down) return false;
            return true;
        }

        /// <summary>The first place for a thing of this size, reading left to right and down: as it stands if that can be, else on its side.</summary>
        public bool FindRoom(int wide, int high, out int column, out int row, out bool turned)
        {
            (wide, high) = (Math.Max(1, wide), Math.Max(1, high));
            for (int way = 0; way < (wide == high ? 1 : 2); way++)
            {
                turned = way == 1;
                int across = turned ? high : wide, down = turned ? wide : high;
                for (row = 0; row + down <= Rows; row++)
                    for (column = 0; column + across <= Columns; column++)
                        if (IsFree(column, row, across, down)) return true;
            }
            (column, row, turned) = (-1, -1, false);
            return false;
        }

        /// <summary>Puts a thing of this size (upright) in the first place there is for it.</summary>
        /// <returns>Its block, or null when there is no room.</returns>
        public Block Add(string id, int count, int wide, int high) =>
            FindRoom(wide, high, out int column, out int row, out bool turned) ? Put(id, count, wide, high, column, row, turned) : null;

        /// <summary>Puts a thing of this size (upright) with its top left at a cell.</summary>
        /// <returns>Its block, or null when it cannot lie there.</returns>
        public Block Put(string id, int count, int wide, int high, int column, int row, bool turned)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("An id is required.", nameof(id));
            var block = new Block(id, count, wide, high) { Turned = turned, Column = column, Row = row };
            if (!IsFree(column, row, block.Across, block.Down)) return null;
            _blocks.Add(block);
            Changes++;
            return block;
        }

        /// <summary>Moves a block of this grid, and turns it if need be.</summary>
        /// <returns>False, with nothing changed, when it cannot lie there.</returns>
        public bool Move(Block block, int column, int row, bool turned)
        {
            if (block == null || !_blocks.Contains(block)) return false;
            if (!IsFree(column, row, turned ? block.High : block.Wide, turned ? block.Wide : block.High, block)) return false;
            (block.Column, block.Row, block.Turned) = (column, row, turned);
            Changes++;
            return true;
        }

        /// <summary>Takes some of a block away; with the last of it goes the block.</summary>
        /// <returns>How many were taken.</returns>
        public int Remove(Block block, int count = int.MaxValue)
        {
            if (block == null || count <= 0 || !_blocks.Contains(block)) return 0;
            int taken = Math.Min(count, block.Count);
            if (taken == block.Count) _blocks.Remove(block);
            else block.Count -= taken;
            Changes++;
            return taken;
        }

        /// <summary>More of the same in a block that lies here already: that needs no room.</summary>
        public void Join(Block block, int count)
        {
            if (block == null || count <= 0 || !_blocks.Contains(block)) return;
            block.Count += count;
            Changes++;
        }

        // Hides a thing, or brings it to light.
        internal void SetSeen(Block block, bool seen)
        {
            block.Seen = seen;
            Changes++;
        }
    }
}
