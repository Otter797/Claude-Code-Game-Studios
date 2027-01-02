using System;
using Gravelight.Config;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>One line of the account on the end page.</summary>
    public struct EndLine
    {
        /// <summary>What it is, and how much of it, or who, or where.</summary>
        public string What, Value;
        /// <summary>The colour of its value; none = the usual.</summary>
        public Color? Color;
        /// <summary>A new part of the account begins with it.</summary>
        public bool Apart;

        /// <summary>A line of the account.</summary>
        public EndLine(string what, string value, Color? color = null, bool apart = false) => (What, Value, Color, Apart) = (what, value, color, apart);
    }

    /// <summary>Everything the end page shows.</summary>
    public struct EndView
    {
        /// <summary>How it ended ("You got out"), and whether what is shown below was brought home; else it is lost.</summary>
        public string Title;
        public bool GotOut;
        public EndLine[] Account;
        /// <summary>A line under the account.</summary>
        public string Note;
        /// <summary>What was found, and what had been brought: the weapon (Name empty = none), what was worn of it, and the bag.</summary>
        public PackSlot[] Found, Bag;
        public PackSlot Weapon;
        public WornView Worn;
        /// <summary>A line under what had been brought.</summary>
        public string BroughtNote;
    }

    /// <summary>
    /// The page at the end of a raid (display only), over what is seen of the world: how it ended with the account of it on the left, and
    /// on the right all that was found and all that had been brought, dimmed when it is lost.
    /// <example><code>
    /// var end = new EndScreen(transform, raidConfig);
    /// end.WentOn += BackToTheMenus;
    /// end.Show(view);
    /// end.Tick(Time.unscaledDeltaTime);        // it comes slowly
    /// </code></example>
    /// </summary>
    public sealed class EndScreen
    {
        private const float Left = 124f, Wide = 476f, First = 266f, Apart = 46f, Between = 24f;
        private const int MaxLines = 10, FoundRows = 7;
        private const float Cell = 62f, Margin = 28f, GridsApart = 44f;
        // In a line of the account: where its words begin, and how high they and their value are.
        private const float Words = 6f, WordsHigh = 33f, ValueHigh = 36f;
        // Seconds in which it comes; a key that was still down from the fight does nothing before that.
        private const float Comes = 0.5f;

        private sealed class Row
        {
            public RectTransform Root;
            public Text What, Value;
        }

        private readonly RectTransform _page;
        private readonly CanvasGroup _group;
        private readonly Text _title, _note, _foundTitle, _broughtTitle, _broughtNote, _foundLost, _broughtLost, _weaponName, _nothing;
        private readonly Image _rule;
        private readonly Row[] _rows = new Row[MaxLines];
        private readonly ItemGrid _found, _bag, _weapon;
        private readonly WornPlaces _worn;
        private float _shownFor;

        /// <summary>The player has seen enough.</summary>
        public event Action WentOn;

        /// <summary>It is up.</summary>
        public bool IsShown => _page.gameObject.activeSelf;

        /// <summary>It has come far enough to be left.</summary>
        public bool CanLeave => IsShown && _shownFor >= Comes;

        /// <summary>The page (for tests).</summary>
        public RectTransform Panel => _page;

        /// <summary>Builds the page under <paramref name="parent"/> (hidden).</summary>
        public EndScreen(Transform parent, RaidConfig config)
        {
            const int above = 130;      // over the menus' canvas and all of the raid's
            _page = MenuKit.MakePage(MenuKit.MakeCanvas(parent, "EndCanvas", above), "EndPanel", out RectTransform on);
            _group = _page.gameObject.AddComponent<CanvasGroup>();
            Image dim = UiKit.MakeImage(_page, "Dim", new Color(0f, 0f, 0f, 0.62f));
            UiKit.Stretch(dim.rectTransform);
            dim.transform.SetAsFirstSibling();
            MenuKit.Veil(_page, true, 0f, 0.93f, 0.34f, 0.84f, 0.7f, 0.5f, 1f, 0.3f).transform.SetSiblingIndex(1);

            _title = MenuKit.OnPicture(MenuKit.Heading(on, "Title", "", 76, MenuKit.Bright, Left - 4f, 104f, 900f, TextAnchor.MiddleLeft, 6f));
            _rule = MenuKit.Rule(on, Left, 232f, Wide, MenuKit.Accent);
            for (int i = 0; i < _rows.Length; i++) _rows[i] = MakeRow(on);
            _note = MenuKit.OnPicture(MenuKit.Lines(on, "Note", "", 20, MenuKit.Body, Left, 0f, Wide, 60f));

            Button go = MenuKit.GiltButton(on, "GoOn", "Go on", 30, Left, 902f, 300f, 66f, out _);
            go.onClick.AddListener(() => WentOn?.Invoke());
            MenuKit.Keys(on, "Keys", Left, 1012f, TextAnchor.MiddleLeft, "Enter", "go on");

            int columns = config != null ? config.BagColumns : 9, rows = config != null ? config.BagRows : 5;
            float half = columns * Cell, wide = 2f * half + GridsApart + 2f * Margin, x = MenuKit.Width - 44f - wide;
            const float head = 74f, foot = 66f, top = 232f;
            float grids = FoundRows * Cell, high = head + grids + foot;
            RectTransform board = MenuKit.Panel(on, "Board", x, top, wide, high);
            board.Find("Fill").GetComponent<Image>().color = MenuKit.Of(0x0D0A08, 0.97f);
            var tip = new ItemTooltip(on);

            float found = x + Margin, brought = found + half + GridsApart, down = top + head + grids;
            _foundTitle = MenuKit.Heading(on, "FoundTitle", "", 26, MenuKit.Subhead, found, top + 18f, half);
            _foundLost = MenuKit.Words(on, "FoundLost", "lost", 20, MenuKit.Warning, found, top + 24f, half, TextAnchor.MiddleRight);
            _found = new ItemGrid(on, "Found", found, top + head, columns, FoundRows, Cell, tip);
            _nothing = MenuKit.Words(on, "Nothing", "Nothing.", 20, MenuKit.Quiet, found, top + head + grids * 0.5f - 15f, half, TextAnchor.MiddleCenter);

            _broughtTitle = MenuKit.Heading(on, "BroughtTitle", "", 26, MenuKit.Subhead, brought, top + 18f, half);
            _broughtLost = MenuKit.Words(on, "BroughtLost", "lost", 20, MenuKit.Warning, brought, top + 24f, half, TextAnchor.MiddleRight);
            _weapon = new ItemGrid(on, "BroughtWeapon", brought, top + head, 4, 1, Cell, tip, lines: false);
            _weaponName = MenuKit.Words(on, "WeaponName", "", 20, MenuKit.Body, brought, top + head + Cell + 9f, half);
            const float apart = 14f;
            _worn = new WornPlaces(on, "BroughtWorn", WornPlaces.Row(brought + half - 4f * Cell - 3f * apart, top + head, Cell, apart), tip);
            _bag = new ItemGrid(on, "BroughtBag", brought, down - rows * Cell, columns, rows, Cell, tip);
            _broughtNote = MenuKit.Words(on, "BroughtNote", "", 19, MenuKit.Body, brought, down + 20f, half);
            _page.gameObject.SetActive(false);
        }

        private static Row MakeRow(RectTransform on)
        {
            var row = new Row { Root = MenuKit.Empty(on, "Line") };
            row.What = MenuKit.OnPicture(MenuKit.Words(row.Root, "What", "", 22, MenuKit.Body, 0f, Words, Wide));
            row.Value = MenuKit.OnPicture(MenuKit.Words(row.Root, "Value", "", 24, MenuKit.Bright, 0f, Words, Wide, TextAnchor.MiddleRight));
            Image under = UiKit.MakeImage(row.Root, "Under", MenuKit.Of(0x6A5B3F, 0.4f));
            MenuKit.Place(under.rectTransform, 0f, Apart - 1f, Wide, 1f);
            return row;
        }

        /// <summary>Brings the page up.</summary>
        public void Show(EndView view)
        {
            (_title.text, _title.color) = (view.Title, view.GotOut ? MenuKit.Bright : MenuKit.Of(0xE2A192));
            _rule.color = view.GotOut ? MenuKit.Accent : MenuKit.Of(0xB5503E);

            float y = First;
            int lines = view.Account != null ? view.Account.Length : 0;
            for (int i = 0; i < _rows.Length; i++)
            {
                Row row = _rows[i];
                row.Root.gameObject.SetActive(i < lines);
                if (i >= lines) continue;
                EndLine line = view.Account[i];
                if (line.Apart) y += Between;
                MenuKit.Place(row.Root, Left, y, Wide, Apart);
                (row.What.text, row.Value.text) = (line.What, line.Value);
                row.Value.color = line.Color ?? MenuKit.Bright;
                // Numbers in the plain font, as everywhere; names in the other.
                row.Value.font = line.Value.Length > 0 && char.IsDigit(line.Value[0]) ? UiSkin.PlainFont : UiSkin.Font;
                float middle = Words + WordsHigh * 0.5f + MenuKit.Foot(row.What) - MenuKit.Foot(row.Value);     // both on one line
                MenuKit.Place(row.Value.rectTransform, 0f, middle - ValueHigh * 0.5f, Wide, ValueHigh);
                y += Apart;
            }
            _note.text = view.Note ?? "";
            MenuKit.Place(_note.rectTransform, Left, y + 16f, Wide, 60f);

            bool lost = !view.GotOut;
            _foundTitle.text = lost ? "What you had found" : "What you found";
            _broughtTitle.text = lost ? "What you had brought" : "What you brought";
            int found = view.Found != null ? view.Found.Length : 0;
            bool weapon = !string.IsNullOrEmpty(view.Weapon.Name);
            _foundLost.enabled = lost && found > 0;
            _broughtLost.enabled = lost;
            _nothing.enabled = found == 0;
            _found.Show(Shown(view.Found, lost));
            _bag.Show(Shown(view.Bag, lost));
            _weapon.Show(weapon ? Shown(new[] { view.Weapon }, lost) : null);
            WornView worn = view.Worn;
            worn.Places = Shown(worn.Places, lost);
            _worn.Show(worn);
            _weaponName.text = weapon ? view.Weapon.Name : "No weapon";
            _broughtNote.text = view.BroughtNote ?? "";

            _shownFor = 0f;
            _group.alpha = 0f;
            _page.gameObject.SetActive(true);
        }

        // What is lost is dim.
        private static PackSlot[] Shown(PackSlot[] slots, bool lost)
        {
            if (slots == null || !lost) return slots;
            var dim = (PackSlot[])slots.Clone();
            for (int i = 0; i < dim.Length; i++)
            {
                dim[i].Enabled = false;
                dim[i].Note = "Lost.";
            }
            return dim;
        }

        /// <summary>Takes the page away.</summary>
        public void Hide() => _page.gameObject.SetActive(false);

        /// <summary>Lets it come, <paramref name="dt"/> real seconds further.</summary>
        public void Tick(float dt)
        {
            if (!IsShown) return;
            _shownFor += dt;
            _group.alpha = Mathf.SmoothStep(0f, 1f, _shownFor / Comes);
        }
    }
}
