using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>
    /// Packs item blocks into an inventory grid of cells (columns x rows). Bigger items go first,
    /// each into the first free spot reading left to right, top to bottom; items of the same size
    /// keep their listed order. Pure and deterministic.
    /// <example><code>
    /// var placed = GridPacker.Pack(9, 5, widths, heights);
    /// if (!placed[i].Placed) { /* no room for item i */ }
    /// bool room = GridPacker.Fits(9, 5, widths, heights);
    /// </code></example>
    /// </summary>
    public static class GridPacker
    {
        /// <summary>Where one item's block went: its top-left cell and its size in cells.</summary>
        public struct Placement
        {
            public bool Placed;
            public int Column, Row, Width, Height;
        }

        /// <summary>
        /// Places every item. <paramref name="widths"/> and <paramref name="heights"/> are cells,
        /// one entry per item (anything below 1 counts as 1). The result is in the items' order.
        /// </summary>
        public static Placement[] Pack(int columns, int rows, int[] widths, int[] heights)
        {
            if (widths == null) throw new ArgumentNullException(nameof(widths));
            if (heights == null || heights.Length != widths.Length) throw new ArgumentException("One height per width.", nameof(heights));
            int n = widths.Length;
            var result = new Placement[n];
            var order = new int[n];
            for (int i = 0; i < n; i++)
            {
                order[i] = i;
                result[i].Width = Math.Max(1, widths[i]);
                result[i].Height = Math.Max(1, heights[i]);
            }
            // Biggest area first, then the wider, then the listed order (a stable sort).
            Array.Sort(order, (a, b) =>
            {
                int areaA = result[a].Width * result[a].Height, areaB = result[b].Width * result[b].Height;
                if (areaA != areaB) return areaB.CompareTo(areaA);
                if (result[a].Width != result[b].Width) return result[b].Width.CompareTo(result[a].Width);
                return a.CompareTo(b);
            });

            if (columns <= 0 || rows <= 0) return result;
            var used = new bool[columns, rows];
            foreach (int i in order)
            {
                int w = result[i].Width, h = result[i].Height;
                for (int r = 0; r + h <= rows && !result[i].Placed; r++)
                for (int c = 0; c + w <= columns && !result[i].Placed; c++)
                {
                    if (!Free(used, c, r, w, h)) continue;
                    for (int y = r; y < r + h; y++)
                    for (int x = c; x < c + w; x++)
                        used[x, y] = true;
                    result[i].Placed = true;
                    result[i].Column = c;
                    result[i].Row = r;
                }
            }
            return result;
        }

        /// <summary>
        /// Free placement: items with a wished spot (<paramref name="wantColumns"/>/<paramref name="wantRows"/>
        /// at 0 or more) take it first, in listed order, when it is on the grid and still free; every
        /// other item, and every wish that could not be kept, is then packed into the space left as
        /// <see cref="Pack"/> does.
        /// </summary>
        public static Placement[] Arrange(int columns, int rows, int[] widths, int[] heights, int[] wantColumns, int[] wantRows)
        {
            if (widths == null) throw new ArgumentNullException(nameof(widths));
            int n = widths.Length;
            if (heights == null || heights.Length != n) throw new ArgumentException("One height per width.", nameof(heights));
            if (wantColumns == null || wantRows == null || wantColumns.Length != n || wantRows.Length != n)
                throw new ArgumentException("One wished spot per item (-1 for none).");
            var result = new Placement[n];
            for (int i = 0; i < n; i++)
            {
                result[i].Width = Math.Max(1, widths[i]);
                result[i].Height = Math.Max(1, heights[i]);
            }
            if (columns <= 0 || rows <= 0) return result;
            var used = new bool[columns, rows];

            for (int i = 0; i < n; i++)
            {
                int c = wantColumns[i], r = wantRows[i], w = result[i].Width, h = result[i].Height;
                if (c < 0 || r < 0 || c + w > columns || r + h > rows || !Free(used, c, r, w, h)) continue;
                Take(used, ref result[i], c, r);
            }

            var order = new List<int>();
            for (int i = 0; i < n; i++) if (!result[i].Placed) order.Add(i);
            order.Sort((a, b) =>
            {
                int areaA = result[a].Width * result[a].Height, areaB = result[b].Width * result[b].Height;
                if (areaA != areaB) return areaB.CompareTo(areaA);
                if (result[a].Width != result[b].Width) return result[b].Width.CompareTo(result[a].Width);
                return a.CompareTo(b);
            });
            foreach (int i in order)
            {
                int w = result[i].Width, h = result[i].Height;
                for (int r = 0; r + h <= rows && !result[i].Placed; r++)
                for (int c = 0; c + w <= columns && !result[i].Placed; c++)
                    if (Free(used, c, r, w, h)) Take(used, ref result[i], c, r);
            }
            return result;
        }

        private static void Take(bool[,] used, ref Placement p, int c, int r)
        {
            for (int y = r; y < r + p.Height; y++)
            for (int x = c; x < c + p.Width; x++)
                used[x, y] = true;
            p.Placed = true;
            p.Column = c;
            p.Row = r;
        }

        /// <summary>True when every item finds a place.</summary>
        public static bool Fits(int columns, int rows, int[] widths, int[] heights)
        {
            foreach (Placement p in Pack(columns, rows, widths, heights))
                if (!p.Placed) return false;
            return true;
        }

        private static bool Free(bool[,] used, int c, int r, int w, int h)
        {
            for (int y = r; y < r + h; y++)
            for (int x = c; x < c + w; x++)
                if (used[x, y]) return false;
            return true;
        }
    }
}
