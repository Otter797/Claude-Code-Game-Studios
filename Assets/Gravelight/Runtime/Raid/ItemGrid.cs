using System;
using System.Collections.Generic;
using Gravelight.Core;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>
    /// An inventory grid of cells (display only). Each item is one block of its size in cells with
    /// its picture and count, packed by <see cref="GridPacker"/>. A click raises
    /// <see cref="Clicked"/>; dragging a block onto another grid (or any <see cref="MakeDropTarget"/>)
    /// raises that grid's <see cref="Received"/> with the cell it landed on; dropping it elsewhere on
    /// its own grid raises <see cref="Moved"/> (free placement: the session keeps each item's spot).
    /// While dragging, the cells it would cover light green (free) or red (taken). Hovering or
    /// selecting a block shows its tooltip.
    /// Gamepad: blocks are buttons, so navigation and Submit work through the EventSystem.
    /// <example><code>
    /// var tip = new ItemTooltip(panel);
    /// var bag = new ItemGrid(panel, "Bag", new Vector2(-500f, 300f), 9, 5, 62f, tip);
    /// bag.Clicked += i => Remove(i);
    /// bag.Received += (from, i, column, row) => { if (from == stash) Add(i, column, row); };
    /// bag.Moved += (i, column, row) => Move(i, column, row);
    /// bag.Show(slots);
    /// </code></example>
    /// </summary>
    public sealed class ItemGrid
    {
        private static readonly Color CellColor = new Color(0.62f, 0.6f, 0.56f, 0.55f);
        private static readonly Color GearFrame = new Color(0.36f, 0.36f, 0.38f, 1f);
        private static readonly Color OffFrame = new Color(0.16f, 0.16f, 0.17f, 1f);
        private static readonly Color HintFree = new Color(0.3f, 0.85f, 0.35f, 0.32f);
        private static readonly Color HintBlocked = new Color(0.9f, 0.22f, 0.18f, 0.32f);
        private static ItemGrid _hinted;   // the grid showing a drop hint now, if any

        private sealed class BlockUi
        {
            public Button Button;
            public Image Frame, Icon;
            public Text Letters, Count, Corner;
            public BlockHandle Handle;
        }

        private readonly RectTransform _root;
        private readonly string _prefix;
        private readonly int _columns, _rows;
        private readonly float _cell;
        private readonly ItemTooltip _tooltip;
        private readonly List<BlockUi> _blocks = new List<BlockUi>();
        private readonly Text _overflow;
        private readonly Image _hint;
        private PackSlot[] _items = new PackSlot[0];
        private GridPacker.Placement[] _placed = new GridPacker.Placement[0];

        /// <summary>An item was clicked (index into the shown items).</summary>
        public event Action<int> Clicked;
        /// <summary>
        /// An item from another grid (index into its shown items) was dropped here, its top left on
        /// cell (column, row); the cell may be off the grid or taken, the receiver decides.
        /// </summary>
        public event Action<ItemGrid, int, int, int> Received;
        /// <summary>One of this grid's items (index) was dropped on this grid, its top left on cell (column, row).</summary>
        public event Action<int, int, int> Moved;

        /// <summary>The grid's root: its top left is the first cell's top left.</summary>
        public RectTransform Root => _root;
        /// <summary>Cells across and down.</summary>
        public int Columns => _columns;
        /// <summary>Cells down.</summary>
        public int Rows => _rows;
        /// <summary>How many items did not fit on the last <see cref="Show"/>.</summary>
        public int Overflow { get; private set; }

        /// <summary>
        /// Builds an empty grid under <paramref name="panel"/>; <paramref name="topLeft"/> is the first
        /// cell's top left corner, from the panel's centre.
        /// </summary>
        public ItemGrid(RectTransform panel, string prefix, Vector2 topLeft, int columns, int rows, float cell, ItemTooltip tooltip)
        {
            _prefix = prefix;
            _columns = Mathf.Max(1, columns);
            _rows = Mathf.Max(1, rows);
            _cell = cell;
            _tooltip = tooltip;

            // The root catches drops anywhere over the grid, even on an empty cell.
            Image root = UiKit.MakeImage(panel, prefix + "Grid", new Color(0f, 0f, 0f, 0.35f));
            root.raycastTarget = true;
            _root = root.rectTransform;
            UiKit.Anchor(_root, new Vector2(0.5f, 0.5f), topLeft, new Vector2(_columns * cell, _rows * cell), new Vector2(0f, 1f));
            var drop = _root.gameObject.AddComponent<DropTarget>();
            drop.Grid = this;

            for (int r = 0; r < _rows; r++)
            for (int c = 0; c < _columns; c++)
            {
                Image cellImage = UiKit.MakeImage(_root, "Cell", CellColor);
                cellImage.sprite = InventoryArt.Slot;
                UiKit.Anchor(cellImage.rectTransform, new Vector2(0f, 1f), new Vector2(c * cell, -r * cell), new Vector2(cell, cell), new Vector2(0f, 1f));
            }

            _overflow = UiKit.MakeText(panel, prefix + "Overflow", 16, TextAnchor.UpperLeft, UiSkin.Dim);
            UiKit.Anchor(_overflow.rectTransform, new Vector2(0.5f, 0.5f), topLeft + new Vector2(0f, -_rows * cell - 6f), new Vector2(_columns * cell, 24f), new Vector2(0f, 1f));
            _overflow.enabled = false;

            _hint = UiKit.MakeImage(_root, "DropHint", HintFree);
            _hint.gameObject.SetActive(false);
        }

        /// <summary>The block of shown item <paramref name="index"/> (for gamepad selection and tests); null when it is not shown.</summary>
        public Button Block(int index) => index >= 0 && index < _blocks.Count && _blocks[index].Button.gameObject.activeSelf ? _blocks[index].Button : null;

        /// <summary>The picture on item <paramref name="index"/>'s block, or null (for tests).</summary>
        public Sprite IconOf(int index) => Block(index) != null && _blocks[index].Icon.enabled ? _blocks[index].Icon.sprite : null;

        /// <summary>Item <paramref name="index"/>'s size in cells as shown (for tests); zero when not shown.</summary>
        public Vector2Int SizeOf(int index)
        {
            if (Block(index) == null) return Vector2Int.zero;
            Vector2 size = ((RectTransform)_blocks[index].Button.transform).sizeDelta + Vector2.one * 4f;
            return new Vector2Int(Mathf.RoundToInt(size.x / _cell), Mathf.RoundToInt(size.y / _cell));
        }

        /// <summary>The tooltip text item <paramref name="index"/> shows (for tests), or null.</summary>
        public string TipOf(int index) => index >= 0 && index < _items.Length ? ItemTooltip.TextFor(_items[index]) : null;

        /// <summary>Item <paramref name="index"/>'s top-left cell as shown (for tests); (-1, -1) when not shown.</summary>
        public Vector2Int CellOf(int index) =>
            index >= 0 && index < _placed.Length && _placed[index].Placed ? new Vector2Int(_placed[index].Column, _placed[index].Row) : new Vector2Int(-1, -1);

        /// <summary>
        /// Shows <paramref name="items"/>: each at its own spot when it has one that is free, the rest
        /// packed around them; what does not fit is counted under the grid.
        /// </summary>
        public void Show(PackSlot[] items)
        {
            _items = items ?? new PackSlot[0];
            int n = _items.Length;
            var widths = new int[n];
            var heights = new int[n];
            var wantC = new int[n];
            var wantR = new int[n];
            for (int i = 0; i < n; i++)
            {
                widths[i] = _items[i].Width;
                heights[i] = _items[i].Height;
                wantC[i] = _items[i].HasSpot ? _items[i].Column : -1;
                wantR[i] = _items[i].HasSpot ? _items[i].Row : -1;
            }
            GridPacker.Placement[] placed = _placed = GridPacker.Arrange(_columns, _rows, widths, heights, wantC, wantR);

            while (_blocks.Count < _items.Length) _blocks.Add(MakeBlock(_blocks.Count));
            int missing = 0;
            for (int i = 0; i < _blocks.Count; i++)
            {
                BlockUi b = _blocks[i];
                bool shown = i < _items.Length && placed[i].Placed;
                if (i < _items.Length && !placed[i].Placed) missing++;
                b.Button.gameObject.SetActive(shown);
                if (!shown) continue;
                PackSlot item = _items[i];
                GridPacker.Placement p = placed[i];
                UiKit.Anchor((RectTransform)b.Button.transform, new Vector2(0f, 1f),
                    new Vector2(p.Column * _cell + 2f, -p.Row * _cell - 2f), new Vector2(p.Width * _cell - 4f, p.Height * _cell - 4f), new Vector2(0f, 1f));
                b.Button.interactable = item.Enabled;
                Color frame = item.Frame.a > 0f ? item.Frame : GearFrame;
                b.Frame.color = item.Enabled ? frame : Color.Lerp(frame, OffFrame, 0.65f);   // a dim treasure keeps a hint of brass
                b.Icon.enabled = item.Icon != null;
                b.Icon.sprite = item.Icon;
                b.Icon.color = new Color(1f, 1f, 1f, item.Enabled ? 1f : 0.4f);
                b.Letters.enabled = item.Icon == null;
                b.Letters.text = !string.IsNullOrEmpty(item.Name) && item.Name.Length > 1 ? item.Name.Substring(0, 2) : item.Name;
                b.Count.enabled = item.Count > 1;
                b.Count.text = "x" + item.Count;
                b.Corner.enabled = !string.IsNullOrEmpty(item.Corner);
                b.Corner.text = item.Corner;
            }
            Overflow = missing;
            _overflow.enabled = missing > 0;
            _overflow.text = $"+{missing} more {(missing == 1 ? "item" : "items")} not shown: no room";
            if (_tooltip != null) _tooltip.Hide();
            _hint.transform.SetAsLastSibling();
        }

        /// <summary>
        /// True when a block of w x h cells with its top left on (column, row) lies on the grid and
        /// covers no shown item except <paramref name="ignore"/> (the one being moved, or -1).
        /// </summary>
        public bool IsFree(int column, int row, int w, int h, int ignore)
        {
            if (column < 0 || row < 0 || column + w > _columns || row + h > _rows) return false;
            for (int i = 0; i < _placed.Length; i++)
            {
                if (i == ignore || !_placed[i].Placed) continue;
                GridPacker.Placement p = _placed[i];
                if (p.Column < column + w && column < p.Column + p.Width && p.Row < row + h && row < p.Row + p.Height) return false;
            }
            return true;
        }

        // The cell under a dragged block's top left: the pointer, less where on the block it was grabbed.
        private bool CellUnder(PointerEventData e, Vector2 grab, out int column, out int row)
        {
            column = row = 0;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, e.position, e.pressEventCamera, out Vector2 local)) return false;
            // The root's pivot is its top left: x grows right, y grows up (rows go down).
            column = Mathf.RoundToInt((local.x - grab.x) / _cell);
            row = Mathf.RoundToInt((-local.y - grab.y) / _cell);
            return true;
        }

        private void ShowHint(int column, int row, int w, int h, bool free)
        {
            if (_hinted != null && _hinted != this) _hinted.HideHint();
            _hinted = this;
            int c0 = Mathf.Clamp(column, 0, _columns - 1), r0 = Mathf.Clamp(row, 0, _rows - 1);
            int c1 = Mathf.Clamp(column + w, 1, _columns), r1 = Mathf.Clamp(row + h, 1, _rows);
            _hint.gameObject.SetActive(c1 > c0 && r1 > r0);
            _hint.color = free ? HintFree : HintBlocked;
            UiKit.Anchor(_hint.rectTransform, new Vector2(0f, 1f), new Vector2(c0 * _cell, -r0 * _cell), new Vector2((c1 - c0) * _cell, (r1 - r0) * _cell), new Vector2(0f, 1f));
        }

        private void HideHint()
        {
            _hint.gameObject.SetActive(false);
            if (_hinted == this) _hinted = null;
        }

        /// <summary>
        /// Makes <paramref name="target"/> take drops from any grid: <paramref name="received"/> gets the
        /// grid the block came from and its index. The target needs a raycast-target graphic.
        /// </summary>
        public static void MakeDropTarget(RectTransform target, Action<ItemGrid, int> received)
        {
            var drop = target.gameObject.GetComponent<DropTarget>();
            if (drop == null) drop = target.gameObject.AddComponent<DropTarget>();
            drop.Received = received;
        }

        private BlockUi MakeBlock(int index)
        {
            var b = new BlockUi();
            b.Button = UiKit.MakeButton(_root, _prefix + "Slot" + index, new Vector2(0f, 1f), Vector2.zero, new Vector2(_cell, _cell), 22, out b.Letters);
            b.Frame = b.Button.GetComponent<Image>();
            b.Button.onClick.AddListener(() => Clicked?.Invoke(index));
            b.Letters.color = new Color(0.55f, 0.53f, 0.5f);
            b.Letters.fontStyle = FontStyle.Bold;
            var rt = (RectTransform)b.Button.transform;
            b.Icon = UiKit.MakeImage(rt, "Icon", Color.white);
            b.Icon.preserveAspect = true;
            UiKit.Stretch(b.Icon.rectTransform);
            b.Icon.rectTransform.offsetMin = new Vector2(3f, 3f);
            b.Icon.rectTransform.offsetMax = new Vector2(-3f, -3f);
            b.Count = UiKit.MakeText(rt, "Count", 17, TextAnchor.LowerRight, UiSkin.Ivory);
            UiKit.Stretch(b.Count.rectTransform);
            b.Count.rectTransform.offsetMin = new Vector2(4f, 3f);
            b.Count.rectTransform.offsetMax = new Vector2(-6f, -3f);
            b.Count.fontStyle = FontStyle.Bold;
            b.Count.font = UiSkin.PlainFont;           // number badges stay plain, to read at a glance
            b.Corner = UiKit.MakeText(rt, "Corner", 15, TextAnchor.UpperLeft, new Color(1f, 0.82f, 0.35f));
            b.Corner.font = UiSkin.PlainFont;
            UiKit.Stretch(b.Corner.rectTransform);
            b.Corner.rectTransform.offsetMin = new Vector2(6f, 3f);
            b.Corner.rectTransform.offsetMax = new Vector2(-4f, -3f);
            b.Corner.fontStyle = FontStyle.Bold;
            b.Handle = b.Button.gameObject.AddComponent<BlockHandle>();
            b.Handle.Grid = this;
            b.Handle.Index = index;
            return b;
        }

        // ---------- the pieces Unity calls ----------

        /// <summary>Drag, hover and select on one block. Internal to the grid.</summary>
        internal sealed class BlockHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
            IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
        {
            public ItemGrid Grid;
            public int Index;
            private Image _ghost;
            private Vector2 _grab;    // where on the block it was picked up, from its top left (y down)

            private bool Draggable => Index < Grid._items.Length && Grid._items[Index].Enabled;
            private int CellsWide => Index < Grid._placed.Length ? Grid._placed[Index].Width : 1;
            private int CellsHigh => Index < Grid._placed.Length ? Grid._placed[Index].Height : 1;

            public void OnBeginDrag(PointerEventData e)
            {
                if (!Draggable) { e.pointerDrag = null; return; }
                Grid._tooltip?.Hide();
                var rt = (RectTransform)transform;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.pressPosition, e.pressEventCamera, out Vector2 onBlock);
                // The block's pivot is its top left: x right, y up.
                _grab = new Vector2(Mathf.Clamp(onBlock.x, 0f, rt.rect.width), Mathf.Clamp(-onBlock.y, 0f, rt.rect.height)) + new Vector2(2f, 2f);
                Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
                _ghost = UiKit.MakeImage((RectTransform)canvas.transform, "DragGhost", new Color(1f, 1f, 1f, 0.85f));
                _ghost.sprite = Grid._blocks[Index].Icon.sprite;
                _ghost.preserveAspect = true;
                Vector2 size = rt.rect.size;
                UiKit.Anchor(_ghost.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size,
                    new Vector2((_grab.x - 2f) / Mathf.Max(1f, size.x), 1f - (_grab.y - 2f) / Mathf.Max(1f, size.y)));
                if (_ghost.sprite == null) _ghost.color = new Color(0.8f, 0.7f, 0.4f, 0.5f);
                Grid._blocks[Index].Icon.color = new Color(1f, 1f, 1f, 0.3f);
                OnDrag(e);
            }

            public void OnDrag(PointerEventData e)
            {
                if (_ghost == null) return;
                var canvas = (RectTransform)_ghost.transform.parent;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, e.position, e.pressEventCamera, out Vector2 local))
                    _ghost.rectTransform.anchoredPosition = local;

                // Light the cells the block would cover on the grid under the pointer: green free, red taken.
                GameObject over = e.pointerCurrentRaycast.gameObject;
                DropTarget target = over != null ? over.GetComponentInParent<DropTarget>() : null;
                ItemGrid grid = target != null ? target.Grid : null;
                if (grid == null || !grid.CellUnder(e, _grab, out int c, out int r))
                {
                    if (_hinted != null) _hinted.HideHint();
                    return;
                }
                grid.ShowHint(c, r, CellsWide, CellsHigh, grid.IsFree(c, r, CellsWide, CellsHigh, grid == Grid ? Index : -1));
            }

            public void OnEndDrag(PointerEventData e)
            {
                if (_ghost != null) Destroy(_ghost.gameObject);
                _ghost = null;
                if (_hinted != null) _hinted.HideHint();
                if (Index < Grid._blocks.Count) Grid._blocks[Index].Icon.color = Color.white;
            }

            /// <summary>Where this block's top left would land on <paramref name="grid"/> for the pointer in <paramref name="e"/>.</summary>
            public bool Landing(ItemGrid grid, PointerEventData e, out int column, out int row) => grid.CellUnder(e, _grab, out column, out row);

            public void OnPointerEnter(PointerEventData e)
            {
                if (e.dragging || Index >= Grid._items.Length) return;
                Grid._tooltip?.Show(Grid._items[Index], (RectTransform)transform);
            }

            public void OnPointerExit(PointerEventData e) => Grid._tooltip?.Hide();

            public void OnSelect(BaseEventData e)
            {
                if (Index < Grid._items.Length) Grid._tooltip?.Show(Grid._items[Index], (RectTransform)transform);
            }

            public void OnDeselect(BaseEventData e) => Grid._tooltip?.Hide();
        }

        /// <summary>Takes drops of grid blocks. Internal to the grid.</summary>
        internal sealed class DropTarget : MonoBehaviour, IDropHandler
        {
            /// <summary>The grid this is the root of; null for a plain drop board.</summary>
            public ItemGrid Grid;
            public Action<ItemGrid, int> Received;

            public void OnDrop(PointerEventData e)
            {
                if (e.pointerDrag == null) return;
                BlockHandle from = e.pointerDrag.GetComponent<BlockHandle>();
                if (from == null) return;
                if (Grid == null)
                {
                    Received?.Invoke(from.Grid, from.Index);
                    return;
                }
                if (!from.Landing(Grid, e, out int c, out int r)) return;
                if (from.Grid == Grid) Grid.Moved?.Invoke(from.Index, c, r);
                else Grid.Received?.Invoke(from.Grid, from.Index, c, r);
            }
        }
    }

    /// <summary>
    /// The panel beside a hovered or selected item block: its name, size, count and notes. One per
    /// screen, shared by that screen's grids.
    /// </summary>
    public sealed class ItemTooltip
    {
        private const float Width = 340f;
        private readonly RectTransform _box;
        private readonly Text _text;

        /// <summary>Builds the (hidden) tooltip on <paramref name="panel"/>.</summary>
        public ItemTooltip(RectTransform panel)
        {
            Image box = UiSkin.Apply(UiKit.MakeImage(panel, "Tooltip", Color.white), UiSkin.Panel);
            _box = box.rectTransform;
            _text = UiKit.MakeText(_box, "Text", 18, TextAnchor.UpperLeft, UiSkin.Ivory);
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Stretch(_text.rectTransform);
            _text.rectTransform.offsetMin = new Vector2(22f, 18f);
            _text.rectTransform.offsetMax = new Vector2(-22f, -18f);
            _box.gameObject.SetActive(false);
        }

        /// <summary>The text shown for <paramref name="item"/>.</summary>
        public static string TextFor(PackSlot item)
        {
            int w = Mathf.Max(1, item.Width), h = Mathf.Max(1, item.Height);
            string text = $"<size=22><b>{item.Name}</b></size>\n<color=#A89E88>{w} x {h}{(item.Count > 1 ? $"  ·  {item.Count} of them" : "")}</color>";
            if (!string.IsNullOrEmpty(item.Note)) text += "\n" + item.Note;
            if (!string.IsNullOrEmpty(item.Tip)) text += "\n<color=#A89E88>" + item.Tip + "</color>";
            return text;
        }

        /// <summary>Shows <paramref name="item"/>'s tooltip beside <paramref name="block"/>.</summary>
        public void Show(PackSlot item, RectTransform block)
        {
            _text.text = TextFor(item);
            _box.gameObject.SetActive(true);
            _box.SetAsLastSibling();
            _box.sizeDelta = new Vector2(Width, 200f);       // the width the text wraps at, before measuring
            float height = _text.preferredHeight + 40f;
            var parent = (RectTransform)_box.parent;
            // The block's right edge, in the panel's space; flip to its left near the screen's right.
            Vector3[] corners = new Vector3[4];
            block.GetWorldCorners(corners);
            Vector2 topRight = parent.InverseTransformPoint(corners[2]);
            Vector2 topLeft = parent.InverseTransformPoint(corners[1]);
            bool left = topRight.x + Width + 12f > parent.rect.xMax;
            float x = left ? topLeft.x - Width - 8f : topRight.x + 8f;
            float y = Mathf.Max(topRight.y, parent.rect.yMin + height + 10f);
            _box.anchorMin = _box.anchorMax = new Vector2(0.5f, 0.5f);
            _box.pivot = new Vector2(0f, 1f);
            _box.anchoredPosition = new Vector2(x, y);
            _box.sizeDelta = new Vector2(Width, height);
        }

        /// <summary>Hides the tooltip.</summary>
        public void Hide()
        {
            if (_box != null) _box.gameObject.SetActive(false);
        }
    }
}
