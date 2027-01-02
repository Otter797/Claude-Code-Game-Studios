using System;
using Gravelight.Core;
using Gravelight.UI;
using UnityEngine;

namespace Gravelight.Raid
{
    /// <summary>What is worn, for a page.</summary>
    public struct WornView
    {
        /// <summary>The piece in each <see cref="ArmourPlace"/>; Name empty = nothing.</summary>
        public PackSlot[] Places;
        /// <summary>What an empty place is marked with; null for nothing.</summary>
        public Sprite[] Empty;
        /// <summary>What it costs its wearer all in all, in a line.</summary>
        public string Note;
        /// <summary>Something is worn.</summary>
        public bool Any;
    }

    /// <summary>
    /// The four places for what is worn, the same on every page (display only). Where they can be used, a piece dragged onto its place is
    /// put on, and a click on what is worn takes it off; so does dragging it to where it is to lie (the grid there asks <see cref="Is"/>).
    /// <example><code>
    /// var worn = new WornPlaces(page, "Worn", WornPlaces.Row(1601f, 188f, 47f, 4f), tip);
    /// worn.Show(session.Worn());
    /// </code></example>
    /// </summary>
    public sealed class WornPlaces
    {
        // A piece is two cells wide.
        private const int Across = 2;
        // In a place smaller than this, pixels, its picture needs all the room: how much it stops is told when it is pointed at.
        private const float RoomForWords = 80f;

        private readonly ItemGrid[] _places = new ItemGrid[Outfit.Places];
        private readonly bool _canChange, _small;

        /// <summary>A piece was dragged onto the place where it belongs: the grid it came from and its index there.</summary>
        public event Action<ItemGrid, int> PutOn;
        /// <summary>What is worn there is to be taken off.</summary>
        public event Action<ArmourPlace> TakenOff;

        /// <summary>The place for one part of the body.</summary>
        public ItemGrid Place(ArmourPlace place) => _places[(int)place];

        /// <summary>Builds the places on <paramref name="page"/>.</summary>
        /// <param name="at">Where each is, from the page's top left corner, in the order of <see cref="ArmourPlace"/>.</param>
        /// <param name="cell">The side of a cell of the grids that things are dragged to from here; 0 = nothing can be put on or taken off here.</param>
        public WornPlaces(RectTransform page, string prefix, Rect[] at, ItemTooltip tip, float cell = 0f)
        {
            _canChange = cell > 0f;
            _small = at[0].width < RoomForWords;
            for (int p = 0; p < _places.Length; p++)
            {
                var place = (ArmourPlace)p;
                float side = at[p].width / Across;
                var grid = new ItemGrid(page, prefix + place, at[p].x, at[p].y, Across, Mathf.RoundToInt(at[p].height / side), side, tip, lines: false);
                _places[p] = grid;
                if (!_canChange) continue;
                grid.CellElsewhere = cell;
                grid.Accepts = (from, i) => from.ItemAt(i).Place == place && from.ItemAt(i).CanWear;
                grid.Clicked += i => TakenOff?.Invoke(place);
                grid.Sent += i => TakenOff?.Invoke(place);
                grid.Received += (from, i, column, row, turned) => { if (from.ItemAt(i).Place == place) PutOn?.Invoke(from, i); };
            }
        }

        /// <summary>Four places of one size side by side.</summary>
        public static Rect[] Row(float x, float y, float side, float apart)
        {
            var row = new Rect[Outfit.Places];
            for (int p = 0; p < row.Length; p++) row[p] = new Rect(x + p * (side + apart), y, side, side);
            return row;
        }

        /// <summary>A grid is one of these places.</summary>
        public bool Is(ItemGrid grid, out ArmourPlace place)
        {
            int p = Array.IndexOf(_places, grid);
            place = (ArmourPlace)Mathf.Max(0, p);
            return p >= 0;
        }

        /// <summary>Shows what is worn.</summary>
        public void Show(WornView view)
        {
            for (int p = 0; p < _places.Length; p++)
            {
                _places[p].Mark = view.Empty != null ? view.Empty[p] : null;
                PackSlot worn = view.Places != null ? view.Places[p] : default;
                worn.Tip = _canChange ? "Click to take it off." : null;
                if (_small) worn.Corner = null;
                _places[p].Show(string.IsNullOrEmpty(worn.Name) ? null : new[] { worn });
            }
        }
    }
}
