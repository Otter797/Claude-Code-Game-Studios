using System;
using Gravelight.Config;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>One text row on a merchant's board (an unlock or a quest): its label, a picture, and whether it can be clicked.</summary>
    public struct ShopRow
    {
        public string Text;
        public bool Enabled;
        /// <summary>A picture beside the text (a quest's item); null for none.</summary>
        public Sprite Icon;
    }

    /// <summary>One merchant's card in the list.</summary>
    public struct MerchantCard
    {
        public string Name, Title;
        public Sprite Sign;
        public bool Selected;
    }

    /// <summary>Everything the merchants screen shows.</summary>
    public struct ShopView
    {
        public MerchantCard[] Merchants;
        /// <summary>The chosen merchant's kind, which decides what their board shows.</summary>
        public MerchantKind Kind;
        /// <summary>The chosen merchant's name and title, and their line.</summary>
        public string Header, Greeting;
        /// <summary>Wares merchants: what they sell, as blocks with the price in the note.</summary>
        public PackSlot[] Wares;
        /// <summary>The player's stash, as blocks (treasure enabled at the fence).</summary>
        public PackSlot[] Stash;
        public string StashHeader;
        /// <summary>The trainer's unlocks.</summary>
        public ShopRow[] Unlocks;
        /// <summary>The watch's quests.</summary>
        public ShopRow[] Quests;
        /// <summary>The fence's prices, one line each.</summary>
        public string PriceList;
        public bool CanSellAll;
        public string SellAllText;
    }

    /// <summary>
    /// The merchants between raids (display only): a card per merchant on the left, the chosen
    /// merchant's board in the middle (wares, the fence's prices, the trainer's unlocks or the
    /// watch's quests), and the stash on the right. Buy by clicking a ware or dragging it onto the
    /// stash; sell treasure at the fence by clicking it in the stash (one) or dragging it onto the
    /// fence's board (the whole stack). It raises events; the raid session applies them and calls
    /// <see cref="Show"/> again.
    /// </summary>
    public sealed class ShopScreen
    {
        /// <summary>Most merchant cards shown.</summary>
        public const int MaxMerchants = 5;
        private const int WareColumns = 8, WareRows = 6;
        private const int UnlockRows = 8;
        private const int QuestRows = 3;
        private const float Cell = 62f;
        private static readonly Vector2 CardBoard = new Vector2(-770f, 16f), CardBoardSize = new Vector2(340f, 692f);
        private static readonly Vector2 DealBoard = new Vector2(-300f, 16f), DealBoardSize = new Vector2(560f, 692f);
        private static readonly Vector2 StashBoard = new Vector2(480f, 16f), StashBoardSize = new Vector2(860f, 692f);
        private const float BoardTop = 362f;
        private static readonly Color RowColor = new Color(0.17f, 0.17f, 0.21f, 1f);
        private static readonly Color DisabledColor = new Color(0.09f, 0.09f, 0.11f, 1f);
        private static readonly Color SelectedColor = new Color(0.72f, 0.55f, 0.18f, 1f);

        private readonly RectTransform _panel;
        private readonly Button[] _cards = new Button[MaxMerchants];
        private readonly Text[] _cardLabels = new Text[MaxMerchants];
        private readonly Image[] _cardSigns = new Image[MaxMerchants];
        private readonly Text _header, _greeting, _priceList, _stashHeader, _fenceHint;
        private readonly ItemGrid _wares, _stash;
        private readonly Image _dealBoard;
        private readonly Button[] _unlocks = new Button[UnlockRows];
        private readonly Text[] _unlockLabels = new Text[UnlockRows];
        private readonly Button[] _quests = new Button[QuestRows];
        private readonly Text[] _questLabels = new Text[QuestRows];
        private readonly Image[] _questIcons = new Image[QuestRows];
        private readonly Button _sellAll;
        private readonly Text _sellAllLabel;
        private MerchantKind _kind;

        /// <summary>A merchant's card was clicked (index into the shown merchants).</summary>
        public event Action<int> MerchantClicked;
        /// <summary>A ware was clicked or dragged onto the stash (index into the shown wares).</summary>
        public event Action<int> BuyItemClicked;
        /// <summary>An unlock row was clicked (index into the shown unlocks).</summary>
        public event Action<int> BuyUnlockClicked;
        /// <summary>A stash item was clicked (index into the shown stash): sell one at the fence.</summary>
        public event Action<int> SellClicked;
        /// <summary>A stash item was dragged onto the fence's board (index into the shown stash): sell them all.</summary>
        public event Action<int> SellStackDropped;
        /// <summary>Sell every treasure.</summary>
        public event Action SellAllClicked;
        /// <summary>A stash item was moved within the stash (index into the shown stash, then its new top-left cell).</summary>
        public event Action<int, int, int> StashMoved;
        /// <summary>A quest was clicked (index into the shown quests).</summary>
        public event Action<int> QuestClicked;

        /// <summary>True while the screen is open.</summary>
        public bool IsOpen => _panel.gameObject.activeSelf;

        /// <summary>The chosen merchant's wares (for tests).</summary>
        public ItemGrid Wares => _wares;
        /// <summary>The stash grid (for tests).</summary>
        public ItemGrid Stash => _stash;
        /// <summary>The merchant card at <paramref name="index"/> (for tests and gamepad selection).</summary>
        public Button Card(int index) => _cards[index];

        /// <summary>Builds the screen inside <paramref name="parent"/> (hidden); the stash's size in cells.</summary>
        public ShopScreen(RectTransform parent, int stashColumns, int stashRows)
        {
            _panel = UiKit.MakeBackdrop(parent, "ShopPanel").rectTransform;
            var c = new Vector2(0.5f, 0.5f);
            UiKit.MakeTitle(_panel, "MERCHANTS", 425f);
            var tip = new ItemTooltip(_panel);

            // Left: the merchants.
            HubLayout.Board(_panel, "CardBoard", CardBoard, CardBoardSize);
            for (int i = 0; i < MaxMerchants; i++)
            {
                int index = i;
                _cards[i] = UiKit.MakeButton(_panel, "Merchant" + i, c, new Vector2(CardBoard.x, 270f - 128f * i), new Vector2(CardBoardSize.x - 40f, 118f), 20, out _cardLabels[i]);
                _cards[i].onClick.AddListener(() => MerchantClicked?.Invoke(index));
                var rt = (RectTransform)_cards[i].transform;
                Image well = UiKit.MakeImage(rt, "Sign", Color.white);
                well.sprite = InventoryArt.Slot;
                UiKit.Anchor(well.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(98f, 98f), new Vector2(0f, 0.5f));
                _cardSigns[i] = UiKit.MakeImage(well.rectTransform, "Icon", Color.white);
                _cardSigns[i].preserveAspect = true;
                UiKit.Anchor(_cardSigns[i].rectTransform, c, Vector2.zero, new Vector2(90f, 90f), c);
                _cardLabels[i].alignment = TextAnchor.MiddleLeft;
                _cardLabels[i].rectTransform.offsetMin = new Vector2(120f, 4f);
            }

            // Middle: the chosen merchant's board. Treasure dropped on it sells at the fence.
            _dealBoard = HubLayout.Board(_panel, "DealBoard", DealBoard, DealBoardSize);
            _dealBoard.raycastTarget = true;
            ItemGrid.MakeDropTarget(_dealBoard.rectTransform, (from, i) => { if (from == _stash && _kind == MerchantKind.Fence) SellStackDropped?.Invoke(i); });
            _header = UiKit.MakeText(_panel, "MerchantName", 28, TextAnchor.MiddleCenter, UiSkin.Brass);
            UiKit.Anchor(_header.rectTransform, c, new Vector2(DealBoard.x, BoardTop - 34f), new Vector2(DealBoardSize.x - 40f, 36f), c);
            _greeting = UiKit.MakeText(_panel, "Greeting", 17, TextAnchor.MiddleCenter, UiSkin.Dim);
            _greeting.fontStyle = FontStyle.Italic;
            _greeting.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.Anchor(_greeting.rectTransform, c, new Vector2(DealBoard.x, BoardTop - 70f), new Vector2(DealBoardSize.x - 60f, 30f), c);
            float dealLeft = DealBoard.x - WareColumns * Cell * 0.5f;
            _wares = new ItemGrid(_panel, "Ware", new Vector2(dealLeft, 266f), WareColumns, WareRows, Cell, tip);
            _wares.Clicked += i => BuyItemClicked?.Invoke(i);

            for (int i = 0; i < UnlockRows; i++)
            {
                int index = i;
                _unlocks[i] = UiKit.MakeButton(_panel, "Unlock" + i, c, new Vector2(DealBoard.x, 236f - 54f * i), new Vector2(DealBoardSize.x - 60f, 46f), 18, out _unlockLabels[i]);
                _unlocks[i].onClick.AddListener(() => BuyUnlockClicked?.Invoke(index));
            }
            for (int i = 0; i < QuestRows; i++)
            {
                int index = i;
                _quests[i] = UiKit.MakeButton(_panel, "Quest" + i, c, new Vector2(DealBoard.x, 180f - 172f * i), new Vector2(DealBoardSize.x - 60f, 160f), 17, out _questLabels[i]);
                _quests[i].onClick.AddListener(() => QuestClicked?.Invoke(index));
                var rt = (RectTransform)_quests[i].transform;
                // The item the quest wants, in a recess on the left.
                Image well = UiKit.MakeImage(rt, "Well", Color.white);
                well.sprite = InventoryArt.Slot;
                UiKit.Anchor(well.rectTransform, new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(110f, 110f), new Vector2(0f, 0.5f));
                _questIcons[i] = UiKit.MakeImage(well.rectTransform, "Icon", Color.white);
                _questIcons[i].preserveAspect = true;
                UiKit.Anchor(_questIcons[i].rectTransform, c, Vector2.zero, new Vector2(100f, 100f), c);
                _questLabels[i].alignment = TextAnchor.MiddleLeft;
            }

            _fenceHint = UiKit.MakeText(_panel, "FenceHint", 18, TextAnchor.UpperCenter, UiSkin.Ivory);
            _fenceHint.horizontalOverflow = HorizontalWrapMode.Wrap;
            _fenceHint.text = "Drag treasure here to sell the whole stack,\nor click one in your stash to sell one.";
            UiKit.Anchor(_fenceHint.rectTransform, c, new Vector2(DealBoard.x, 262f), new Vector2(DealBoardSize.x - 60f, 60f), new Vector2(0.5f, 1f));
            _priceList = UiKit.MakeText(_panel, "PriceList", 18, TextAnchor.UpperLeft, UiSkin.Ivory);
            UiKit.Anchor(_priceList.rectTransform, c, new Vector2(DealBoard.x - DealBoardSize.x * 0.5f + 50f, 180f), new Vector2(DealBoardSize.x - 100f, 380f), new Vector2(0f, 1f));
            _sellAll = UiKit.MakeButton(_panel, "SellAll", c, new Vector2(DealBoard.x, -270f), new Vector2(DealBoardSize.x - 60f, 56f), 21, out _sellAllLabel);
            _sellAll.onClick.AddListener(() => SellAllClicked?.Invoke());

            // Right: the stash. A ware dropped on it is bought.
            HubLayout.Board(_panel, "StashBoard", StashBoard, StashBoardSize);
            _stashHeader = HubLayout.Header(_panel, "YOUR STASH", BoardTop - 32f, StashBoard.x, StashBoardSize.x - 40f);
            _stash = new ItemGrid(_panel, "ShopStash", new Vector2(StashBoard.x - stashColumns * Cell * 0.5f, 300f), stashColumns, stashRows, Cell, tip);
            _stash.Clicked += i => SellClicked?.Invoke(i);
            _stash.Received += (from, i, col, row) => { if (from == _wares) BuyItemClicked?.Invoke(i); };
            _stash.Moved += (i, col, row) => StashMoved?.Invoke(i, col, row);

            Text keys = UiKit.MakeText(_panel, "Keys", 18, TextAnchor.MiddleCenter, UiSkin.Dim);
            keys.text = "Click a merchant to deal with them  ·  Click or drag a ware to buy it  ·  Keys: 1-5 merchant, Tab next screen, Esc back";
            UiKit.Anchor(keys.rectTransform, c, new Vector2(0f, -440f), new Vector2(1700f, 30f), c);
            _panel.gameObject.SetActive(false);
        }

        /// <summary>Shows or hides the screen.</summary>
        public void SetOpen(bool open) => _panel.gameObject.SetActive(open);

        /// <summary>Updates every card, board and grid.</summary>
        public void Show(ShopView v)
        {
            _kind = v.Kind;
            for (int i = 0; i < MaxMerchants; i++)
            {
                bool shown = v.Merchants != null && i < v.Merchants.Length;
                _cards[i].gameObject.SetActive(shown);
                if (!shown) continue;
                MerchantCard m = v.Merchants[i];
                _cards[i].GetComponent<Image>().color = m.Selected ? SelectedColor : RowColor;
                _cardLabels[i].text = $"<size=24><b>{m.Name}</b></size>\n<color=#{(m.Selected ? "F4E8C8" : "A89E88")}>{m.Title}</color>";
                _cardSigns[i].sprite = m.Sign;
                _cardSigns[i].enabled = m.Sign != null;
                // A long item (a sword) lies corner to corner across the square well, so it is not a sliver.
                bool longSign = m.Sign != null && m.Sign.rect.width >= 2f * m.Sign.rect.height;
                _cardSigns[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, longSign ? 45f : 0f);
                _cardSigns[i].rectTransform.sizeDelta = longSign ? new Vector2(122f, 122f) : new Vector2(90f, 90f);
            }

            _header.text = v.Header;
            _greeting.text = v.Greeting;
            bool wares = v.Kind == MerchantKind.Wares, fence = v.Kind == MerchantKind.Fence;
            _wares.Root.gameObject.SetActive(wares);
            _wares.Show(wares ? v.Wares : null);
            Fill(_unlocks, _unlockLabels, v.Kind == MerchantKind.Trainer ? v.Unlocks : null);
            Fill(_quests, _questLabels, v.Kind == MerchantKind.Quests ? v.Quests : null);
            for (int i = 0; i < _questIcons.Length; i++)
            {
                bool shown = v.Kind == MerchantKind.Quests && v.Quests != null && i < v.Quests.Length && v.Quests[i].Icon != null;
                _questIcons[i].transform.parent.gameObject.SetActive(shown);
                if (shown) _questIcons[i].sprite = v.Quests[i].Icon;
                _questLabels[i].rectTransform.offsetMin = new Vector2(shown ? 140f : 12f, 4f);
            }
            _fenceHint.gameObject.SetActive(fence);
            _priceList.gameObject.SetActive(fence);
            _priceList.text = v.PriceList;
            _sellAll.gameObject.SetActive(fence);
            _sellAll.interactable = v.CanSellAll;
            _sellAll.GetComponent<Image>().color = v.CanSellAll ? new Color(0.55f, 0.42f, 0.12f) : DisabledColor;
            _sellAllLabel.text = v.SellAllText;

            _stash.Show(v.Stash);
            if (!string.IsNullOrEmpty(v.StashHeader)) _stashHeader.text = v.StashHeader;
        }

        private static void Fill(Button[] buttons, Text[] labels, ShopRow[] rows)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                bool shown = rows != null && i < rows.Length;
                buttons[i].gameObject.SetActive(shown);
                if (!shown) continue;
                buttons[i].interactable = rows[i].Enabled;
                buttons[i].GetComponent<Image>().color = rows[i].Enabled ? RowColor : DisabledColor;
                labels[i].text = rows[i].Enabled ? rows[i].Text : $"<color=#777777>{rows[i].Text}</color>";
            }
        }
    }
}
