using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Fine lines ruled on a square sheet, for pictures of what grows or breaks in straight lines: needles of frost, cracks in
    /// ice. Places are given 0..1 across and up. Where two lines cross, the stronger one shows.
    /// </summary>
    internal sealed class StrokeSheet
    {
        private readonly float[] _ink;
        private readonly int _size;
        private readonly bool _repeats;

        /// <param name="repeats">A line that leaves the sheet comes in again at the other side.</param>
        internal StrokeSheet(int size, bool repeats)
        {
            _size = size;
            _repeats = repeats;
            _ink = new float[size * size];
        }

        /// <summary>How strong the line at a place is, 0..1.</summary>
        internal float At(float u, float v) => _ink[Mathf.Clamp((int)(v * _size), 0, _size - 1) * _size + Mathf.Clamp((int)(u * _size), 0, _size - 1)];

        /// <summary>Rules a line whose half width, in dots, and strength go from the first to the second of the numbers given.</summary>
        internal void Line(Vector2 from, Vector2 to, Vector2 half, Vector2 strength)
        {
            from *= _size;
            to *= _size;
            float reach = Mathf.Max(half.x, half.y) + 1f;
            int left = Mathf.FloorToInt(Mathf.Min(from.x, to.x) - reach), right = Mathf.CeilToInt(Mathf.Max(from.x, to.x) + reach);
            int low = Mathf.FloorToInt(Mathf.Min(from.y, to.y) - reach), high = Mathf.CeilToInt(Mathf.Max(from.y, to.y) + reach);
            Vector2 way = to - from;
            for (int y = low; y <= high; y++)
                for (int x = left; x <= right; x++)
                {
                    int column = _repeats ? (x % _size + _size) % _size : x, row = _repeats ? (y % _size + _size) % _size : y;
                    if (column < 0 || column >= _size || row < 0 || row >= _size) continue;
                    var p = new Vector2(x + 0.5f, y + 0.5f) - from;
                    float share = way.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p, way) / way.sqrMagnitude) : 0f;
                    float ink = Mathf.Clamp01(Mathf.Lerp(half.x, half.y, share) + 0.5f - (p - way * share).magnitude) * Mathf.Lerp(strength.x, strength.y, share);
                    int at = row * _size + column;
                    if (ink > _ink[at]) _ink[at] = ink;
                }
        }
    }
}
