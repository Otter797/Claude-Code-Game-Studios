using System;
using System.Collections.Generic;

namespace Gravelight.Core
{
    /// <summary>
    /// The floor of a level in square cells, each free to walk on or not, and the way from one place on it to another round
    /// whatever stands there. Pure C# (no UnityEngine), so tests can lay out a room in a few letters. Not thread-safe: the
    /// search keeps its buffers (main thread only).
    /// <example><code>
    /// var way = new List&lt;(float x, float z)&gt;();
    /// bool there = grid.Find(fromX, fromZ, toX, toZ, way);
    /// </code></example>
    /// </summary>
    public sealed class WalkGrid
    {
        // What a step to the next cell costs, straight and aslant (10 times its length in cells).
        private const int Straight = 10, Aslant = 14;
        // How far from a place in a blocked cell a free one is looked for, in cells.
        private const int Nearby = 5;

        private readonly bool[] _free;
        private readonly int[] _cost, _from, _seen;
        private readonly bool[] _done;
        private readonly List<(int rank, int cell)> _heap = new List<(int, int)>();
        private readonly List<int> _cells = new List<int>();
        private int _search;

        /// <summary>Lays out a floor whose lowest corner is (<paramref name="minX"/>, <paramref name="minZ"/>). No cell is free yet.</summary>
        public WalkGrid(float minX, float minZ, float cell, int columns, int rows)
        {
            if (cell <= 0f) throw new ArgumentOutOfRangeException(nameof(cell));
            if (columns < 1) throw new ArgumentOutOfRangeException(nameof(columns));
            if (rows < 1) throw new ArgumentOutOfRangeException(nameof(rows));
            MinX = minX;
            MinZ = minZ;
            Cell = cell;
            Columns = columns;
            Rows = rows;
            int n = columns * rows;
            _free = new bool[n];
            _cost = new int[n];
            _from = new int[n];
            _seen = new int[n];
            _done = new bool[n];
        }

        /// <summary>The lowest corner.</summary>
        public float MinX { get; }
        /// <summary>The lowest corner.</summary>
        public float MinZ { get; }
        /// <summary>How wide a cell is, metres.</summary>
        public float Cell { get; }
        /// <summary>Cells along x.</summary>
        public int Columns { get; }
        /// <summary>Cells along z.</summary>
        public int Rows { get; }
        /// <summary>How many cells the last <see cref="Find"/> looked at (for tests and measuring).</summary>
        public int Looked { get; private set; }

        /// <summary>The middle of a column of cells.</summary>
        public float XOf(int column) => MinX + (column + 0.5f) * Cell;
        /// <summary>The middle of a row of cells.</summary>
        public float ZOf(int row) => MinZ + (row + 0.5f) * Cell;
        /// <summary>The column (x) is in; may lie off the floor.</summary>
        public int ColumnOf(float x) => (int)Math.Floor((x - MinX) / Cell);
        /// <summary>The row (z) is in; may lie off the floor.</summary>
        public int RowOf(float z) => (int)Math.Floor((z - MinZ) / Cell);

        /// <summary>True when one can stand in the middle of that cell. Off the floor one cannot.</summary>
        public bool IsFree(int column, int row) =>
            column >= 0 && row >= 0 && column < Columns && row < Rows && _free[row * Columns + column];

        /// <summary>Says whether one can stand in a cell. Off the floor nothing happens.</summary>
        public void Set(int column, int row, bool free)
        {
            if (column >= 0 && row >= 0 && column < Columns && row < Rows) _free[row * Columns + column] = free;
        }

