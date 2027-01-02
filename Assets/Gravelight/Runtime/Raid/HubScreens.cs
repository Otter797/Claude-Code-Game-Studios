using System;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>The pages between raids: the four behind the strip along the top, in its order, and the main menu that leads to them.</summary>
    public enum HubTab { Lobby, Stash, Character, Trader, Home }

    /// <summary>
    /// The strip along the top of the pages between raids, with the stash's gold (display only): it raises a click and the raid
    /// session changes the page.
    /// </summary>
    public sealed class HubBar
    {
        private const float High = 74f, Apart = 80f;
        private static readonly string[] Names = { "Raid", "Stash", "Character", "Merchants" };

        private readonly RectTransform _root;
        private readonly Button[] _tabs = new Button[Names.Length];
        private readonly Image[] _lines = new Image[Names.Length];
        private readonly Text _gold;

        /// <summary>A page was asked for.</summary>
        public event Action<HubTab> TabClicked;

        /// <summary>Builds the strip along the top of <paramref name="canvas"/> (hidden).</summary>
        public HubBar(RectTransform canvas)
        {
            Image strip = UiKit.MakeImage(canvas, "HubBar", Color.white);
            strip.sprite = MenuArt.Veil(false, 0f, 0.96f, 0.7f, 0.82f, 1f, 0f);
            strip.raycastTarget = true;
            _root = strip.rectTransform;
            (_root.anchorMin, _root.anchorMax, _root.pivot) = (new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f));
            (_root.sizeDelta, _root.anchoredPosition) = (new Vector2(0f, High), Vector2.zero);
            RectTransform on = MenuKit.Empty(_root, "Row");
            UiKit.Anchor(on, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(MenuKit.Width, High), new Vector2(0.5f, 1f));

            Button home = MenuKit.WordButton(on, "TabHome", "Gravelight", 25, 44f, 12f, 220f, 46f, TextAnchor.MiddleLeft, out _, 4f);
            home.onClick.AddListener(() => TabClicked?.Invoke(HubTab.Home));

            var wide = new float[Names.Length];
            float all = Apart * (Names.Length - 1), x;
            for (int i = 0; i < Names.Length; i++)
            {
                var tab = (HubTab)i;
                _tabs[i] = MenuKit.WordButton(on, "Tab" + Names[i], Names[i], 27, 0f, 12f, 10f, 46f, TextAnchor.MiddleCenter, out Text label);
                _tabs[i].onClick.AddListener(() => TabClicked?.Invoke(tab));
                all += wide[i] = label.preferredWidth + Names[i].Length;
            }
            x = (MenuKit.Width - all) * 0.5f;
            for (int i = 0; i < Names.Length; i++)
            {
                const float about = 16f;    // the word can be pressed a little beside it too
                MenuKit.Place((RectTransform)_tabs[i].transform, x - about, 12f, wide[i] + 2f * about, 46f);
                _lines[i] = MenuKit.Rule(on, x - about, 61f, wide[i] + 2f * about, MenuKit.Accent, bothEnds: true);
                x += wide[i] + Apart;
            }
            _gold = MenuKit.Money(on, "Gold", MenuKit.Width - 44f, 17f);
            _root.gameObject.SetActive(false);
        }

        /// <summary>The button of <paramref name="tab"/> (for gamepad selection and tests); the main menu has none.</summary>
        public Button Tab(HubTab tab) => _tabs[(int)tab];

        /// <summary>Shows the strip with <paramref name="tab"/> lit, or hides it.</summary>
        public void Show(bool visible, HubTab tab, int gold)
        {
            _root.gameObject.SetActive(visible);
            if (!visible) return;
            for (int i = 0; i < _tabs.Length; i++)
            {
                MenuKit.SetWord(_tabs[i], i == (int)tab);
                _lines[i].enabled = i == (int)tab;
            }
            _gold.text = gold.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>One map on the raid page.</summary>
    public struct MapView
    {
        public string Name, Line;
        public Sprite Picture;
        /// <summary>The raid would go here.</summary>
        public bool Selected;
        /// <summary>It is in this build.</summary>
        public bool Available;
    }

    /// <summary>Everything the raid page shows.</summary>
    public struct LobbyView
    {
        public MapView[] Maps;
        /// <summary>What is missing; empty when all is there.</summary>
        public string Missing;
        public bool CanStart;
        /// <summary>The class going and its perks in one line.</summary>
        public string ClassName, Perks;
        /// <summary>Its skills, in the order of their keys (Q, E).</summary>
        public string[] Skills;
        /// <summary>The weapon it brings; Name empty = none.</summary>
        public PackSlot Weapon;
        /// <summary>What is in the bag, as blocks.</summary>
        public PackSlot[] Bag;
        /// <summary>The weapon turning, for when there is no figure to hold it; else null.</summary>
        public Texture Showcase;
    }

    /// <summary>
    /// The raid page (display only): where to raid on the left, the figure in the middle, and on the right what is brought, over the
    /// button that starts the raid.
    /// </summary>
    public sealed class LobbyScreen
    {
        /// <summary>Where on the page the figure stands, from its left.</summary>
        public const float FigureX = 965f;
        private const int MaxMaps = 3;
        private const float CardWide = 500f, CardHigh = 276f, Cell = 49f;
        private const float Left = 90f, Right = 1330f, Inside = 1360f, InsideWide = 441f;
        private static readonly string[] Keys = { "Q", "E" };

        private readonly RectTransform _panel;
        private readonly Button[] _maps = new Button[MaxMaps];
        private readonly Image[] _pictures = new Image[MaxMaps];
        private readonly Text[] _names = new Text[MaxMaps], _lines = new Text[MaxMaps];
        private readonly Text _className, _weaponName, _perks, _warning, _startLabel;
        private readonly Text[] _skills = new Text[2];
        private readonly GameObject[] _skillRows = new GameObject[2];
        private readonly RawImage _showcase;
        private readonly ItemGrid _bag, _weapon;
        private readonly Button _start;

        /// <summary>A map was clicked (index into the config's map list).</summary>
        public event Action<int> MapClicked;
        /// <summary>Start the raid.</summary>
        public event Action StartClicked;

        /// <summary>The start button (selected first for gamepad navigation).</summary>
        public Button StartButton => _start;
        /// <summary>The page.</summary>
        public RectTransform Panel => _panel;
        /// <summary>The bag on show (for tests).</summary>
        public ItemGrid Bag => _bag;

        /// <summary>Builds the page on <paramref name="canvas"/> (hidden); the bag's size in cells.</summary>
        public LobbyScreen(RectTransform canvas, int bagColumns, int bagRows)
        {
            _panel = MenuKit.MakePage(canvas, "LobbyPanel", out RectTransform on);
            MenuKit.Veil(_panel, false, 0f, 0.3f, 0.12f, 0f, 0.8f, 0f, 1f, 0.6f);
            MenuKit.Veil(_panel, true, 0f, 0.95f, 0.26f, 0.8f, 0.4f, 0.14f, 0.58f, 0.14f, 0.7f, 0.84f, 1f, 0.96f);

            MenuKit.Heading(on, "Where", "Where to raid", 30, MenuKit.Subhead, Left, 112f, CardWide);
            for (int i = 0; i < MaxMaps; i++)
            {
                int index = i;
                float y = 176f + (CardHigh + 24f) * i;
                Image picture = UiKit.MakeImage(on, "Map" + i, Color.white);
                MenuKit.Place(picture.rectTransform, Left, y, CardWide, CardHigh);
                _maps[i] = MenuKit.CardButton(picture);
                _maps[i].onClick.AddListener(() => MapClicked?.Invoke(index));
                _pictures[i] = picture;
                Image foot = UiKit.MakeImage(picture.rectTransform, "Foot", Color.white);
                foot.sprite = MenuArt.Veil(false, 0f, 0f, 0.35f, 0.62f, 1f, 0.95f);
                MenuKit.Place(foot.rectTransform, 0f, CardHigh - 140f, CardWide, 140f);
                foot.transform.SetAsFirstSibling();
                _names[i] = MenuKit.Heading(picture.rectTransform, "Name", "", 34, MenuKit.Bright, 22f, CardHigh - 112f, CardWide - 44f);
                _lines[i] = MenuKit.Lines(picture.rectTransform, "Line", "", 18, MenuKit.Body, 22f, CardHigh - 60f, CardWide - 44f, 50f);
            }

            _className = MenuKit.OnPicture(MenuKit.Heading(on, "ClassName", "", 38, MenuKit.Bright, FigureX - 240f, 946f, 480f, TextAnchor.MiddleCenter));
            _showcase = new GameObject("Showcase", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            _showcase.transform.SetParent(on, false);
            _showcase.raycastTarget = false;
            const float shown = 0.6f;
            MenuKit.Place(_showcase.rectTransform, FigureX - LobbyShowcase.TextureWidth * shown * 0.5f, 300f, LobbyShowcase.TextureWidth * shown, LobbyShowcase.TextureHeight * shown);

            // What comes along, and what that risks.
            const float panelHigh = 612f, startAt = 112f + panelHigh + 24f, startHigh = 112f;
            MenuKit.Panel(on, "Brought", Right, 112f, 500f, panelHigh);
            var tip = new ItemTooltip(on);
            MenuKit.Heading(on, "What", "What you bring", 26, MenuKit.Subhead, Inside, 130f, InsideWide);
            const float weaponCell = 55f;
            _weapon = new ItemGrid(on, "LobbyWeapon", Inside, 184f, 4, 1, weaponCell, tip, lines: false);
            _weaponName = MenuKit.Words(on, "WeaponName", "", 20, MenuKit.Body, Inside + 4f * weaponCell + 18f, 196f, 200f);
            _bag = new ItemGrid(on, "LobbyBag", Inside, 256f, bagColumns, bagRows, Cell, tip);
            float below = 256f + bagRows * Cell + 24f;
            for (int i = 0; i < _skills.Length; i++)
            {
                RectTransform row = MenuKit.Empty(on, "Skill" + Keys[i]);
                MenuKit.Place(row, Inside + i * InsideWide * 0.5f, below, InsideWide * 0.5f, 30f);
                float key = MenuKit.Key(row, Keys[i], 0f, 0f).sizeDelta.x;
                _skills[i] = MenuKit.Words(row, "Name", "", 20, MenuKit.Body, key + 10f, 0f, InsideWide * 0.5f - key - 10f);
                _skillRows[i] = row.gameObject;
            }
            MenuKit.Rule(on, Inside, below + 46f, InsideWide, MenuKit.PlaceLine);
            _perks = MenuKit.Words(on, "Perks", "", 20, MenuKit.Body, Inside, below + 58f, InsideWide);
            MenuKit.Rule(on, Inside, below + 100f, InsideWide, MenuKit.PlaceLine);
            _warning = MenuKit.Lines(on, "Warning", "", 20, MenuKit.Warning, Inside, below + 114f, InsideWide, 60f);

            _start = MenuKit.GiltButton(on, "Start", "", 46, Right, startAt, 500f, startHigh, out _startLabel);
            _start.onClick.AddListener(() => StartClicked?.Invoke());
            MenuKit.Keys(on, "Hints", Right + 250f, startAt + startHigh + 18f, TextAnchor.MiddleCenter, "Enter", "start", "Esc", "main menu");
            _panel.gameObject.SetActive(false);
        }

        /// <summary>Updates every word, picture and colour.</summary>
        public void Show(LobbyView v)
        {
            int count = v.Maps != null ? Mathf.Min(v.Maps.Length, MaxMaps) : 0;
            for (int i = 0; i < MaxMaps; i++)
            {
                _maps[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                MapView map = v.Maps[i];
                MenuKit.Mark(_maps[i], map.Selected, map.Available);
                _pictures[i].sprite = map.Picture;
                _pictures[i].color = map.Picture != null ? Color.white : MenuKit.Of(0x2B2317);
                _names[i].text = map.Name;
                _names[i].color = map.Selected ? MenuKit.Bright : map.Available ? MenuKit.Idle : MenuKit.Off;
                _lines[i].text = map.Available || map.Selected ? map.Line : "Not in this build.";
                _lines[i].color = map.Selected ? MenuKit.Body : MenuKit.Quiet;
            }
            _className.text = v.ClassName;
            _showcase.texture = v.Showcase;
            _showcase.enabled = v.Showcase != null;
            bool armed = !string.IsNullOrEmpty(v.Weapon.Name);
            _weapon.Show(armed ? new[] { v.Weapon } : null);
            _weaponName.text = armed ? v.Weapon.Name : "No weapon";
            _bag.Show(v.Bag);
            for (int i = 0; i < _skills.Length; i++)
            {
                bool has = v.Skills != null && i < v.Skills.Length;
                _skillRows[i].SetActive(has);
                if (has) _skills[i].text = v.Skills[i];
            }
            _perks.text = v.Perks;
            _warning.text = string.IsNullOrEmpty(v.Missing) ? "Die, and all of this is lost." : v.Missing;
            _start.interactable = v.CanStart;
            _startLabel.text = v.CanStart ? "Start the raid" : "Not all of it is there";
            _startLabel.fontSize = v.CanStart ? 46 : 32;
        }
    }

    /// <summary>One item on a page: its picture, how many, and what is said of it.</summary>
    public struct PackSlot
    {
        public Sprite Icon;
        public string Name;
        public int Count;
        /// <summary>A line about it (why it cannot be packed, or what it is to you).</summary>
        public string Note;
        public bool Enabled;
        /// <summary>Cells the item's block takes in a grid, across and down, while it stands upright (below 1 counts as 1).</summary>
        public int Width, Height;
        /// <summary>It lies on its side.</summary>
        public bool Turned;
        /// <summary>A quiet last line in the tooltip (what clicking or dragging does).</summary>
        public string Tip;
        /// <summary>The colour of its tile.</summary>
        public TileLook Look;
        /// <summary>What it is ("Treasure"), under its name in the tooltip; null for none.</summary>
        public string Kind;
        /// <summary>Who pays or takes how much for it, in the tooltip ("Mott pays", "140 gold"); null for none.</summary>
        public string PriceOf, Price;
        /// <summary>A small label in the block's top left corner (a price); null for none.</summary>
        public string Corner;
        /// <summary>Free placement: when set, the block's top left goes on cell (Column, Row) if it is free.</summary>
        public bool HasSpot;
        public int Column, Row;
    }

    /// <summary>Everything the stash page shows.</summary>
    public struct PackView
    {
        public PackSlot[] Stash;
        public PackSlot[] Bringing;
        /// <summary>How full the bag is ("14 of 45"), and what the stash's treasure is worth.</summary>
        public string BagNote, StashNote;
        /// <summary>The bag is what the class usually brings: there is nothing to go back to.</summary>
        public bool IsUsual;
        /// <summary>The class's weapon, shown in its own place; Name empty = none.</summary>
        public PackSlot Weapon;
        /// <summary>The class that goes.</summary>
        public string ClassName;
        /// <summary>Its skills in the order of their keys, and its perks.</summary>
        public string[] Skills, Perks;
    }

    /// <summary>
    /// The stash page (display only): on the left the figure with their weapon, the bag that goes into the raid and the skills that are
    /// ready; on the right the stash. Each item is a block of its size in cells. Click a stash item to pack one, a bag item to put
    /// one back; with Shift, or the right button, all of them; or drag a block from one grid to the other.
    /// </summary>
    public sealed class PackScreen
    {
        /// <summary>Side of one cell on this page.</summary>
        public const float Cell = 62f;
        /// <summary>Where on the page the figure stands, from its left.</summary>
        public const float FigureX = 520f;
        private const float Left = 72f, BagTop = 742f, ReadyLeft = 690f, Skill = 124f;
        private static readonly string[] Keys = { "Q", "E" };

        private readonly RectTransform _panel;
        private readonly ItemGrid _stash, _pack, _weapon;
        private readonly Text _className, _bagNote, _stashNote, _perks;
        private readonly Text[] _skills = new Text[2];
        private readonly Button _usual;

        /// <summary>One of an owned item is wanted (index into the shown stash).</summary>
        public event Action<int> StashClicked;
        /// <summary>All of an owned item are wanted (index into the shown stash).</summary>
        public event Action<int> StashSent;
        /// <summary>One of a packed item is to go back (index into the shown pack).</summary>
        public event Action<int> PackClicked;
        /// <summary>All of a packed item are to go back (index into the shown pack).</summary>
        public event Action<int> PackSent;
        /// <summary>A stash item was dragged into the bag (index into the shown stash, then the bag cell it landed on, and whether it lies on its side).</summary>
        public event Action<int, int, int, bool> StashDraggedToBag;
        /// <summary>A bag item was dragged into the stash (index into the shown pack, then the stash cell it landed on, and whether it lies on its side).</summary>
        public event Action<int, int, int, bool> PackDraggedToStash;
        /// <summary>A stash item was moved or turned within the stash (index, then its new top-left cell, and whether it lies on its side).</summary>
        public event Action<int, int, int, bool> StashMoved;
        /// <summary>A bag item was moved or turned within the bag (index, then its new top-left cell, and whether it lies on its side).</summary>
        public event Action<int, int, int, bool> PackMoved;
        /// <summary>Pack the usual kit again.</summary>
        public event Action UsualClicked;
        /// <summary>Put the stash in order.</summary>
        public event Action SortClicked;

        /// <summary>The page.</summary>
        public RectTransform Panel => _panel;
        /// <summary>The stash grid (for tests and gamepad selection).</summary>
        public ItemGrid StashGrid => _stash;
        /// <summary>The bag grid (for tests and gamepad selection).</summary>
        public ItemGrid BagGrid => _pack;

        /// <summary>Builds the page on <paramref name="canvas"/> (hidden); grid sizes in cells.</summary>
        public PackScreen(RectTransform canvas, int bagColumns, int bagRows, int stashColumns, int stashRows)
        {
            _panel = MenuKit.MakePage(canvas, "PackPanel", out RectTransform on);
            MenuKit.Veil(_panel, false, 0f, 0.3f, 0.12f, 0f, 0.58f, 0f, 0.68f, 0.93f, 1f, 0.97f);
            MenuKit.Veil(_panel, true, 0f, 0.5f, 0.16f, 0.1f, 0.4f, 0.08f, 0.54f, 0.95f, 1f, 0.98f);

            _className = MenuKit.OnPicture(MenuKit.Heading(on, "ClassName", "", 34, MenuKit.Bright, Left, 92f, 400f));
            MenuKit.OnPicture(MenuKit.Heading(on, "WeaponHeader", "Weapon", 17, MenuKit.Idle, Left, 218f, 4f * Cell, TextAnchor.MiddleCenter));

            MenuKit.Heading(on, "BagHeader", "Your bag", 23, MenuKit.Subhead, Left, BagTop - 42f, 300f);
            _bagNote = MenuKit.Words(on, "BagNote", "", 17, MenuKit.Quiet, Left + 118f, BagTop - 37f, 200f);
            MenuKit.Words(on, "Warning", "Die, and all of this is lost.", 17, MenuKit.Warning, Left + bagColumns * Cell - 300f, BagTop - 37f, 300f, TextAnchor.MiddleRight);

            MenuKit.Heading(on, "ReadyHeader", "Ready", 23, MenuKit.Subhead, ReadyLeft, BagTop - 42f, 200f);
            for (int i = 0; i < _skills.Length; i++)
            {
                Image place = MenuKit.MakePlace(on, "Ready" + Keys[i], ReadyLeft + i * (Skill + 20f), BagTop, Skill, Skill);
                MenuKit.Key(place.rectTransform, Keys[i], 7f, 5f);
                _skills[i] = MenuKit.Heading(place.rectTransform, "Name", "", 20, MenuKit.Body, 6f, 26f, Skill - 12f, TextAnchor.MiddleCenter, 0f);
                _skills[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                MenuKit.Place(_skills[i].rectTransform, 6f, 28f, Skill - 12f, Skill - 34f);
            }
            _perks = MenuKit.Lines(on, "Perks", "", 19, MenuKit.Body, ReadyLeft, BagTop + Skill + 18f, 300f, 60f);
            _usual = MenuKit.PlainButton(on, "Usual", "Pack the usual kit", 20, ReadyLeft, BagTop + bagRows * Cell - 44f, 2f * Skill + 20f, 44f, out _);
            _usual.onClick.AddListener(() => UsualClicked?.Invoke());

            RectTransform side = HubLayout.StashPanel(on, stashRows * Cell);
            _stashNote = HubLayout.StashNote(on);
            MenuKit.Keys(on, "StashKeys", HubLayout.StashLeft + stashColumns * Cell - 92f, 107f, TextAnchor.MiddleRight, "R", "turn", "Shift + click", "move all");
            Button sort = MenuKit.PlainButton(on, "Sort", "Sort", 20, HubLayout.StashLeft + stashColumns * Cell - 76f, 104f, 76f, 36f, out _);
            sort.onClick.AddListener(() => SortClicked?.Invoke());

            var tip = new ItemTooltip(on);
            _weapon = new ItemGrid(on, "Weapon", Left, 150f, 4, 1, Cell, tip, lines: false);
            _pack = new ItemGrid(on, "Pack", Left, BagTop, bagColumns, bagRows, Cell, tip);
            _stash = new ItemGrid(on, "Stash", HubLayout.StashLeft, HubLayout.StashTop, stashColumns, stashRows, Cell, tip);
            _pack.Clicked += i => PackClicked?.Invoke(i);
            _pack.Sent += i => PackSent?.Invoke(i);
            _stash.Clicked += i => StashClicked?.Invoke(i);
            _stash.Sent += i => StashSent?.Invoke(i);
            _pack.Received += (from, i, col, row, turned) => { if (from == _stash) StashDraggedToBag?.Invoke(i, col, row, turned); };
            _stash.Received += (from, i, col, row, turned) => { if (from == _pack) PackDraggedToStash?.Invoke(i, col, row, turned); };
            _pack.Moved += (i, col, row, turned) => PackMoved?.Invoke(i, col, row, turned);
            _stash.Moved += (i, col, row, turned) => StashMoved?.Invoke(i, col, row, turned);
            _panel.gameObject.SetActive(false);
        }

        /// <summary>Updates the figure's places and both grids.</summary>
        public void Show(PackView v)
        {
            _stash.Show(v.Stash);
            _pack.Show(v.Bringing);
            _weapon.Show(string.IsNullOrEmpty(v.Weapon.Name) ? null : new[] { v.Weapon });
            _className.text = v.ClassName;
            _bagNote.text = v.BagNote;
            _stashNote.text = v.StashNote;
            for (int i = 0; i < _skills.Length; i++) _skills[i].text = v.Skills != null && i < v.Skills.Length ? v.Skills[i] : "";
            _perks.text = v.Perks != null ? string.Join("\n", v.Perks) : "";
            _usual.gameObject.SetActive(!v.IsUsual);
        }
    }

    /// <summary>The stash's panel, the same on every page that has it.</summary>
    internal static class HubLayout
    {
        /// <summary>The top left corner of the stash's grid on the page.</summary>
        public const float StashLeft = 1090f, StashTop = 158f;
        private const float Margin = 28f;

        /// <summary>The panel round a stash of 12 cells across, its grid <paramref name="gridHigh"/> high, with its heading.</summary>
        public static RectTransform StashPanel(RectTransform on, float gridHigh)
        {
            RectTransform panel = MenuKit.Panel(on, "StashBoard", StashLeft - Margin, 92f, 800f, StashTop - 92f + gridHigh + 22f);
            MenuKit.Heading(on, "StashHeader", "Stash", 27, MenuKit.Bright, StashLeft, 102f, 200f);
            return panel;
        }

        /// <summary>The quiet words beside the heading.</summary>
        public static Text StashNote(RectTransform on) => MenuKit.Words(on, "StashNote", "", 18, MenuKit.Quiet, StashLeft + 90f, 109f, 300f);
    }
}
