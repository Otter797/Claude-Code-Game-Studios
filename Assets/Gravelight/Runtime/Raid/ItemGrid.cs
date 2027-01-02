using System;
using System.Collections.Generic;
using Gravelight.Core;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>
    /// An inventory grid of cells (display only). Each item is one block of its size in cells with
    /// its picture and count, packed by <see cref="GridPacker"/>. A click raises
    /// <see cref="Clicked"/>; dragging a block onto another grid (or any <see cref="MakeDropTarget"/>)
    /// raises that grid's <see cref="Received"/> with the cell it landed on; dropping it elsewhere on
    /// its own grid raises <see cref="Moved"/> (free placement: the session keeps each item's spot).
    /// While dragging, the cells it would cover light green (free) or red (taken), and R turns it on its
    /// side; R over a block that is not dragged turns it where it lies. Hovering or
    /// selecting a block shows its tooltip. A click with Shift held, or with the right button, raises
    /// <see cref="Sent"/>: all of them at once. E on a block raises <see cref="Used"/>.
    /// A grid without lines is a place for one thing alone, which fills it whatever its size.
    /// Gamepad: blocks are buttons, so navigation and Submit work through the EventSystem.
    /// <example><code>
    /// var tip = new ItemTooltip(page);
    /// var bag = new ItemGrid(page, "Bag", 72f, 742f, 9, 5, 62f, tip);     // from the page's top left corner
    /// bag.Clicked += i => Remove(i);
    /// bag.Received += (from, i, column, row, turned) => { if (from == stash) Add(i, column, row, turned); };
    /// bag.Moved += (i, column, row, turned) => Move(i, column, row, turned);
    /// bag.Show(slots);
    /// </code></example>
    /// </summary>
    public sealed class ItemGrid
    {
        // What cannot be taken: how much of its light its tile keeps, and its picture.
        private const float DimTile = 0.42f, DimIcon = 0.4f;
        private static readonly Color HintFree = new Color(0.3f, 0.85f, 0.35f, 0.32f);
        private static readonly Color HintBlocked = new Color(0.9f, 0.22f, 0.18f, 0.32f);
        private static ItemGrid _hinted;   // the grid showing a drop hint now, if any

        private sealed class BlockUi
        {
            public Button Button;
            public Image Tile, Line, Icon, CornerGround;
            public Text Letters, Count, Corner;
            public BlockHandle Handle;
        }

        private readonly RectTransform _root;
        private readonly string _prefix;
        private int _columns, _rows;
        private readonly bool _forOne;     // a place for one thing alone, which fills it
        private readonly float _cell;
        private readonly ItemTooltip _tooltip;
        private readonly List<BlockUi> _blocks = new List<BlockUi>();
        private readonly Text _overflow;
        private readonly Image _hint, _mark;
        private PackSlot[] _items = new PackSlot[0];
        private GridPacker.Placement[] _placed = new GridPacker.Placement[0];

        /// <summary>An item was clicked (index into the shown items).</summary>
        public event Action<int> Clicked;
        /// <summary>All of an item are wanted at once: a click with Shift held, or with the right button (index into the shown items).</summary>
        public event Action<int> Sent;
        /// <summary>
        /// An item from another grid (index into its shown items) was dropped here, its top left on
        /// cell (column, row), on its side or not; the cell may be off the grid or taken, the receiver decides.
        /// </summary>
        public event Action<ItemGrid, int, int, int, bool> Received;
        /// <summary>One of this grid's items (index) was dropped on this grid, its top left on cell (column, row), or turned where it lies; last, whether it lies on its side now.</summary>
        public event Action<int, int, int, bool> Moved;

        /// <summary>E, or a gamepad's upper button, was pressed on an item (index into the shown items): it is to be put on.</summary>
        public event Action<int> Used;

        /// <summary>Whether an item (index) of another grid may be dropped here, for the light while it is dragged. Null: a grid takes all that fits, a place for one thing nothing.</summary>
        public Func<ItemGrid, int, bool> Accepts { get; set; }

        /// <summary>
        /// The side of a cell on the grids that things are dragged to from here, when that is another than here: then what is taken up
        /// is seen as large as it will lie there. 0 = the same.
        /// </summary>
        public float CellElsewhere { get; set; }

        /// <summary>A place for one thing is faintly marked with this while nothing is in it.</summary>
        public Sprite Mark
        {
            set
            {
                if (_mark != null) _mark.sprite = value;
            }
        }

        /// <summary>How many things it shows.</summary>
        public int Count => _items.Length;

        /// <summary>A shown item, or an empty one.</summary>
        public PackSlot ItemAt(int index) => index >= 0 && index < _items.Length ? _items[index] : default;

        // A grid that nobody listens to only shows what is there: nothing on it can be taken up.
        private bool IsHandled => Clicked != null || Moved != null || Sent != null;

        /// <summary>The grid's root: its top left is the first cell's top left.</summary>
        public RectTransform Root => _root;
        /// <summary>Cells across and down.</summary>
        public int Columns => _columns;
        /// <summary>Cells down.</summary>
        public int Rows => _rows;
        /// <summary>How many items did not fit on the last <see cref="Show"/>.</summary>
        public int Overflow { get; private set; }

        /// <summary>
        /// Builds an empty grid on <paramref name="page"/>, the first cell's top left corner
        /// <paramref name="x"/> to the right of the page's and <paramref name="y"/> down.
        /// </summary>
        /// <param name="lines">Show its cells. A place for one thing alone has none.</param>
        public ItemGrid(RectTransform page, string prefix, float x, float y, int columns, int rows, float cell, ItemTooltip tooltip, bool lines = true)
        {
            _prefix = prefix;
            _columns = Mathf.Max(1, columns);
            _rows = Mathf.Max(1, rows);
            _cell = cell;
            _tooltip = tooltip;
            _forOne = !lines;

            // The root catches drops anywhere over the grid, even on an empty cell.
            Image root = UiKit.MakeImage(page, prefix + "Grid", lines ? Color.white : MenuKit.PlaceFill);
            root.raycastTarget = true;
            if (lines)
            {
                root.sprite = MenuArt.Cell;
                root.type = Image.Type.Tiled;
                root.pixelsPerUnitMultiplier = MenuArt.CellPixels / cell;
            }
            _root = root.rectTransform;
            MenuKit.Place(_root, x, y, _columns * cell, _rows * cell);
            Image round = MenuKit.Line(_root, MenuKit.PlaceLine);
            (round.rectTransform.offsetMin, round.rectTransform.offsetMax) = (new Vector2(-2f, -2f), new Vector2(2f, 2f));
            var drop = _root.gameObject.AddComponent<DropTarget>();
            drop.Grid = this;

            if (_forOne)
            {
                const float faint = 0.13f, edge = 5f;
                _mark = UiKit.MakeImage(_root, "Mark", new Color(1f, 1f, 1f, faint));
                _mark.preserveAspect = true;
                _mark.enabled = false;
                UiKit.Stretch(_mark.rectTransform);
                (_mark.rectTransform.offsetMin, _mark.rectTransform.offsetMax) = (Vector2.one * edge, Vector2.one * -edge);
            }

            _overflow = MenuKit.Words(page, prefix + "Overflow", "", 16, MenuKit.Quiet, x, y + _rows * cell + 2f, _columns * cell);
            _overflow.enabled = false;

            _hint = UiKit.MakeImage(_root, "DropHint", HintFree);
            _hint.gameObject.SetActive(false);
        }

        /// <summary>Makes the grid another size, its top left corner staying where it is. What it shows is laid out by the next <see cref="Show"/>.</summary>
        public void Resize(int columns, int rows)
        {
            (_columns, _rows) = (Mathf.Max(1, columns), Mathf.Max(1, rows));
            _root.sizeDelta = new Vector2(_columns * _cell, _rows * _cell);
            RectTransform under = _overflow.rectTransform;
            (under.anchoredPosition, under.sizeDelta) = (new Vector2(_root.anchoredPosition.x, _root.anchoredPosition.y - _rows * _cell - 2f), new Vector2(_columns * _cell, under.sizeDelta.y));
        }

        /// <summary>The block of shown item <paramref name="index"/> (for gamepad selection and tests); null when it is not shown.</summary>
        public Button Block(int index) => index >= 0 && index < _blocks.Count && _blocks[index].Button.gameObject.activeSelf ? _blocks[index].Button : null;

        /// <summary>The picture on item <paramref name="index"/>'s block, or null (for tests).</summary>
        public Sprite IconOf(int index) => Block(index) != null && _blocks[index].Icon.enabled ? _blocks[index].Icon.sprite : null;

        /// <summary>Item <paramref name="index"/>'s size in cells as shown (for tests); zero when not shown.</summary>
        public Vector2Int SizeOf(int index)
        {
            if (Block(index) == null) return Vector2Int.zero;
            Vector2 size = ((RectTransform)_blocks[index].Button.transform).sizeDelta + Vector2.one * (2f * Inset);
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
                widths[i] = _items[i].Turned ? _items[i].Height : _items[i].Width;
                heights[i] = _items[i].Turned ? _items[i].Width : _items[i].Height;
                wantC[i] = _items[i].HasSpot ? _items[i].Column : -1;
                wantR[i] = _items[i].HasSpot ? _items[i].Row : -1;
                if (_forOne) (widths[i], heights[i], wantC[i], wantR[i]) = (_columns, _rows, 0, 0);
            }
            if (_mark != null) _mark.enabled = n == 0 && _mark.sprite != null;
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
                Vector2 corner = _forOne ? Vector2.zero : new Vector2(p.Column, -p.Row), size = _forOne ? new Vector2(_columns, _rows) : new Vector2(p.Width, p.Height);
                UiKit.Anchor((RectTransform)b.Button.transform, new Vector2(0f, 1f), corner * _cell + new Vector2(Inset, -Inset), size * _cell - 2f * Inset * Vector2.one, new Vector2(0f, 1f));
                b.Button.interactable = item.Enabled;
                MenuKit.TileColours(item.Look, out Color light, out Color line, out _);
                float lit = item.Enabled ? 1f : DimTile;
                b.Tile.color = new Color(light.r * lit, light.g * lit, light.b * lit, 1f);
                b.Line.color = new Color(line.r * lit, line.g * lit, line.b * lit, 1f);
                b.Icon.enabled = item.Icon != null;
                b.Icon.sprite = item.Icon;
                b.Icon.color = new Color(1f, 1f, 1f, item.Enabled ? 1f : DimIcon);
                Lay(b.Icon.rectTransform, item, _forOne ? size : Upright(item));
                b.Letters.enabled = item.Icon == null;
                b.Letters.text = !string.IsNullOrEmpty(item.Name) && item.Name.Length > 1 ? item.Name.Substring(0, 2) : item.Name;
                b.Count.enabled = item.Count > 1;
                b.Count.text = item.Count.ToString();
                b.Corner.enabled = !string.IsNullOrEmpty(item.Corner);
                b.Corner.text = item.Corner;
                b.CornerGround.enabled = b.Corner.enabled;
                if (b.Corner.enabled) MenuKit.Place(b.CornerGround.rectTransform, LineWide, LineWide, b.Corner.preferredWidth + 2f * (BadgeIn - LineWide), b.Corner.fontSize + 2f * BadgeDown);
            }
            Overflow = missing;
            _overflow.enabled = missing > 0;
            _overflow.text = $"+{missing} more {(missing == 1 ? "item" : "items")} not shown: no room";
            if (_tooltip != null) _tooltip.Hide();
            _hint.transform.SetAsLastSibling();
        }

        // An item's size in cells while it stands upright.
        private static Vector2Int Upright(PackSlot item) => new Vector2Int(Mathf.Max(1, item.Width), Mathf.Max(1, item.Height));

        // A block's picture, in the middle of it: as large as the block when that stands upright, and turned with it.
        private void Lay(RectTransform picture, PackSlot item, Vector2 cells)
        {
            UiKit.Anchor(picture, new Vector2(0.5f, 0.5f), Vector2.zero, cells * _cell - 2f * (Inset + 3f) * Vector2.one, new Vector2(0.5f, 0.5f));
            picture.localRotation = item.Turned ? OnItsSide : Quaternion.identity;
        }

        // Turned to the right: what was its top is its right side.
        private static readonly Quaternion OnItsSide = Quaternion.Euler(0f, 0f, -90f);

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

        // A block is a little smaller than its cells, so that their lines stay to be seen round it.
        private const float Inset = 2f;

        private BlockUi MakeBlock(int index)
        {
            var b = new BlockUi();
            b.Button = MenuKit.PlainButton(_root, _prefix + "Slot" + index, "", 22, 0f, 0f, _cell, _cell, out b.Letters);
            b.Tile = b.Button.GetComponent<Image>();
            b.Tile.sprite = MenuArt.Tile;
            b.Line = b.Button.transform.Find("Line").GetComponent<Image>();
            ColorBlock colours = b.Button.colors;
            const float atRest = 0.8f;
            colours.normalColor = new Color(atRest, atRest, atRest, 1f);
            colours.disabledColor = colours.normalColor;    // what cannot be taken is dimmed by Show
            b.Button.colors = colours;
            b.Button.onClick.AddListener(() =>
            {
                Keyboard keys = Keyboard.current;
                if (keys != null && keys.shiftKey.isPressed && Sent != null) Sent(index);
                else Clicked?.Invoke(index);
            });
            b.Letters.color = MenuKit.Idle;
            var rt = (RectTransform)b.Button.transform;
            b.Icon = UiKit.MakeImage(rt, "Icon", Color.white);
            b.Icon.preserveAspect = true;
            b.Count = Badge(rt, "Count", 16, TextAnchor.LowerRight, MenuKit.Of(0xF3EAD3));
            b.CornerGround = UiKit.MakeImage(rt, "CornerGround", MenuKit.PlaceFill);   // gold does not stand out from leather
            b.Corner = Badge(rt, "Corner", 14, TextAnchor.UpperLeft, MenuKit.Gold);
            b.Handle = b.Button.gameObject.AddComponent<BlockHandle>();
            b.Handle.Grid = this;
            b.Handle.Index = index;
            return b;
        }

        // How far a number lies in from the sides of its block and from its top, and how wide the line round a block is, pixels.
        private const float BadgeIn = 5f, BadgeDown = 2f, LineWide = 1f;

        // A small number in a corner of a block, plain and with a dark edge, to be read at a glance on any picture.
        private static Text Badge(RectTransform block, string name, int size, TextAnchor corner, Color color)
        {
            Text badge = MenuKit.OnPicture(MenuKit.Words(block, name, "", size, color, 0f, 0f, 0f, corner));
            badge.font = UiSkin.PlainFont;
            badge.fontStyle = FontStyle.Bold;
            UiKit.Stretch(badge.rectTransform);
            badge.rectTransform.offsetMin = new Vector2(BadgeIn, BadgeDown);
            badge.rectTransform.offsetMax = new Vector2(-BadgeIn, -BadgeDown);
            return badge;
        }

        // ---------- the pieces Unity calls ----------

        /// <summary>Drag, hover and select on one block. Internal to the grid.</summary>
        internal sealed class BlockHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
            IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, ISelectHandler, IDeselectHandler
        {
            public ItemGrid Grid;
            public int Index;
            private Image _ghost;
            private Vector2 _grab;    // where on the block it was picked up, from its top left as it lies (y down)
            private bool _turned, _over, _chosen;
            private PointerEventData _drag;
            private PackSlot _what;

            private bool Draggable => Index < Grid._items.Length && Grid._items[Index].Enabled && Grid.IsHandled;
            // Its size in cells while it stands upright.
            private Vector2Int Upright => Index < Grid._items.Length ? ItemGrid.Upright(Grid._items[Index]) : Vector2Int.one;
            // The side of a cell while it is dragged.
            private float Cell => Grid.CellElsewhere > 0f ? Grid.CellElsewhere : Grid._cell;
            private int CellsWide => _turned ? Upright.y : Upright.x;
            private int CellsHigh => _turned ? Upright.x : Upright.y;
            /// <summary>It lies on its side, as it is dragged now.</summary>
            public bool Turned => _turned;
            /// <summary>What was picked up is still what this block shows: meanwhile things may have been taken from the grid in another way.</summary>
            public bool IsStillThere => Index < Grid._items.Length && Grid._items[Index].Name == _what.Name && Grid._items[Index].Column == _what.Column && Grid._items[Index].Row == _what.Row;

            private void Update()
            {
                Keyboard keys = Keyboard.current;
                Gamepad pad = Gamepad.current;
                if (_ghost == null && Grid.Used != null && Draggable
                    && (_over && keys != null && keys.eKey.wasPressedThisFrame || _chosen && pad != null && pad.buttonNorth.wasPressedThisFrame))
                {
                    Grid.Used(Index);
                    return;
                }
                if (keys == null || !keys.rKey.wasPressedThisFrame || Upright.x == Upright.y) return;
                if (_ghost != null) Turn();
                else if (_over && Draggable && Grid.Moved != null)
                {
                    Vector2Int at = Grid.CellOf(Index);
                    Grid.Moved(Index, at.x, at.y, !Grid._items[Index].Turned);
                }
            }

            private void OnDisable() => _over = _chosen = false;

            /// <summary>Turns what is being dragged, round the place where it is held.</summary>
            public void Turn()
            {
                // To the right, what was h - y from the left is y from the top; and back.
                float high = Upright.y * Cell;
                _grab = _turned ? new Vector2(_grab.y, high - _grab.x) : new Vector2(high - _grab.y, _grab.x);
                _turned = !_turned;
                if (_ghost != null) _ghost.rectTransform.localRotation = _turned ? OnItsSide : Quaternion.identity;
                if (_drag != null) OnDrag(_drag);
            }

            public void OnBeginDrag(PointerEventData e)
            {
                if (!Draggable) { e.pointerDrag = null; return; }
                Grid._tooltip?.Hide();
                var rt = (RectTransform)transform;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.pressPosition, e.pressEventCamera, out Vector2 onBlock);
                // The block's pivot is its top left: x right, y up.
                _grab = new Vector2(Mathf.Clamp(onBlock.x, 0f, rt.rect.width), Mathf.Clamp(-onBlock.y, 0f, rt.rect.height)) + new Vector2(Inset, Inset);
                _what = Grid._items[Index];
                _turned = _what.Turned;
                // From a place that it fills, it is held at the same part of it as it will have elsewhere.
                if (Grid._forOne) _grab = Vector2.Scale(_grab / Grid._root.rect.size, (Vector2)Upright * Cell);
                _drag = e;
                Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
                _ghost = UiKit.MakeImage((RectTransform)canvas.transform, "DragGhost", new Color(1f, 1f, 1f, 0.85f));
                _ghost.sprite = Grid._blocks[Index].Icon.sprite;
                _ghost.preserveAspect = true;
                // The picture hangs from where it is held, whichever way it is turned.
                Vector2 size = (Vector2)Upright * Cell, held = _turned ? new Vector2(_grab.y, size.y - _grab.x) : _grab;
                UiKit.Anchor(_ghost.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size - 2f * (Inset + 3f) * Vector2.one,
                    new Vector2(held.x / size.x, 1f - held.y / size.y));
                _ghost.rectTransform.localRotation = _turned ? OnItsSide : Quaternion.identity;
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
                if (grid == null || grid._forOne && (grid == Grid || grid.Accepts == null) || !grid.CellUnder(e, _grab, out int c, out int r))
                {
                    if (_hinted != null) _hinted.HideHint();
                    return;
                }
                bool welcome = grid == Grid || grid.Accepts == null || grid.Accepts(Grid, Index);
                if (grid._forOne) grid.ShowHint(0, 0, grid._columns, grid._rows, welcome);
                else grid.ShowHint(c, r, CellsWide, CellsHigh, welcome && grid.IsFree(c, r, CellsWide, CellsHigh, grid == Grid ? Index : -1));
            }

            public void OnEndDrag(PointerEventData e)
            {
                if (_ghost != null) Destroy(_ghost.gameObject);
                (_ghost, _drag) = (null, null);
                if (_hinted != null) _hinted.HideHint();
                if (Index < Grid._blocks.Count) Grid._blocks[Index].Icon.color = Color.white;
            }

            /// <summary>Where this block's top left would land on <paramref name="grid"/> for the pointer in <paramref name="e"/>.</summary>
            public bool Landing(ItemGrid grid, PointerEventData e, out int column, out int row) => grid.CellUnder(e, _grab, out column, out row);

            public void OnPointerEnter(PointerEventData e)
            {
                _over = true;
                if (e.dragging || Index >= Grid._items.Length) return;
                Grid._tooltip?.Show(Grid._items[Index], (RectTransform)transform);
            }

            public void OnPointerExit(PointerEventData e)
            {
                _over = false;
                Grid._tooltip?.Hide();
            }

            // The left button is the block's own; the right one moves them all.
            public void OnPointerClick(PointerEventData e)
            {
                if (e.button == PointerEventData.InputButton.Right && Draggable) Grid.Sent?.Invoke(Index);
            }

            public void OnSelect(BaseEventData e)
            {
                _chosen = true;
                if (Index < Grid._items.Length) Grid._tooltip?.Show(Grid._items[Index], (RectTransform)transform);
            }

            public void OnDeselect(BaseEventData e)
            {
                _chosen = false;
                Grid._tooltip?.Hide();
            }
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
                if (from == null || !from.IsStillThere) return;
                if (Grid == null)
                {
                    Received?.Invoke(from.Grid, from.Index);
                    return;
                }
                if (!from.Landing(Grid, e, out int c, out int r)) return;
                if (from.Grid == Grid) Grid.Moved?.Invoke(from.Index, c, r, from.Turned);
                else Grid.Received?.Invoke(from.Grid, from.Index, c, r, from.Turned);
            }
        }
    }

    /// <summary>
    /// The panel beside a hovered or selected item block: its name in the colour of its tile, what it is, what it fetches and what is
    /// said of it. One per page, shared by that page's grids; make it before them, it always shows above them.
    /// </summary>
    public sealed class ItemTooltip
    {
        private const float Width = 340f, Margin = 18f, Gap = 10f;
        private readonly RectTransform _box;
        private readonly Text _name, _kind, _priceOf, _price, _note;
        private readonly Image _rule, _rule2;

        /// <summary>Builds the (hidden) tooltip on <paramref name="page"/>.</summary>
        public ItemTooltip(RectTransform page)
        {
            _box = MenuKit.Panel(page, "Tooltip", 0f, 0f, Width, 100f);
            _box.Find("Line").GetComponent<Image>().color = MenuKit.Of(0x8A7550);
            Image shadow = _box.Find("Shadow").GetComponent<Image>();
            UiKit.Stretch(shadow.rectTransform);          // it is as large as the words need, so its shadow must follow
            const float beyond = MenuArt.ShadowReach;
            (shadow.rectTransform.offsetMin, shadow.rectTransform.offsetMax) = (new Vector2(-beyond, -beyond - 8f), new Vector2(beyond, beyond - 8f));
            Image fill = _box.Find("Fill").GetComponent<Image>();
            (fill.color, fill.raycastTarget) = (MenuKit.Of(0x0B0908, 0.985f), false);     // the pointer must not find it in the way
            const float inside = Width - 2f * Margin;
            _name = MenuKit.Heading(_box, "Name", "", 25, MenuKit.Bright, Margin, 12f, inside);
            _kind = MenuKit.Words(_box, "Kind", "", 17, MenuKit.Quiet, Margin, 44f, inside);
            _rule = MenuKit.Rule(_box, Margin, 0f, inside, MenuKit.PlaceLine);
            _priceOf = MenuKit.Words(_box, "PriceOf", "", 18, MenuKit.Body, Margin, 0f, inside);
            _price = MenuKit.Words(_box, "Price", "", 17, MenuKit.Gold, Margin, 0f, inside, TextAnchor.MiddleRight);
            _price.font = UiSkin.PlainFont;
            _rule2 = MenuKit.Rule(_box, Margin, 0f, inside, MenuKit.PlaceLine);
            _note = MenuKit.Lines(_box, "Note", "", 18, MenuKit.Body, Margin, 0f, inside, 60f);
            _box.gameObject.SetActive(false);
        }

        /// <summary>All that is said of <paramref name="item"/>, a line each (for tests).</summary>
        public static string TextFor(PackSlot item)
        {
            string text = item.Name + "\n" + KindOf(item);
            if (!string.IsNullOrEmpty(item.Price)) text += "\n" + item.PriceOf + " " + item.Price;
            string note = NoteOf(item);
            return note.Length > 0 ? text + "\n" + note : text;
        }

        private static string KindOf(PackSlot item)
        {
            string size = $"{Mathf.Max(1, item.Width)} by {Mathf.Max(1, item.Height)}";
            return string.IsNullOrEmpty(item.Kind) ? size : item.Kind + "  \u00B7  " + size;
        }

        private static string NoteOf(PackSlot item)
        {
            if (string.IsNullOrEmpty(item.Tip)) return item.Note ?? "";
            string tip = $"<color={MenuKit.Tag(MenuKit.Quiet)}>{item.Tip}</color>";
            return string.IsNullOrEmpty(item.Note) ? tip : item.Note + "\n" + tip;
        }

        /// <summary>Shows <paramref name="item"/>'s tooltip beside <paramref name="block"/>.</summary>
        public void Show(PackSlot item, RectTransform block)
        {
            MenuKit.TileColours(item.Look, out _, out _, out Color colour);
            (_name.text, _name.color, _kind.text) = (item.Name, colour, KindOf(item));
            float y = 44f + 26f + Gap;
            bool price = !string.IsNullOrEmpty(item.Price);
            _rule.enabled = _priceOf.enabled = _price.enabled = price;
            if (price)
            {
                (_priceOf.text, _price.text) = (item.PriceOf, item.Price);
                Set(_rule, y);
                Set(_priceOf, y += Gap - 2f);
                Set(_price, y);
                y += 26f + Gap - 2f;
            }
            string note = NoteOf(item);
            _rule2.enabled = _note.enabled = note.Length > 0;
            if (note.Length > 0)
            {
                _note.text = note;
                Set(_rule2, y);
                Set(_note, y += Gap);
                y += _note.preferredHeight + Gap * 0.5f;
            }
            float high = y + Gap * 0.5f;
            _box.gameObject.SetActive(true);
            _box.SetAsLastSibling();

            // Beside the block, on its right or, near the page's right edge, on its left; and never over the edge of the page.
            var page = (RectTransform)_box.parent;
            var corners = new Vector3[4];
            block.GetWorldCorners(corners);
            Vector2 left = page.InverseTransformPoint(corners[1]), right = page.InverseTransformPoint(corners[2]);
            Rect all = page.rect;
            float x = right.x + 10f + Width > all.xMax ? left.x - Width - 10f : right.x + 10f;
            float down = Mathf.Clamp(all.yMax - right.y, 10f, Mathf.Max(10f, all.height - high - 10f));
            MenuKit.Place(_box, x - all.xMin, down, Width, high);
        }

        private static void Set(Graphic part, float y) => part.rectTransform.anchoredPosition = new Vector2(Margin, -y);

        /// <summary>Hides the tooltip.</summary>
        public void Hide()
        {
            if (_box != null) _box.gameObject.SetActive(false);
        }
    }
}
