using System;
using Gravelight.Config;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>One row on a merchant's board: something to learn, work for the watch, or what the fence pays for a treasure.</summary>
    public struct ShopRow
    {
        public string Title;
        /// <summary>A line about it.</summary>
        public string Text;
        /// <summary>How far one has got with it, or how many one has ("have 1"); null for none.</summary>
        public string Have;
        /// <summary>What it costs or pays ("140 gold"); null for none.</summary>
        public string Price;
        public bool Enabled;
        /// <summary>A picture of the item it is about; null for none.</summary>
        public Sprite Icon;
        /// <summary>The colour of that item's tile.</summary>
        public TileLook Look;
    }

    /// <summary>One merchant in the list.</summary>
    public struct MerchantCard
    {
        public string Name, Title;
        public Sprite Sign;
        public bool Selected;
    }

    /// <summary>Everything the merchants page shows.</summary>
    public struct ShopView
    {
        public MerchantCard[] Merchants;
        /// <summary>The chosen merchant's kind, which decides what their board shows.</summary>
        public MerchantKind Kind;
        /// <summary>The chosen merchant's name, their trade, and what they say.</summary>
        public string Name, Title, Greeting;
        /// <summary>What a merchant of wares sells, as blocks with the price in their corner.</summary>
        public PackSlot[] Wares;
        /// <summary>The player's stash, as blocks (at the fence only what they take can be clicked).</summary>
        public PackSlot[] Stash;
        public string StashNote;
        /// <summary>What the trainer teaches, what the watch wants done, and what the fence pays.</summary>
        public ShopRow[] Unlocks, Quests, Prices;
        public bool CanSellAll;
        public string SellAllText;
    }

    /// <summary>
    /// The merchants page (display only): the merchants on the left, the chosen one's board in the middle (wares, the fence's prices,
    /// what the trainer teaches, or the watch's work), and the stash on the right, where it always is. Buy by clicking a ware or
    /// dragging it onto the stash; sell treasure and armour to the fence by clicking it in the stash (with Shift or the right button,
    /// all of its kind) or by dragging it onto the fence's board. It raises events; the raid session applies them and calls
    /// <see cref="Show"/> again.
    /// </summary>
    public sealed class ShopScreen
    {
        /// <summary>Most merchants shown.</summary>
        public const int MaxMerchants = 6;
        private const int WareColumns = 9, WareRows = 12, UnlockRows = 8, QuestRows = 3, PriceRows = 14;
        private const float Cell = 62f, Top = 92f, High = 956f;
        private const float ListLeft = 72f, ListWide = 300f, CardHigh = 104f, CardApart = 116f;
        private const float BoardLeft = 400f, BoardWide = 630f, Inside = 436f, InsideWide = WareColumns * Cell, BoardTop = 236f;

        private sealed class Row
        {
            public RectTransform Root;
            public Button Button;       // null on the fence's list, which is only read
            public Image Tile, Line, Icon;
            public Text Title, Text, Have, Price;
        }

        private readonly RectTransform _panel;
        private readonly Button[] _cards = new Button[MaxMerchants];
        private readonly Text[] _cardNames = new Text[MaxMerchants], _cardTitles = new Text[MaxMerchants];
        private readonly Image[] _cardSigns = new Image[MaxMerchants];
        private readonly Text _name, _title, _greeting, _stashNote, _sellAllLabel, _hint;
        private readonly ItemGrid _wares, _stash;
        private readonly Row[] _unlocks = new Row[UnlockRows], _quests = new Row[QuestRows], _prices = new Row[PriceRows];
        private readonly Button _sellAll;
        private MerchantKind _kind;

        /// <summary>A merchant was clicked (index into the shown merchants).</summary>
        public event Action<int> MerchantClicked;
        /// <summary>A ware was clicked or dragged onto the stash (index into the shown wares).</summary>
        public event Action<int> BuyItemClicked;
        /// <summary>Something to learn was clicked (index into the shown unlocks).</summary>
        public event Action<int> BuyUnlockClicked;
        /// <summary>A stash item was clicked (index into the shown stash): sell one to the fence.</summary>
        public event Action<int> SellClicked;
        /// <summary>A stash item was dragged onto the fence's board, or clicked with Shift or the right button (index into the shown stash): sell them all.</summary>
        public event Action<int> SellStackDropped;
        /// <summary>Sell every treasure.</summary>
        public event Action SellAllClicked;
        /// <summary>A stash item was moved within the stash (index into the shown stash, then its new top-left cell).</summary>
        public event Action<int, int, int, bool> StashMoved;
        /// <summary>A quest was clicked (index into the shown quests).</summary>
        public event Action<int> QuestClicked;

        /// <summary>True while the page is open.</summary>
        public bool IsOpen => _panel.gameObject.activeSelf;

        /// <summary>The chosen merchant's wares (for tests).</summary>
        public ItemGrid Wares => _wares;
        /// <summary>The stash grid (for tests).</summary>
        public ItemGrid Stash => _stash;
        /// <summary>The merchant at <paramref name="index"/> in the list (for tests and gamepad selection).</summary>
        public Button Card(int index) => _cards[index];

        /// <summary>Builds the page on <paramref name="canvas"/> (hidden); the stash's size in cells.</summary>
        public ShopScreen(RectTransform canvas, int stashColumns, int stashRows)
        {
            _panel = MenuKit.MakePage(canvas, "ShopPanel", out RectTransform on);
            MenuKit.Veil(_panel, true, 0f, 0.9f, 0.2f, 0.9f, 0.5f, 0.95f, 1f, 0.98f);
            var tip = new ItemTooltip(on);

            // Left: the merchants.
            for (int i = 0; i < MaxMerchants; i++)
            {
                int index = i;
                _cards[i] = MenuKit.PlainButton(on, "Merchant" + i, "", 20, ListLeft, Top + i * CardApart, ListWide, CardHigh, out _);
                _cards[i].onClick.AddListener(() => MerchantClicked?.Invoke(index));
                var card = (RectTransform)_cards[i].transform;
                const float sign = 84f, at = (CardHigh - sign) * 0.5f;
                Image place = MenuKit.MakePlace(card, "Sign", at, at, sign, sign);
                _cardSigns[i] = Picture(place.rectTransform);
                _cardNames[i] = MenuKit.Heading(card, "Name", "", 25, MenuKit.Bright, sign + 2f * at + 6f, 18f, 180f, spaced: 0.5f);
                _cardTitles[i] = MenuKit.Words(card, "Title", "", 18, MenuKit.Quiet, sign + 2f * at + 6f, 56f, 180f);
            }

            // Middle: the chosen merchant's board. Treasure dropped on it is sold at the fence.
            RectTransform board = MenuKit.Panel(on, "DealBoard", BoardLeft, Top, BoardWide, High);
            ItemGrid.MakeDropTarget(board, (from, i) => { if (from == _stash && _kind == MerchantKind.Fence) SellStackDropped?.Invoke(i); });
            _name = MenuKit.Heading(on, "MerchantName", "", 32, MenuKit.Bright, Inside, Top + 14f, InsideWide);
            _title = MenuKit.Words(on, "MerchantTitle", "", 18, MenuKit.Quiet, Inside, Top + 27f, InsideWide, TextAnchor.MiddleRight);
            _greeting = MenuKit.Lines(on, "Greeting", "", 20, MenuKit.Body, Inside, Top + 72f, InsideWide, 60f);
            _greeting.fontStyle = FontStyle.Italic;
            _hint = MenuKit.Words(on, "Hint", "", 18, MenuKit.Quiet, Inside, Top + High - 46f, InsideWide, TextAnchor.MiddleCenter);

            _wares = new ItemGrid(on, "Ware", Inside, BoardTop, WareColumns, WareRows, Cell, tip);
            _wares.Clicked += i => BuyItemClicked?.Invoke(i);
            for (int i = 0; i < UnlockRows; i++)
            {
                int index = i;
                _unlocks[i] = MakeRow(on, "Unlock" + i, BoardTop + i * 84f, 76f, 0f, 24, button: true);
                _unlocks[i].Button.onClick.AddListener(() => BuyUnlockClicked?.Invoke(index));
            }
            for (int i = 0; i < QuestRows; i++)
            {
                int index = i;
                _quests[i] = MakeRow(on, "Quest" + i, BoardTop + i * 176f, 160f, 128f, 25, button: true);
                _quests[i].Button.onClick.AddListener(() => QuestClicked?.Invoke(index));
            }
            for (int i = 0; i < PriceRows; i++) _prices[i] = MakeRow(on, "Price" + i, BoardTop + i * 44f, 42f, 40f, 20, button: false);
            _sellAll = MenuKit.GiltButton(on, "SellAll", "", 25, Inside, Top + High - 116f, InsideWide, 60f, out _sellAllLabel);
            _sellAll.onClick.AddListener(() => SellAllClicked?.Invoke());

            // Right: the stash. A ware dropped on it is bought.
            HubLayout.StashPanel(on, stashRows * Cell);
            _stashNote = HubLayout.StashNote(on);
            _stash = new ItemGrid(on, "ShopStash", HubLayout.StashLeft, HubLayout.StashTop, stashColumns, stashRows, Cell, tip);
            _stash.Clicked += i => SellClicked?.Invoke(i);
            _stash.Sent += i => SellStackDropped?.Invoke(i);
            _stash.Received += (from, i, col, row, turned) => { if (from == _wares) BuyItemClicked?.Invoke(i); };
            _stash.Moved += (i, col, row, turned) => StashMoved?.Invoke(i, col, row, turned);
            _panel.gameObject.SetActive(false);
        }

        // A picture in the middle of a place, sized by InventoryScreen.FitIcon.
        private static Image Picture(RectTransform place)
        {
            Image picture = UiKit.MakeImage(place, "Icon", Color.white);
            picture.preserveAspect = true;
            var middle = new Vector2(0.5f, 0.5f);
            UiKit.Anchor(picture.rectTransform, middle, Vector2.zero, Vector2.one, middle);
            return picture;
        }

        // One row of a board, `high` high, with a tile of `tile` (0 = none) for the item it is about. A low one has all in one line.
        private static Row MakeRow(RectTransform on, string name, float y, float high, float tile, int size, bool button)
        {
            var row = new Row();
            if (button)
            {
                row.Button = MenuKit.PlainButton(on, name, "", 20, Inside, y, InsideWide, high, out _);
                row.Root = (RectTransform)row.Button.transform;
            }
            else
            {
                row.Root = MenuKit.Empty(on, name);
                MenuKit.Place(row.Root, Inside, y, InsideWide, high);
            }
            float left = button ? 16f : 0f, right = InsideWide - left;
            if (tile > 0f)
            {
                row.Tile = MenuKit.MakePlace(row.Root, "Tile", left, (high - tile) * 0.5f, tile, tile);
                row.Tile.sprite = MenuArt.Tile;
                row.Line = row.Tile.transform.Find("Line").GetComponent<Image>();
                row.Icon = Picture(row.Tile.rectTransform);
                left += tile + (high > 100f ? 20f : 14f);
            }
            bool low = high < 60f;
            float line = size * 1.5f, top = low ? (high - line) * 0.5f : 7f;
            row.Title = MenuKit.Heading(row.Root, "Title", "", size, MenuKit.Bright, left, top, right - left, spaced: 0.5f);
            row.Price = MenuKit.Words(row.Root, "Price", "", 19, MenuKit.Gold, right - 260f, low ? top + 1f : high > 100f ? high - 41f : top + 4f, 260f, TextAnchor.MiddleRight);
            row.Text = MenuKit.Words(row.Root, "Text", "", 18, MenuKit.Body, left, top + line + 1f, right - left);
            row.Have = MenuKit.Words(row.Root, "Have", "", 18, MenuKit.Quiet, low ? right - 330f : left, low ? top + 2f : high - 40f, low ? 200f : right - left, low ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            row.Root.gameObject.SetActive(false);
            return row;
        }

        /// <summary>Shows or hides the page.</summary>
        public void SetOpen(bool open) => _panel.gameObject.SetActive(open);

        /// <summary>Updates the merchants, the board and the stash.</summary>
        public void Show(ShopView v)
        {
            _kind = v.Kind;
            for (int i = 0; i < MaxMerchants; i++)
            {
                bool shown = v.Merchants != null && i < v.Merchants.Length;
                _cards[i].gameObject.SetActive(shown);
                if (!shown) continue;
                MerchantCard m = v.Merchants[i];
                MenuKit.Mark(_cards[i], m.Selected, true);
                (_cardNames[i].text, _cardTitles[i].text) = (m.Name, m.Title);
                _cardNames[i].color = m.Selected ? MenuKit.Bright : MenuKit.Idle;
                _cardSigns[i].sprite = m.Sign;
                _cardSigns[i].enabled = m.Sign != null;
                InventoryScreen.FitIcon(_cardSigns[i].rectTransform, m.Sign, 78f);
            }

            (_name.text, _title.text, _greeting.text) = (v.Name, v.Title, v.Greeting);
            bool wares = v.Kind == MerchantKind.Wares, fence = v.Kind == MerchantKind.Fence;
            _wares.Root.gameObject.SetActive(wares);
            _wares.Show(wares ? v.Wares : null);
            Fill(_unlocks, v.Kind == MerchantKind.Trainer ? v.Unlocks : null);
            Fill(_quests, v.Kind == MerchantKind.Quests ? v.Quests : null);
            Fill(_prices, fence ? v.Prices : null);
            _sellAll.gameObject.SetActive(fence);
            _sellAll.interactable = v.CanSellAll;
            _sellAllLabel.text = v.SellAllText;
            _hint.text = wares ? "Click a ware to buy it, or drag it to your stash." : fence ? "Click treasure or armour to sell one, drag it here to sell all of its kind." : "";

            _stash.Show(v.Stash);
            _stashNote.text = v.StashNote;
        }

        private static void Fill(Row[] rows, ShopRow[] views)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                Row row = rows[i];
                bool shown = views != null && i < views.Length;
                row.Root.gameObject.SetActive(shown);
                if (!shown) continue;
                ShopRow view = views[i];
                bool lit = view.Enabled || row.Button == null;
                if (row.Button != null) MenuKit.Mark(row.Button, false, view.Enabled);
                row.Title.text = view.Title;
                row.Title.color = view.Enabled ? MenuKit.Bright : row.Button == null ? MenuKit.Body : MenuKit.Idle;
                row.Text.text = view.Text ?? "";
                row.Text.color = lit ? MenuKit.Body : MenuKit.Quiet;
                row.Have.text = view.Have ?? "";
                row.Have.color = view.Enabled ? MenuKit.Body : MenuKit.Quiet;
                row.Price.text = view.Price ?? "";
                row.Price.color = view.Enabled ? MenuKit.Gold : MenuKit.Of(0x9A8450);
                if (row.Tile == null) continue;
                row.Tile.gameObject.SetActive(view.Icon != null);
                MenuKit.TileColours(view.Look, out Color light, out Color line, out _);
                (row.Tile.color, row.Line.color) = (light, line);
                row.Icon.sprite = view.Icon;
                InventoryScreen.FitIcon(row.Icon.rectTransform, view.Icon, row.Tile.rectTransform.sizeDelta.x - 6f);
            }
        }
    }
}
