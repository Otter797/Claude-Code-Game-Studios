using System;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>The main menu's four screens, in tab order.</summary>
    public enum HubTab { Lobby, Stash, Character, Trader }

    /// <summary>
    /// The strip of tabs along the top of the main menu, with the stash's gold (display only):
    /// it raises a click and the raid session changes the screen.
    /// </summary>
    public sealed class HubBar
    {
        private static readonly Color Active = new Color(0.72f, 0.55f, 0.18f, 1f);
        private static readonly Color Idle = new Color(0.14f, 0.14f, 0.17f, 1f);
        private static readonly string[] Names = { "LOBBY", "STASH", "CHARACTER", "TRADER" };

        private readonly RectTransform _root;
        private readonly Button[] _tabs = new Button[Names.Length];
        private readonly Text _gold;

        /// <summary>A tab was clicked.</summary>
        public event Action<HubTab> TabClicked;

        /// <summary>Builds the bar along the top of <paramref name="parent"/> (hidden).</summary>
        public HubBar(RectTransform parent)
        {
            Image strip = UiSkin.Apply(UiKit.MakeImage(parent, "HubBar", Color.white), UiSkin.Panel);
            _root = strip.rectTransform;
            _root.anchorMin = new Vector2(0f, 1f);
            _root.anchorMax = new Vector2(1f, 1f);
            _root.pivot = new Vector2(0.5f, 1f);
            _root.sizeDelta = new Vector2(24f, 76f);      // a little wider than the screen: the band's ends are off it
            _root.anchoredPosition = new Vector2(0f, 10f);
            strip.raycastTarget = true;

            var c = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < Names.Length; i++)
            {
                var tab = (HubTab)i;
                _tabs[i] = UiKit.MakeButton(_root, "Tab" + Names[i], c, new Vector2(-390f + 260f * i, -4f), new Vector2(244f, 46f), 24, out Text label);
                label.text = Names[i];
                label.fontStyle = FontStyle.Bold;
                _tabs[i].onClick.AddListener(() => TabClicked?.Invoke(tab));
            }
            _gold = UiKit.MakeText(_root, "Gold", 24, TextAnchor.MiddleRight, UiSkin.Ivory);
            UiKit.Anchor(_gold.rectTransform, new Vector2(1f, 0.5f), new Vector2(-44f, -4f), new Vector2(340f, 40f), new Vector2(1f, 0.5f));
            Text keys = UiKit.MakeText(_root, "Keys", 16, TextAnchor.MiddleLeft, UiSkin.Dim);
            keys.text = "[Tab] next screen";
            UiKit.Anchor(keys.rectTransform, new Vector2(0f, 0.5f), new Vector2(44f, -4f), new Vector2(300f, 40f), new Vector2(0f, 0.5f));
            _root.gameObject.SetActive(false);
        }

        /// <summary>The button of <paramref name="tab"/> (for gamepad selection and tests).</summary>
        public Button Tab(HubTab tab) => _tabs[(int)tab];

        /// <summary>Shows the bar with <paramref name="tab"/> lit, or hides it.</summary>
        public void Show(bool visible, HubTab tab, int gold)
        {
            _root.gameObject.SetActive(visible);
            if (!visible) return;
            _root.SetAsLastSibling();
            for (int i = 0; i < _tabs.Length; i++) _tabs[i].GetComponent<Image>().color = i == (int)tab ? Active : Idle;
            _gold.text = $"<color=#FFD15A>{gold}</color> gold";
        }
    }

    /// <summary>Everything the lobby shows.</summary>
    public struct LobbyView
    {
        public ChoiceView[] Maps;
        /// <summary>A line under the bag (what is missing, or the warning).</summary>
        public string Summary;
        public bool CanStart;
        /// <summary>The class going, its weapon's name, and its skills and perks in one line.</summary>
        public string ClassName, WeaponName, Kit;
        /// <summary>What is in the bag, as blocks.</summary>
        public PackSlot[] Bag;
        /// <summary>The turning weapon (null = the weapon's photo instead).</summary>
        public Texture Showcase;
        /// <summary>Shown when there is no showcase.</summary>
        public Sprite WeaponPhoto;
    }

    /// <summary>
    /// The lobby (display only): where to raid on the left, the class and its weapon turning in the
    /// middle, the bag on the right above a big start button.
    /// </summary>
    public sealed class LobbyScreen
    {
        private const int MaxMaps = 4;
        private const float MapCard = 118f;
        private static readonly Color SelectedColor = new Color(0.72f, 0.55f, 0.18f, 1f);
        private static readonly Color AvailableColor = new Color(0.17f, 0.17f, 0.21f, 1f);
        private static readonly Color UnavailableColor = new Color(0.09f, 0.09f, 0.11f, 1f);
        private static readonly Color StartColor = new Color(0.82f, 0.6f, 0.2f, 1f);
        private static readonly Vector2 MapBoard = new Vector2(-710f, 16f), MapBoardSize = new Vector2(460f, 692f);
        private static readonly Vector2 HeroBoard = new Vector2(-95f, 16f), HeroBoardSize = new Vector2(710f, 692f);
        private static readonly Vector2 BagBoard = new Vector2(600f, 16f), BagBoardSize = new Vector2(620f, 692f);
        private const float BoardTop = 362f;

        private readonly RectTransform _panel;
        private readonly Button[] _maps = new Button[MaxMaps];
        private readonly Text[] _mapLabels = new Text[MaxMaps];
        private readonly Text _summary, _className, _weaponName, _kit;
        private readonly RawImage _showcase;
        private readonly Image _photo;
        private readonly ItemGrid _bag;
        private readonly Button _start;
        private readonly Text _startLabel;

        /// <summary>A map was clicked (index into the config's map list).</summary>
        public event Action<int> MapClicked;
        /// <summary>Start the raid.</summary>
        public event Action StartClicked;
        /// <summary>Reset the stash.</summary>
        public event Action ResetClicked;

        /// <summary>The start button (selected first for gamepad navigation).</summary>
        public Button StartButton => _start;
        /// <summary>The screen's root.</summary>
        public RectTransform Panel => _panel;
        /// <summary>The bag on show (for tests).</summary>
        public ItemGrid Bag => _bag;
        /// <summary>The picture in the middle (for tests): the showcase texture when it is showing.</summary>
        public RawImage Showcase => _showcase;

        /// <summary>Builds the lobby inside <paramref name="parent"/> (hidden); the bag's size in cells.</summary>
        public LobbyScreen(RectTransform parent, int bagColumns, int bagRows)
        {
            _panel = HubLayout.Panel(parent, "LobbyPanel");
            var c = new Vector2(0.5f, 0.5f);
            HubLayout.Title(_panel, "LOBBY");
            var tip = new ItemTooltip(_panel);

            // Left: where to raid.
            HubLayout.Board(_panel, "MapBoard", MapBoard, MapBoardSize);
            HubLayout.Header(_panel, "WHERE TO RAID", BoardTop - 32f, MapBoard.x, MapBoardSize.x - 40f);
            for (int i = 0; i < MaxMaps; i++)
            {
                int index = i;
                _maps[i] = UiKit.MakeButton(_panel, "Map" + i, c, new Vector2(MapBoard.x, 260f - (MapCard + 12f) * i), new Vector2(MapBoardSize.x - 60f, MapCard), 28, out _mapLabels[i]);
                _maps[i].onClick.AddListener(() => MapClicked?.Invoke(index));
            }
            Button reset = UiKit.MakeButton(_panel, "Reset", c, new Vector2(MapBoard.x, MapBoard.y - MapBoardSize.y * 0.5f + 46f), new Vector2(MapBoardSize.x - 80f, 40f), 16, out Text resetLabel);
            reset.GetComponent<Image>().color = AvailableColor;
            resetLabel.text = "Reset the stash to the starter kit";
            reset.onClick.AddListener(() => ResetClicked?.Invoke());

            // Middle: who is going, their weapon turning.
            HubLayout.Board(_panel, "HeroBoard", HeroBoard, HeroBoardSize);
            _className = UiKit.MakeText(_panel, "ClassName", 40, TextAnchor.MiddleCenter, UiSkin.Ivory);
            UiKit.Anchor(_className.rectTransform, c, new Vector2(HeroBoard.x, BoardTop - 40f), new Vector2(HeroBoardSize.x - 60f, 50f), c);
            UiSkin.Rule(_panel, new Vector2(HeroBoard.x, BoardTop - 72f), 380f);
            Image frame = UiKit.MakeImage(_panel, "ShowcaseFrame", new Color(0f, 0f, 0f, 0.5f));
            UiKit.Anchor(frame.rectTransform, c, new Vector2(HeroBoard.x, 12f), new Vector2(LobbyShowcase.TextureWidth * 0.68f + 12f, LobbyShowcase.TextureHeight * 0.68f + 12f), c);
            _showcase = new GameObject("Showcase", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            _showcase.transform.SetParent(_panel, false);
            _showcase.raycastTarget = false;
            UiKit.Anchor(_showcase.rectTransform, c, new Vector2(HeroBoard.x, 12f), new Vector2(LobbyShowcase.TextureWidth * 0.68f, LobbyShowcase.TextureHeight * 0.68f), c);
            _photo = UiKit.MakeImage(_panel, "WeaponPhoto", Color.white);
            _photo.preserveAspect = true;
            UiKit.Anchor(_photo.rectTransform, c, new Vector2(HeroBoard.x, 12f), new Vector2(440f, 440f), c);
            _weaponName = UiKit.MakeText(_panel, "WeaponName", 24, TextAnchor.MiddleCenter, UiSkin.Brass);
            UiKit.Anchor(_weaponName.rectTransform, c, new Vector2(HeroBoard.x, -272f), new Vector2(HeroBoardSize.x - 60f, 32f), c);
            _kit = UiKit.MakeText(_panel, "Kit", 18, TextAnchor.MiddleCenter, UiSkin.Dim);
            _kit.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Anchor(_kit.rectTransform, c, new Vector2(HeroBoard.x, -306f), new Vector2(HeroBoardSize.x - 60f, 30f), c);

            // Right: the bag, and the way in.
            HubLayout.Board(_panel, "BagBoard", BagBoard, BagBoardSize);
            HubLayout.Header(_panel, "YOUR BAG", BoardTop - 32f, BagBoard.x, BagBoardSize.x - 40f);
            const float cell = 60f;
            _bag = new ItemGrid(_panel, "LobbyBag", new Vector2(BagBoard.x - bagColumns * cell * 0.5f, 300f), bagColumns, bagRows, cell, tip);
            _summary = UiKit.MakeText(_panel, "Summary", 18, TextAnchor.UpperCenter, UiSkin.Ivory);
            _summary.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Anchor(_summary.rectTransform, c, new Vector2(BagBoard.x, 300f - bagRows * cell - 34f), new Vector2(BagBoardSize.x - 60f, 90f), new Vector2(0.5f, 1f));
            _start = UiKit.MakeButton(_panel, "Start", c, new Vector2(BagBoard.x, -248f), new Vector2(BagBoardSize.x - 60f, 116f), 40, out _startLabel);
            _startLabel.fontStyle = FontStyle.Bold;
            _start.onClick.AddListener(() => StartClicked?.Invoke());
            HubLayout.Keys(_panel, "Click a map to travel there  ·  Keys: Enter start, Tab next screen, N reset, Esc settings");
            _panel.gameObject.SetActive(false);
        }

        /// <summary>Updates every label, picture and colour.</summary>
        public void Show(LobbyView v)
        {
            int count = v.Maps != null ? Mathf.Min(v.Maps.Length, MaxMaps) : 0;
            for (int i = 0; i < MaxMaps; i++)
            {
                bool shown = i < count;
                _maps[i].gameObject.SetActive(shown);
                if (!shown) continue;
                ChoiceView map = v.Maps[i];
                _maps[i].interactable = map.Available || map.Selected;
                _maps[i].GetComponent<Image>().color = map.Selected ? SelectedColor : map.Available ? AvailableColor : UnavailableColor;
                string colour = map.Available || map.Selected ? "#FFFFFF" : "#777777";
                _mapLabels[i].text = $"<color={colour}><b>{map.Title}</b>\n<size=18>{map.Detail}</size></color>";
            }
            _className.text = v.ClassName;
            _weaponName.text = v.WeaponName;
            _kit.text = v.Kit;
            _showcase.texture = v.Showcase;
            _showcase.enabled = v.Showcase != null;
            _photo.sprite = v.WeaponPhoto;
            _photo.enabled = v.Showcase == null && v.WeaponPhoto != null;
            _bag.Show(v.Bag);
            _summary.text = v.Summary;
            _start.interactable = v.CanStart;
            _start.GetComponent<Image>().color = v.CanStart ? StartColor : UnavailableColor;
            _startLabel.text = v.CanStart ? "START THE RAID" : "<size=26><color=#D23A2A>No weapon in the stash</color></size>";
        }
    }

    /// <summary>One item square on the stash screen.</summary>
    public struct PackSlot
    {
        public Sprite Icon;
        public string Name;
        public int Count;
        /// <summary>A small line under the name (why it cannot be packed, or how many are packed).</summary>
        public string Note;
        public bool Enabled;
        /// <summary>Cells the item's block takes in a grid, across and down (below 1 counts as 1).</summary>
        public int Width, Height;
        /// <summary>A quiet last line in the tooltip (what clicking or dragging does).</summary>
        public string Tip;
        /// <summary>The block's frame colour (alpha 0 = plain steel): brass for treasure.</summary>
        public Color Frame;
        /// <summary>A small label in the block's top left corner (a price); null for none.</summary>
        public string Corner;
        /// <summary>Free placement: when set, the block's top left goes on cell (Column, Row) if it is free.</summary>
        public bool HasSpot;
        public int Column, Row;
    }

    /// <summary>Everything the stash screen shows.</summary>
    public struct PackView
    {
        public PackSlot[] Stash;
        public PackSlot[] Bringing;
        public string BringingHeader;
        public string StashHeader;
        /// <summary>The class's weapon, shown in the character panel; Name empty = none.</summary>
        public PackSlot Weapon;
        /// <summary>The class name, then its skills and perks, for the character panel.</summary>
        public string ClassName, Kit;
    }

    /// <summary>
    /// The stash screen (display only), laid out as inventory grids: the character and their weapon
    /// on the left, the bag going into the raid in the middle, the stash on the right. Each item is a
    /// block of its size in cells. Click a stash item to pack one, a bag item to put one back; drag a
    /// block between the grids to move the whole stack.
    /// </summary>
    public sealed class PackScreen
    {
        /// <summary>Side of one cell on this screen.</summary>
        public const float Cell = 62f;
        private static readonly Vector2 CharacterBoard = new Vector2(-760f, 16f), CharacterSize = new Vector2(360f, 692f);
        private const float BoardTop = 362f, GridTop = 300f;

        private readonly RectTransform _panel;
        private readonly ItemGrid _stash, _pack, _weapon;
        private readonly Text _packHeader, _stashHeader, _className, _kit;

        /// <summary>An owned item was clicked (index into the shown stash).</summary>
        public event Action<int> StashClicked;
        /// <summary>A packed item was clicked (index into the shown pack).</summary>
        public event Action<int> PackClicked;
        /// <summary>A stash item was dragged into the bag (index into the shown stash, then the bag cell it landed on).</summary>
        public event Action<int, int, int> StashDraggedToBag;
        /// <summary>A bag item was dragged into the stash (index into the shown pack, then the stash cell it landed on).</summary>
        public event Action<int, int, int> PackDraggedToStash;
        /// <summary>A stash item was moved within the stash (index, then its new top-left cell).</summary>
        public event Action<int, int, int> StashMoved;
        /// <summary>A bag item was moved within the bag (index, then its new top-left cell).</summary>
        public event Action<int, int, int> PackMoved;
        /// <summary>Pack the usual kit again.</summary>
        public event Action UsualClicked;

        /// <summary>The screen's root.</summary>
        public RectTransform Panel => _panel;
        /// <summary>The stash grid (for tests and gamepad selection).</summary>
        public ItemGrid StashGrid => _stash;
        /// <summary>The bag grid (for tests and gamepad selection).</summary>
        public ItemGrid BagGrid => _pack;

        /// <summary>Builds the screen inside <paramref name="parent"/> (hidden); grid sizes in cells.</summary>
        public PackScreen(RectTransform parent, int bagColumns, int bagRows, int stashColumns, int stashRows)
        {
            _panel = HubLayout.Panel(parent, "PackPanel");
            HubLayout.Title(_panel, "STASH");
            var tip = new ItemTooltip(_panel);
            var c = new Vector2(0.5f, 0.5f);

            // Left: who is going and with what weapon.
            HubLayout.Board(_panel, "CharacterBoard", CharacterBoard, CharacterSize);
            float left = CharacterBoard.x - CharacterSize.x * 0.5f;
            HubLayout.Header(_panel, "CHARACTER", BoardTop - 32f, CharacterBoard.x, 320f);
            _className = UiKit.MakeText(_panel, "ClassName", 34, TextAnchor.MiddleCenter, UiSkin.Ivory);
            UiKit.Anchor(_className.rectTransform, c, new Vector2(CharacterBoard.x, 270f), new Vector2(320f, 44f), c);
            Text weaponHeader = UiKit.MakeText(_panel, "WeaponHeader", 17, TextAnchor.MiddleLeft, UiSkin.Dim);
            weaponHeader.text = "WEAPON";
            UiKit.Anchor(weaponHeader.rectTransform, c, new Vector2(left + 36f, 226f), new Vector2(200f, 24f), new Vector2(0f, 0.5f));
            const float weaponCell = 72f;
            _weapon = new ItemGrid(_panel, "Weapon", new Vector2(CharacterBoard.x - 2f * weaponCell, 208f), 4, 1, weaponCell, tip);
            _kit = UiKit.MakeText(_panel, "Kit", 18, TextAnchor.UpperLeft, UiSkin.Ivory);
            _kit.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Anchor(_kit.rectTransform, c, new Vector2(left + 36f, 110f), new Vector2(CharacterSize.x - 72f, 300f), new Vector2(0f, 1f));

            // Middle: the bag.
            float bagWidth = bagColumns * Cell;
            float bagX = left + CharacterSize.x + 30f + (bagWidth + 60f) * 0.5f;
            HubLayout.Board(_panel, "PackBoard", new Vector2(bagX, CharacterBoard.y), new Vector2(bagWidth + 60f, CharacterSize.y));
            _packHeader = HubLayout.Header(_panel, "YOUR BAG", BoardTop - 32f, bagX, bagWidth);
            _pack = new ItemGrid(_panel, "Pack", new Vector2(bagX - bagWidth * 0.5f, GridTop), bagColumns, bagRows, Cell, tip);
            _pack.Clicked += i => PackClicked?.Invoke(i);
            float underBag = GridTop - bagRows * Cell;
            Button usual = UiKit.MakeButton(_panel, "Usual", c, new Vector2(bagX, underBag - 60f), new Vector2(360f, 44f), 19, out Text usualLabel);
            usual.GetComponent<Image>().color = new Color(0.17f, 0.17f, 0.21f, 1f);
            usualLabel.text = "Pack the usual kit";
            usual.onClick.AddListener(() => UsualClicked?.Invoke());
            Text warning = UiKit.MakeText(_panel, "Warning", 18, TextAnchor.UpperCenter, new Color(0.85f, 0.64f, 0.6f));
            warning.text = "Everything in your bag is lost if you die.";
            UiKit.Anchor(warning.rectTransform, c, new Vector2(bagX, underBag - 104f), new Vector2(bagWidth, 30f), new Vector2(0.5f, 1f));

            // Right: the stash.
            float stashWidth = stashColumns * Cell;
            float stashLeft = bagX + (bagWidth + 60f) * 0.5f + 30f;
            float stashX = stashLeft + (stashWidth + 60f) * 0.5f;
            HubLayout.Board(_panel, "StashBoard", new Vector2(stashX, CharacterBoard.y), new Vector2(stashWidth + 60f, CharacterSize.y));
            _stashHeader = HubLayout.Header(_panel, "YOUR STASH", BoardTop - 32f, stashX, stashWidth);
            _stash = new ItemGrid(_panel, "Stash", new Vector2(stashLeft + 30f, GridTop), stashColumns, stashRows, Cell, tip);
            _stash.Clicked += i => StashClicked?.Invoke(i);

            _pack.Received += (from, i, col, row) => { if (from == _stash) StashDraggedToBag?.Invoke(i, col, row); };
            _stash.Received += (from, i, col, row) => { if (from == _pack) PackDraggedToStash?.Invoke(i, col, row); };
            _pack.Moved += (i, col, row) => PackMoved?.Invoke(i, col, row);
            _stash.Moved += (i, col, row) => StashMoved?.Invoke(i, col, row);

            HubLayout.Keys(_panel, "Click a stash item to pack one  ·  Click a bag item to put one back  ·  Drag an item to put it where you want it");
            _panel.gameObject.SetActive(false);
        }

        /// <summary>Updates the character panel and both grids.</summary>
        public void Show(PackView v)
        {
            _stash.Show(v.Stash);
            _pack.Show(v.Bringing);
            _weapon.Show(string.IsNullOrEmpty(v.Weapon.Name) ? null : new[] { v.Weapon });
            _packHeader.text = v.BringingHeader;
            if (!string.IsNullOrEmpty(v.StashHeader)) _stashHeader.text = v.StashHeader;
            _className.text = v.ClassName;
            _kit.text = v.Kit;
        }
    }

    /// <summary>Shared layout of the main menu's screens: a full dark panel under the tab bar.</summary>
    internal static class HubLayout
    {
        public static RectTransform Panel(RectTransform parent, string name)
        {
            return UiKit.MakeBackdrop(parent, name).rectTransform;
        }

        /// <summary>An iron-bound board behind a grid: above the backdrop's own picture, under everything else.</summary>
        public static Image Board(RectTransform panel, string name, Vector2 at, Vector2 size)
        {
            Image board = UiSkin.Apply(UiKit.MakeImage(panel, name, Color.white), UiSkin.Panel);
            UiKit.Anchor(board.rectTransform, new Vector2(0.5f, 0.5f), at, size, new Vector2(0.5f, 0.5f));
            board.transform.SetSiblingIndex(0);
            return board;
        }

        public static Text Title(RectTransform panel, string text)
        {
            return UiKit.MakeTitle(panel, text, 425f);
        }

        public static Text Header(RectTransform panel, string text, float y, float x = 0f, float width = 900f)
        {
            Text t = UiKit.MakeText(panel, text + "Header", 24, TextAnchor.MiddleCenter, UiSkin.Brass);
            t.text = text;
            UiKit.Anchor(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(width, 32f), new Vector2(0.5f, 0.5f));
            return t;
        }

        public static void Keys(RectTransform panel, string text)
        {
            Text keys = UiKit.MakeText(panel, "Keys", 18, TextAnchor.MiddleCenter, UiSkin.Dim);
            keys.text = text;
            UiKit.Anchor(keys.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -440f), new Vector2(1500f, 30f), new Vector2(0.5f, 0.5f));
        }
    }
}
