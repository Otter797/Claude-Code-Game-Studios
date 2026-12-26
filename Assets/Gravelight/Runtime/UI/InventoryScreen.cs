using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// The inventory screen (Tab or I, or Select on a gamepad) during a raid: the gear brought from
    /// the stash, the loot found so far with what the shop pays for it, and what the haul is worth.
    /// Display only. The world does not stop while it is open: the player stands still, and a blow
    /// closes it.
    /// </summary>
    public sealed class InventoryScreen : MonoBehaviour
    {
        [SerializeField] private FighterController _player;
        [SerializeField] private RaidSession _raid;
        [SerializeField] private RaidConfig _config;
        [SerializeField] private ShopConfig _shop;
        [SerializeField] private PauseMenu _pause;

        private const int Columns = 4, Rows = 3;
        private const float SlotSize = 104f, ColumnPitch = 128f, RowPitch = 152f;
        private const float RefreshSeconds = 0.2f;
        private static readonly Color Ivory = new Color(0.9f, 0.88f, 0.8f);
        private static readonly Color Dim = new Color(0.62f, 0.58f, 0.5f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.35f);

        private sealed class Slot
        {
            public Image Icon;
            public Text Letters, Count, Caption;
        }

        private readonly ScriptedFighterInput _idle = new ScriptedFighterInput();
        private readonly List<Slot> _gearSlots = new List<Slot>(), _lootSlots = new List<Slot>();
        private readonly Dictionary<string, TreasureItem> _treasures = new Dictionary<string, TreasureItem>();
        private Dictionary<string, int> _prices;
        private RectTransform _panel;
        private Text _gold, _worth, _lootEmpty;
        private IFighterInput _savedInput;
        private float _refreshIn;

        /// <summary>True while the screen is open.</summary>
        public bool IsOpen => _panel != null && _panel.gameObject.activeSelf;
        /// <summary>Names shown under the gear slots, in order (for tests).</summary>
        public IReadOnlyList<string> GearShown => _gearShown;
        /// <summary>Names shown under the loot slots, in order (for tests).</summary>
        public IReadOnlyList<string> LootShown => _lootShown;
        /// <summary>The haul's worth as last shown, gold (for tests).</summary>
        public int WorthShown { get; private set; }

        private readonly List<string> _gearShown = new List<string>(), _lootShown = new List<string>();

        /// <summary>Wires the screen to the player, the raid, and the configs that name and price items.</summary>
        public void Configure(FighterController player, RaidSession raid, RaidConfig config, ShopConfig shop, PauseMenu pause)
        {
            _player = player;
            _raid = raid;
            _config = config;
            _shop = shop;
            _pause = pause;
        }

        private void Start()
        {
            if (_config != null && _config.LooseTreasures != null)
                foreach (TreasureItem t in _config.LooseTreasures)
                    if (!string.IsNullOrEmpty(t.ItemId)) _treasures[t.ItemId] = t;
            _prices = _shop != null ? _shop.TreasurePrices() : new Dictionary<string, int>();
            BuildUi();
            if (_player != null) _player.OnHitReceived += HandleHit;
        }

        private void OnDestroy()
        {
            if (_player != null) _player.OnHitReceived -= HandleHit;
        }

        private void HandleHit(DamageResult result)
        {
            if (result.Outcome != HitOutcome.NoEffect) Close();
        }

        private void Update()
        {
            if (_panel == null) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            Mouse mouse = Mouse.current;
            bool toggle = (kb != null && (kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame))
                || (pad != null && pad.selectButton.wasPressedThisFrame);
            bool leave = (kb != null && kb.escapeKey.wasPressedThisFrame) || (mouse != null && mouse.rightButton.wasPressedThisFrame)
                || (pad != null && pad.buttonEast.wasPressedThisFrame);

            if (IsOpen)
            {
                if (toggle || leave || !MayStayOpen) { Close(); return; }
                _refreshIn -= Time.unscaledDeltaTime;
                if (_refreshIn <= 0f) Refresh();
            }
            else if (toggle) Open();
        }

        private bool MayStayOpen =>
            _raid != null && _raid.CurrentPhase == RaidSession.Phase.Raid && _raid.Carry != null
            && (_player == null || !_player.IsDead) && (_pause == null || !_pause.IsOpen);

        /// <summary>Opens the screen if a raid is under way and nothing else is up (also used by tests).</summary>
        /// <returns>True when it is open afterwards.</returns>
        public bool Open()
        {
            if (_panel == null) return false;
            if (IsOpen) return true;
            if (!MayStayOpen || !_raid.CanPause) return false;
            _panel.gameObject.SetActive(true);
            _raid.InventoryOpen = true;
            if (_player != null && _player.CurrentInput != _idle)
            {
                _savedInput = _player.CurrentInput;
                _player.SetInput(_idle);
            }
            Refresh();
            return true;
        }

        /// <summary>Closes the screen and gives the player their controls back.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            _panel.gameObject.SetActive(false);
            if (_raid != null) _raid.InventoryOpen = false;
            if (_player != null && _savedInput != null && _player.CurrentInput == _idle) _player.SetInput(_savedInput);
            _savedInput = null;
        }

        private void Refresh()
        {
            _refreshIn = RefreshSeconds;
            RaidCarry carry = _raid.Carry;
            Fill(_gearSlots, InventoryList.Gear(carry), _gearShown);
            List<InventoryEntry> loot = InventoryList.Loot(carry, _prices);
            Fill(_lootSlots, loot, _lootShown);
            _lootEmpty.enabled = loot.Count == 0;
            WorthShown = InventoryList.HaulValue(carry, _prices);
            _gold.text = $"<color=#FFD15A>{carry.LootGold}</color> gold found";
            _worth.text = $"Worth <color=#FFD15A>{WorthShown} gold</color> if you get out";
        }

        private void Fill(List<Slot> slots, List<InventoryEntry> entries, List<string> shown)
        {
            shown.Clear();
            for (int i = 0; i < slots.Count; i++)
            {
                Slot slot = slots[i];
                bool used = i < entries.Count;
                slot.Icon.enabled = slot.Letters.enabled = slot.Count.enabled = slot.Caption.enabled = false;
                if (!used) continue;
                InventoryEntry e = entries[i];
                string name = NameOf(e.ItemId);
                shown.Add(name);
                Sprite icon = _config != null ? _config.IconFor(e.ItemId) : null;
                if (icon == null) icon = ItemArt.Icon(e.ItemId);
                slot.Icon.enabled = icon != null;
                slot.Icon.sprite = icon;
                FitIcon(slot.Icon.rectTransform, icon, SlotSize - 12f);
                slot.Letters.enabled = icon == null;
                slot.Letters.text = name.Length > 1 ? name.Substring(0, 2) : name;
                slot.Count.enabled = e.Count > 1;
                slot.Count.text = "x" + e.Count;
                slot.Caption.enabled = true;
                slot.Caption.text = e.UnitValue > 0 ? $"{name}\n<color=#FFD15A>{e.TotalValue} gold</color>" : name;
            }
        }

        /// <summary>
        /// Sizes a picture to a square slot <paramref name="box"/> wide. A long one (a sword's 4 x 1
        /// picture) lies corner to corner, so it is drawn as large as the slot allows instead of as a thin
        /// strip across its middle.
        /// </summary>
        public static void FitIcon(RectTransform icon, Sprite sprite, float box)
        {
            float aspect = sprite != null && sprite.rect.height > 0f ? sprite.rect.width / sprite.rect.height : 1f;
            if (aspect < 1.6f)
            {
                icon.sizeDelta = new Vector2(box, box);
                icon.localRotation = Quaternion.identity;
                return;
            }
            // Turned 45 degrees, a length x height picture spans (length + height) / 1.41 each way.
            float length = box * 1.41f / (1f + 1f / aspect);
            icon.sizeDelta = new Vector2(length, length / aspect);
            icon.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        private string NameOf(string itemId)
        {
            if (_treasures.TryGetValue(itemId, out TreasureItem t) && !string.IsNullOrEmpty(t.DisplayName)) return t.DisplayName;
            if (string.IsNullOrEmpty(itemId)) return "";
            string s = itemId.Replace('_', ' ');
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        private void BuildUi()
        {
            const int width = 1200, height = 720;
            RectTransform root = UiKit.MakeCanvas(transform, "InventoryCanvas", 250);
            Image veil = UiKit.MakeImage(root, "InventoryPanel", new Color(0f, 0f, 0f, 0.6f));
            _panel = veil.rectTransform;
            UiKit.Stretch(_panel);

            Image board = UiSkin.Apply(UiKit.MakeImage(_panel, "Board", Color.white), UiSkin.Panel);
            var centre = new Vector2(0.5f, 0.5f);
            UiKit.Anchor(board.rectTransform, centre, Vector2.zero, new Vector2(width, height), centre);
            RectTransform b = board.rectTransform;

            Label(b, "Title", 34, TextAnchor.MiddleLeft, Ivory, new Vector2(-550f, 305f), 500f, FontStyle.Bold).text = "INVENTORY";
            _gold = Label(b, "Gold", 24, TextAnchor.MiddleRight, Ivory, new Vector2(300f, 305f), 500f);

            Label(b, "GearTitle", 22, TextAnchor.MiddleLeft, Ivory, new Vector2(-550f, 245f), 500f, FontStyle.Bold).text = "GEAR";
            Label(b, "LootTitle", 22, TextAnchor.MiddleLeft, Ivory, new Vector2(50f, 245f), 500f, FontStyle.Bold).text = "LOOT";
            UiKit.Anchor(UiKit.MakeImage(b, "Divider", new Color(0f, 0f, 0f, 0.55f)).rectTransform, centre, new Vector2(0f, -30f), new Vector2(3f, 520f), centre);

            BuildGrid(b, -550f, _gearSlots, "Gear");
            BuildGrid(b, 50f, _lootSlots, "Loot");
            _lootEmpty = Label(b, "LootEmpty", 18, TextAnchor.MiddleCenter, Dim, new Vector2(300f, -30f), 460f);
            _lootEmpty.text = "Nothing yet.";

            _worth = Label(b, "Worth", 24, TextAnchor.MiddleLeft, Ivory, new Vector2(-550f, -312f), 600f);
            Label(b, "Risk", 18, TextAnchor.MiddleRight, new Color(0.85f, 0.45f, 0.38f), new Vector2(300f, -312f), 500f).text = "Die, and all of it is lost.";

            _panel.gameObject.SetActive(false);
        }

        // A grid of slots whose left edge is at `left`, from the board's centre.
        private static void BuildGrid(RectTransform board, float left, List<Slot> slots, string prefix)
        {
            var centre = new Vector2(0.5f, 0.5f);
            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
            {
                var at = new Vector2(left + SlotSize * 0.5f + col * ColumnPitch, 150f - row * RowPitch);
                Image frame = UiKit.MakeImage(board, prefix + "Slot" + slots.Count, Color.white);
                frame.sprite = InventoryArt.Slot;
                UiKit.Anchor(frame.rectTransform, centre, at, new Vector2(SlotSize, SlotSize), centre);

                var slot = new Slot();
                slot.Icon = UiKit.MakeImage(frame.rectTransform, "Icon", Color.white);
                slot.Icon.preserveAspect = true;
                UiKit.Anchor(slot.Icon.rectTransform, centre, Vector2.zero, new Vector2(SlotSize - 12f, SlotSize - 12f), centre);
                slot.Letters = UiKit.MakeText(frame.rectTransform, "Letters", 34, TextAnchor.MiddleCenter, new Color(0.45f, 0.43f, 0.4f));
                UiKit.Stretch(slot.Letters.rectTransform);
                slot.Letters.fontStyle = FontStyle.Bold;
                slot.Count = UiKit.MakeText(frame.rectTransform, "Count", 20, TextAnchor.LowerRight, Ivory);
                slot.Count.font = UiSkin.PlainFont;    // number badges stay plain, to read at a glance
                UiKit.Stretch(slot.Count.rectTransform);
                slot.Count.rectTransform.offsetMin = new Vector2(8f, 6f);
                slot.Count.rectTransform.offsetMax = new Vector2(-9f, -6f);
                slot.Count.fontStyle = FontStyle.Bold;
                slot.Caption = UiKit.MakeText(board, prefix + "Caption" + slots.Count, 15, TextAnchor.UpperCenter, Ivory);
                UiKit.Anchor(slot.Caption.rectTransform, centre, at + new Vector2(0f, -SlotSize * 0.5f - 4f), new Vector2(ColumnPitch - 4f, 40f), new Vector2(0.5f, 1f));
                slots.Add(slot);
            }
        }

        private static Text Label(RectTransform parent, string name, int size, TextAnchor align, Color color, Vector2 at, float width, FontStyle style = FontStyle.Normal)
        {
            Text text = UiKit.MakeText(parent, name, size, align, color);
            bool right = align == TextAnchor.MiddleRight, mid = align == TextAnchor.MiddleCenter;
            var pivot = new Vector2(right ? 1f : mid ? 0.5f : 0f, 0.5f);
            UiKit.Anchor(text.rectTransform, new Vector2(0.5f, 0.5f), right ? at + new Vector2(width * 0.5f, 0f) : at, new Vector2(width, 40f), pivot);
            text.fontStyle = style;
            return text;
        }
    }
}