        /// <summary>
        /// True when one can walk straight from one place to the other: every cell the line touches is free.
        /// </summary>
        /// <param name="giveFrom">Blocked cells nearer than this to the start do not count, metres: whoever leans on a table can still leave it.</param>
        /// <param name="giveTo">The same for the end.</param>
        public bool Clear(float fromX, float fromZ, float toX, float toZ, float giveFrom = 0f, float giveTo = 0f)
        {
            float dx = toX - fromX, dz = toZ - fromZ;
            float length = (float)Math.Sqrt(dx * dx + dz * dz);
            int column = ColumnOf(fromX), row = RowOf(fromZ), lastColumn = ColumnOf(toX), lastRow = RowOf(toZ);
            int stepX = Math.Sign(dx), stepZ = Math.Sign(dz);
            // How far along the line (0 to 1) the next border of a column and of a row is, and how far from border to border.
            float perX = stepX == 0 ? float.MaxValue : Cell / Math.Abs(dx), perZ = stepZ == 0 ? float.MaxValue : Cell / Math.Abs(dz);
            float nextX = stepX == 0 ? float.MaxValue : ((MinX + (column + (stepX > 0 ? 1 : 0)) * Cell) - fromX) / dx;
            float nextZ = stepZ == 0 ? float.MaxValue : ((MinZ + (row + (stepZ > 0 ? 1 : 0)) * Cell) - fromZ) / dz;
            float into = 0f;
            for (int guard = Columns + Rows + 4; guard > 0; guard--)
            {
                float outOf = Math.Min(1f, Math.Min(nextX, nextZ));
                // This cell counts unless the whole of the line in it is within reach of an end.
                if (!IsFree(column, row) && outOf * length > giveFrom && (1f - into) * length > giveTo) return false;
                if (column == lastColumn && row == lastRow) return true;
                into = outOf;
                if (Math.Abs(nextX - nextZ) < 1e-6f)
                {
                    // Exactly through a corner: both cells beside it have to be free.
                    bool near = into * length <= giveFrom || (1f - into) * length <= giveTo;
                    if (!near && (!IsFree(column + stepX, row) || !IsFree(column, row + stepZ))) return false;
                    column += stepX;
                    row += stepZ;
                    nextX += perX;
                    nextZ += perZ;
                }
                else if (nextX < nextZ)
                {
                    column += stepX;
                    nextX += perX;
                }
                else
                {
                    row += stepZ;
                    nextZ += perZ;
                }
                if (into >= 1f) return true;
            }
            return true;
        }

        /// <summary>The free cell nearest to a place, within a metre and a half or so. False when there is none.</summary>
        public bool Nearest(float x, float z, out int column, out int row)
        {
            int c = ColumnOf(x), r = RowOf(z);
            column = c;
            row = r;
            if (IsFree(c, r)) return true;
            float best = float.MaxValue;
            for (int dr = -Nearby; dr <= Nearby; dr++)
                for (int dc = -Nearby; dc <= Nearby; dc++)
                {
                    if (!IsFree(c + dc, r + dr)) continue;
                    float ox = XOf(c + dc) - x, oz = ZOf(r + dr) - z, off = ox * ox + oz * oz;
                    if (off >= best) continue;
                    best = off;
                    column = c + dc;
                    row = r + dr;
                }
            return best < float.MaxValue;
        }

