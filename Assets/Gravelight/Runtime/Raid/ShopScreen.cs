using System;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>One shop row: its label and whether it can be clicked.</summary>
    public struct ShopRow
    {
        public string Text;
        public bool Enabled;
    }

    /// <summary>Everything the shop screen shows.</summary>
    public struct ShopView
    {
        public string Header;
        public ShopRow[] Items;
        public ShopRow[] Unlocks;
        public ShopRow[] Sell;
        public bool CanSellAll;
        public string SellAllText;
    }

    /// <summary>
    /// The shop between raids (build step 7), display only: buy items, buy skill and perk unlocks
    /// for the chosen class, sell treasure. It raises click events; the raid session applies them
    /// and calls <see cref="Show"/> again.
    /// </summary>
    public sealed class ShopScreen
    {
        private const int ItemRows = 14;
        private const int UnlockRows = 8;
        private const int SellRows = 10;
        private static readonly Color RowColor = new Color(0.17f, 0.17f, 0.21f, 1f);
        private static readonly Color DisabledColor = new Color(0.09f, 0.09f, 0.11f, 1f);

        private readonly RectTransform _panel;
        private readonly Text _header;
        private readonly Button[] _items = new Button[ItemRows];
        private readonly Text[] _itemLabels = new Text[ItemRows];
        private readonly Button[] _unlocks = new Button[UnlockRows];
        private readonly Text[] _unlockLabels = new Text[UnlockRows];
        private readonly Button[] _sell = new Button[SellRows];
        private readonly Text[] _sellLabels = new Text[SellRows];
        private readonly Button _sellAll;
        private readonly Text _sellAllLabel;

        /// <summary>An item row was clicked (index into the shown items).</summary>
        public event Action<int> BuyItemClicked;
        /// <summary>An unlock row was clicked (index into the shown unlocks).</summary>
        public event Action<int> BuyUnlockClicked;
        /// <summary>A treasure row was clicked (index into the shown treasure).</summary>
        public event Action<int> SellClicked;
        /// <summary>Sell every treasure.</summary>
        public event Action SellAllClicked;
        /// <summary>Back to the stash.</summary>
        public event Action CloseClicked;

        /// <summary>True while the shop is open.</summary>
        public bool IsOpen => _panel.gameObject.activeSelf;

        /// <summary>Builds the shop panel inside <paramref name="parent"/> (hidden).</summary>
        public ShopScreen(RectTransform parent)
        {
            Image bg = UiKit.MakeImage(parent, "ShopPanel", new Color(0.02f, 0.02f, 0.03f, 1f));
            _panel = bg.rectTransform;
            UiKit.Stretch(_panel);
            bg.raycastTarget = true;
            Vector2 c = new Vector2(0.5f, 0.5f);

            _header = UiKit.MakeText(_panel, "Header", 46, TextAnchor.MiddleCenter, Color.white);
            UiKit.Anchor(_header.rectTransform, c, new Vector2(0f, 450f), new Vector2(1400f, 70f), c);

            Column(_panel, "BUY", -580f);
            Column(_panel, "UNLOCK SKILLS AND PERKS", 0f);
            Column(_panel, "SELL TREASURE", 580f);
            Rows(_items, _itemLabels, -580f, i => BuyItemClicked?.Invoke(i));
            Rows(_unlocks, _unlockLabels, 0f, i => BuyUnlockClicked?.Invoke(i));
            Rows(_sell, _sellLabels, 580f, i => SellClicked?.Invoke(i));

            _sellAll = UiKit.MakeButton(_panel, "SellAll", c, new Vector2(580f, -300f), new Vector2(520f, 50f), 22, out _sellAllLabel);
            _sellAll.onClick.AddListener(() => SellAllClicked?.Invoke());

            Button close = UiKit.MakeButton(_panel, "Close", c, new Vector2(0f, -390f), new Vector2(380f, 60f), 26, out Text closeLabel);
            closeLabel.text = "Back to the stash  [Esc]";
            close.GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.25f);
            close.onClick.AddListener(() => CloseClicked?.Invoke());
            _panel.gameObject.SetActive(false);
        }

        /// <summary>Shows or hides the shop.</summary>
        public void SetOpen(bool open) => _panel.gameObject.SetActive(open);

        /// <summary>Updates every label.</summary>
        public void Show(ShopView v)
        {
            _header.text = v.Header;
            Fill(_items, _itemLabels, v.Items);
            Fill(_unlocks, _unlockLabels, v.Unlocks);
            Fill(_sell, _sellLabels, v.Sell);
            _sellAll.interactable = v.CanSellAll;
            _sellAll.GetComponent<Image>().color = v.CanSellAll ? new Color(0.55f, 0.42f, 0.12f) : DisabledColor;
            _sellAllLabel.text = v.SellAllText;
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

        private void Rows(Button[] buttons, Text[] labels, float x, Action<int> click)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i] = UiKit.MakeButton(_panel, "Row" + x + "_" + i, new Vector2(0.5f, 0.5f), new Vector2(x, 330f - 46f * i),
                    new Vector2(520f, 40f), 19, out labels[i]);
                buttons[i].onClick.AddListener(() => click(index));
            }
        }

        private static void Column(RectTransform panel, string title, float x)
        {
            Text t = UiKit.MakeText(panel, title + "Header", 24, TextAnchor.MiddleCenter, new Color(0.9f, 0.85f, 0.7f));
            t.text = title;
            UiKit.Anchor(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 380f), new Vector2(560f, 32f), new Vector2(0.5f, 0.5f));
        }
    }
}
