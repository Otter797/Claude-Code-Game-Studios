using System;
using System.Collections.Generic;
using System.Text;

namespace Gravelight.Core
{
    /// <summary>
    /// Where the player put each item in one inventory grid (free placement): an item id's top-left
    /// cell, and whether it lies on its side there. Items with a spot keep it; the rest are packed around them by
    /// <see cref="GridPacker.Arrange"/>, and <see cref="Arrange"/> then remembers where they went, so
    /// nothing jumps about between refreshes. Spots of items not shown now are kept, so an item that
    /// comes back finds its old place if it is still free. Pure; saved as text with
    /// <see cref="Encode"/>.
    /// <example><code>
    /// var layout = ItemLayout.Decode(saved);
    /// GridPacker.Placement[] placed = layout.Arrange(9, 5, ids, widths, heights);
    /// bool moved = layout.Move(9, 5, ids, widths, heights, index, column, row, turned: true);
    /// </code></example>
    /// </summary>
    public sealed class ItemLayout
    {
        private readonly Dictionary<string, (int Column, int Row, bool Turned)> _spots = new Dictionary<string, (int, int, bool)>();

        /// <summary>How many items have a spot.</summary>
        public int Count => _spots.Count;

        /// <summary>The spot of <paramref name="itemId"/>, when it has one.</summary>
        public bool TryGet(string itemId, out int column, out int row)
        {
            column = row = -1;
            if (itemId == null || !_spots.TryGetValue(itemId, out (int Column, int Row, bool Turned) spot)) return false;
            column = spot.Column;
            row = spot.Row;
            return true;
        }

        /// <summary>True when <paramref name="itemId"/> has a spot and lies on its side there.</summary>
        public bool IsTurned(string itemId) => itemId != null && _spots.TryGetValue(itemId, out (int Column, int Row, bool Turned) spot) && spot.Turned;

        /// <summary>Puts <paramref name="itemId"/>'s spot at a cell, upright or on its side, unchecked.</summary>
        public void Set(string itemId, int column, int row, bool turned = false)
        {
            if (string.IsNullOrEmpty(itemId) || column < 0 || row < 0) return;
            _spots[itemId] = (column, row, turned);
        }

        /// <summary>Forgets every spot.</summary>
        public void Clear() => _spots.Clear();

        /// <summary>
        /// Places <paramref name="ids"/> (sizes in cells while they stand upright, one entry each): kept spots
        /// first, the rest packed around them. With <paramref name="record"/>, every placed item's spot is remembered.
        /// </summary>
        public GridPacker.Placement[] Arrange(int columns, int rows, IList<string> ids, int[] widths, int[] heights, bool record = true)
        {
            int n = ids.Count;
            var wantC = new int[n];
            var wantR = new int[n];
            var across = new int[n];
            var down = new int[n];
            for (int i = 0; i < n; i++)
            {
                if (!TryGet(ids[i], out wantC[i], out wantR[i])) wantC[i] = wantR[i] = -1;
                (across[i], down[i]) = IsTurned(ids[i]) ? (heights[i], widths[i]) : (widths[i], heights[i]);
            }
            GridPacker.Placement[] placed = GridPacker.Arrange(columns, rows, across, down, wantC, wantR);
            if (record)
                for (int i = 0; i < n; i++)
                    if (placed[i].Placed) Set(ids[i], placed[i].Column, placed[i].Row, IsTurned(ids[i]));
            return placed;
        }

        /// <summary>
        /// Moves item <paramref name="index"/> of <paramref name="ids"/> so its top left is at the cell, upright
        /// or on its side, when its whole block is on the grid and covers no other item as they are arranged now. The
        /// item need not have been placed before (an item dropped in from another grid).
        /// </summary>
        /// <returns>False, with nothing changed, when the block does not fit there.</returns>
        public bool Move(int columns, int rows, IList<string> ids, int[] widths, int[] heights, int index, int column, int row, bool turned = false)
        {
            if (index < 0 || index >= ids.Count) return false;
            int w = Math.Max(1, widths[index]), h = Math.Max(1, heights[index]);
            turned &= w != h;
            if (turned) (w, h) = (h, w);
            if (column < 0 || row < 0 || column + w > columns || row + h > rows) return false;
            GridPacker.Placement[] now = Arrange(columns, rows, ids, widths, heights, record: false);
            for (int i = 0; i < now.Length; i++)
            {
                if (i == index || !now[i].Placed) continue;
                bool apart = now[i].Column >= column + w || column >= now[i].Column + now[i].Width
                    || now[i].Row >= row + h || row >= now[i].Row + now[i].Height;
                if (!apart) return false;
            }
            Arrange(columns, rows, ids, widths, heights);   // pin everything else where it is now
            Set(ids[index], column, row, turned);
            return true;
        }

        /// <summary>True when <paramref name="itemId"/> (one of <paramref name="ids"/>) finds a place around the others' spots.</summary>
        public bool Fits(int columns, int rows, IList<string> ids, int[] widths, int[] heights, string itemId)
        {
            GridPacker.Placement[] placed = Arrange(columns, rows, ids, widths, heights, record: false);
            int at = ids.IndexOf(itemId);
            return at >= 0 && placed[at].Placed;
        }

        /// <summary>The spots as text: <c>longsword=0.0,holy_water=7.4,pry_bar=8.0.t</c> (the last lies on its side).</summary>
        public string Encode()
        {
            var sb = new StringBuilder();
            var keys = new List<string>(_spots.Keys);
            keys.Sort(string.CompareOrdinal);
            foreach (string id in keys)
            {
                if (sb.Length > 0) sb.Append(',');
                sb.Append(id).Append('=').Append(_spots[id].Column).Append('.').Append(_spots[id].Row);
                if (_spots[id].Turned) sb.Append('.').Append(OnItsSide);
            }
            return sb.ToString();
        }

        /// <summary>Reads <see cref="Encode"/>'s text; entries it cannot read are skipped.</summary>
        public static ItemLayout Decode(string text)
        {
            var layout = new ItemLayout();
            if (string.IsNullOrEmpty(text)) return layout;
            foreach (string entry in text.Split(','))
            {
                int eq = entry.IndexOf('=');
                if (eq <= 0) continue;
                string[] cell = entry.Substring(eq + 1).Split('.');
                bool turned = cell.Length == 3 && cell[2] == OnItsSide;
                if (cell.Length != 2 && !turned || !int.TryParse(cell[0], out int c) || !int.TryParse(cell[1], out int r)) continue;
                layout.Set(entry.Substring(0, eq), c, r, turned);
            }
            return layout;
        }

        private const string OnItsSide = "t";
    }
}
