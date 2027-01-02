using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// A row of keys, each in a frame of its own, and beside it what it does; made by <see cref="MenuKit.Keys"/>. The same words are not
    /// quite as wide on a small screen as on a large one, so it lays itself out again whenever the screen's scale changes.
    /// </summary>
    public sealed class KeyRow : MonoBehaviour
    {
        // How high it is, and how far lie apart: a key and what it does, two keys that do the same, and what one does from the next key.
        private const float High = 30f, Close = 9f, Together = 5f, Apart = 22f;

        private readonly List<(RectTransform part, Text words, float after)> _parts = new List<(RectTransform, Text, float)>();
        private float _share, _scale;

        /// <summary>Makes the row: a key, what it does, the next key, and so on.</summary>
        internal void Build(float x, float y, TextAnchor side, string[] pairs)
        {
            var row = (RectTransform)transform;
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                bool tells = pairs[i + 1].Length > 0;
                if (pairs[i].Length > 0)
                {
                    RectTransform cap = MenuKit.Key(row, pairs[i], 0f, 0f);
                    _parts.Add((cap, cap.GetComponentInChildren<Text>(), tells ? Close : Together));
                }
                if (!tells) continue;
                Text does = MenuKit.Words(row, "Does", pairs[i + 1], 18, MenuKit.Quiet, 0f, 1.5f, 10f);
                _parts.Add((does.rectTransform, does, Apart));
            }
            _share = side == TextAnchor.MiddleRight ? 1f : side == TextAnchor.MiddleCenter ? 0.5f : 0f;
            MenuKit.Place(row, x, y, 0f, High);
            Arrange();
        }

        private void LateUpdate()
        {
            if (_parts.Count > 0 && _parts[0].words.pixelsPerUnit != _scale) Arrange();
        }

        /// <summary>Lays the parts out one after another, as wide as they are now. The row keeps its left end, its middle or its right end.</summary>
        public void Arrange()
        {
            float at = 0f, end = 0f;
            foreach ((RectTransform part, Text words, float after) in _parts)
            {
                bool cap = part != words.rectTransform;
                float wide = cap ? MenuKit.KeyWide(words) : words.preferredWidth;
                if (cap) part.sizeDelta = new Vector2(wide, part.sizeDelta.y);
                part.anchoredPosition = new Vector2(at, part.anchoredPosition.y);
                end = at + wide;
                at = end + after;
            }
            var row = (RectTransform)transform;
            row.anchoredPosition += new Vector2((_share - row.pivot.x) * (row.sizeDelta.x - end), 0f);
            row.sizeDelta = new Vector2(end, High);
            if (_parts.Count > 0) _scale = _parts[0].words.pixelsPerUnit;
        }
    }
}