        /// <summary>
        /// The way from one place to another, as the points where it turns and its end. When the end cannot be reached, or not
        /// within <paramref name="limit"/> cells looked at, the way to the place nearest to it that can.
        /// </summary>
        /// <param name="way">Filled with the points to walk to in turn, the start left out. Empty when there is no free cell to start from.</param>
        /// <returns>True when the way leads to the end (or to the free cell nearest to it, when the end is in a blocked one).</returns>
        public bool Find(float fromX, float fromZ, float toX, float toZ, List<(float x, float z)> way, int limit = 6000)
        {
            if (way == null) throw new ArgumentNullException(nameof(way));
            way.Clear();
            Looked = 0;
            if (!Nearest(fromX, fromZ, out int startColumn, out int startRow)) return false;
            bool standable = Nearest(toX, toZ, out int endColumn, out int endRow);
            bool exact = standable && IsFree(ColumnOf(toX), RowOf(toZ));

            _search++;
            _heap.Clear();
            int start = startRow * Columns + startColumn, end = endRow * Columns + endColumn;
            int best = start, bestLeft = Left(start, endColumn, endRow);
            _cost[start] = 0;
            _from[start] = -1;
            _seen[start] = _search;
            _done[start] = false;
            Push(bestLeft, start);
            bool found = false;
            while (_heap.Count > 0 && Looked < limit)
            {
                int cell = Pop();
                if (_done[cell]) continue;
                _done[cell] = true;
                Looked++;
                if (standable && cell == end)
                {
                    best = cell;
                    found = true;
                    break;
                }
                int left = Left(cell, endColumn, endRow);
                if (left < bestLeft)
                {
                    bestLeft = left;
                    best = cell;
                }
                int column = cell % Columns, row = cell / Columns;
                for (int dr = -1; dr <= 1; dr++)
                    for (int dc = -1; dc <= 1; dc++)
                    {
                        if ((dc == 0 && dr == 0) || !IsFree(column + dc, row + dr)) continue;
                        // Not aslant past the corner of something.
                        if (dc != 0 && dr != 0 && (!IsFree(column + dc, row) || !IsFree(column, row + dr))) continue;
                        int next = (row + dr) * Columns + column + dc;
                        int cost = _cost[cell] + (dc != 0 && dr != 0 ? Aslant : Straight);
                        if (_seen[next] == _search && (_done[next] || _cost[next] <= cost)) continue;
                        _seen[next] = _search;
                        _done[next] = false;
                        _cost[next] = cost;
                        _from[next] = cell;
                        Push(cost + Left(next, endColumn, endRow), next);
                    }
            }

            _cells.Clear();
            for (int cell = best; cell >= 0; cell = _from[cell]) _cells.Add(cell);
            _cells.Reverse();
            Straighten(fromX, fromZ, found && exact, toX, toZ, way);
            return found;
        }

        // Leaves out the cells between which one can walk straight.
        private void Straighten(float fromX, float fromZ, bool toEnd, float toX, float toZ, List<(float x, float z)> way)
        {
            float atX = fromX, atZ = fromZ;
            for (int i = 0; i < _cells.Count; i++)
            {
                bool last = i == _cells.Count - 1;
                float x = last && toEnd ? toX : XOf(_cells[i] % Columns), z = last && toEnd ? toZ : ZOf(_cells[i] / Columns);
                if (!last)
                {
                    int next = _cells[i + 1];
                    bool end = i + 1 == _cells.Count - 1 && toEnd;
                    float nextX = end ? toX : XOf(next % Columns), nextZ = end ? toZ : ZOf(next / Columns);
                    // From a start in a blocked cell first to the free one, then on.
                    if ((i > 0 || IsFree(ColumnOf(fromX), RowOf(fromZ))) && Clear(atX, atZ, nextX, nextZ)) continue;
                }
                way.Add((x, z));
                atX = x;
                atZ = z;
            }
        }

        // The least it can cost from a cell to the end.
        private int Left(int cell, int endColumn, int endRow)
        {
            int dc = Math.Abs(cell % Columns - endColumn), dr = Math.Abs(cell / Columns - endRow);
            return Straight * Math.Max(dc, dr) + (Aslant - Straight) * Math.Min(dc, dr);
        }

        private void Push(int rank, int cell)
        {
            _heap.Add((rank, cell));
            int i = _heap.Count - 1;
            while (i > 0)
            {
                int up = (i - 1) / 2;
                if (_heap[up].rank <= _heap[i].rank) break;
                (_heap[up], _heap[i]) = (_heap[i], _heap[up]);
                i = up;
            }
        }

        private int Pop()
        {
            int cell = _heap[0].cell, last = _heap.Count - 1;
            _heap[0] = _heap[last];
            _heap.RemoveAt(last);
            for (int i = 0; ;)
            {
                int low = i, left = 2 * i + 1, right = left + 1;
                if (left < last && _heap[left].rank < _heap[low].rank) low = left;
                if (right < last && _heap[right].rank < _heap[low].rank) low = right;
                if (low == i) return cell;
                (_heap[low], _heap[i]) = (_heap[i], _heap[low]);
                i = low;
            }
        }
    }
}
