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
    /// The inventory (Tab or I, or Select on a gamepad) during a raid: the weapon and the bag that were brought, and what has been
    /// found so far with what it would fetch. Display only. The world does not stop while it is open: the player stands still, and a
    /// blow closes it.
    /// </summary>
    public sealed class InventoryScreen : MonoBehaviour
    {
        [SerializeField] private FighterController _player;
        [SerializeField] private RaidSession _raid;
        [SerializeField] private RaidConfig _config;
        [SerializeField] private ShopConfig _shop;
        [SerializeField] private PauseMenu _pause;

        private const float Cell = 62f, Margin = 28f, Between = 44f;
        private const int FoundRows = 6;
        private const float RefreshSeconds = 0.2f;

        private readonly ScriptedFighterInput _idle = new ScriptedFighterInput();
        private Dictionary<string, int> _prices;
        private RectTransform _panel;
        private ItemGrid _weapon, _bag, _found;
        private Text _weaponName, _worth, _gold, _nothing;
        private string _last = "";
        private IFighterInput _savedInput;
        private float _refreshIn;

        /// <summary>True while the screen is open.</summary>
        public bool IsOpen => _panel != null && _panel.gameObject.activeSelf;
        /// <summary>Names of the gear shown, in order (for tests).</summary>
        public IReadOnlyList<string> GearShown => _gearShown;
        /// <summary>Names of the loot shown, in order (for tests).</summary>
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
            bool toggle = (kb != null && (kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame))
                || (pad != null && pad.selectButton.wasPressedThisFrame);
            bool leave = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);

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
            _last = "";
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
            List<InventoryEntry> gear = InventoryList.Gear(carry), loot = InventoryList.Loot(carry, _prices);
            WorthShown = InventoryList.HaulValue(carry, _prices);

            // The grids are laid out anew only when something has changed: that hides the description the pointer may be on.
            _names.Clear();
            foreach (InventoryEntry e in gear) _names.Append(e.ItemId).Append(e.Count).Append(' ');
            _names.Append('|');
            foreach (InventoryEntry e in loot) _names.Append(e.ItemId).Append(e.Count).Append(' ');
            _names.Append(carry.LootGold);
            string now = _names.ToString();
            if (now == _last) return;
            _last = now;

            string weapon = _raid.ChosenClass != null ? _raid.ChosenClass.WeaponItemId : null;
            PackSlot[] brought = Slots(gear, _gearShown), found = Slots(loot, _lootShown);
            int held = gear.FindIndex(e => e.ItemId == weapon);
            _weapon.Show(held >= 0 ? new[] { brought[held] } : null);
            _weaponName.text = held >= 0 ? brought[held].Name : "No weapon";
            _bag.Show(System.Array.FindAll(brought, slot => held < 0 || slot.Name != brought[held].Name));
            _found.Show(found);
            _nothing.enabled = loot.Count == 0;
            var plain = System.Globalization.CultureInfo.InvariantCulture;
            _gold.text = $"<color={MenuKit.Tag(MenuKit.Gold)}>{carry.LootGold.ToString("N0", plain)}</color> gold found";
            _worth.text = $"worth <color={MenuKit.Tag(MenuKit.Gold)}>{WorthShown.ToString("N0", plain)}</color> gold if you get out";
        }

        private readonly System.Text.StringBuilder _names = new System.Text.StringBuilder();

        private PackSlot[] Slots(List<InventoryEntry> entries, List<string> shown)
        {
            shown.Clear();
            var slots = new PackSlot[entries.Count];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = _raid.GridSlot(entries[i].ItemId, entries[i].Count);
                shown.Add(slots[i].Name);
            }
            return slots;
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

        private void BuildUi()
        {
            RectTransform root = MenuKit.MakeCanvas(transform, "InventoryCanvas", 250);
            _panel = MenuKit.MakePage(root, "InventoryPanel", out RectTransform on);
            Image veil = UiKit.MakeImage(_panel, "Veil", new Color(0f, 0f, 0f, 0.8f));
            UiKit.Stretch(veil.rectTransform);
            veil.transform.SetAsFirstSibling();

            int columns = _config != null ? _config.BagColumns : 9, rows = _config != null ? _config.BagRows : 5;
            float half = columns * Cell, wide = 2f * half + Between + 2f * Margin;
            float left = (MenuKit.Width - wide) * 0.5f + Margin, right = left + half + Between;
            // The bag's foot and that of the finds are level.
            float grids = Mathf.Max(rows * Cell + Cell + 60f, FoundRows * Cell), high = 74f + grids + 66f, top = (MenuKit.Height - high) * 0.5f;
            float foot = top + 74f + grids;
            RectTransform board = MenuKit.Panel(on, "Board", left - Margin, top, wide, high);
            board.Find("Fill").GetComponent<Image>().color = MenuKit.Of(0x0D0A08, 0.995f);     // the raid's own words must not shine through
            var tip = new ItemTooltip(on);

            MenuKit.Heading(on, "GearTitle", "What you brought", 26, MenuKit.Subhead, left, top + 18f, half);
            _weapon = new ItemGrid(on, "GearWeapon", left, top + 74f, 4, 1, Cell, tip, lines: false);
            _weaponName = MenuKit.Words(on, "WeaponName", "", 21, MenuKit.Body, left + 4f * Cell + 18f, top + 74f + 15f, half - 4f * Cell - 18f);
            _bag = new ItemGrid(on, "Gear", left, foot - rows * Cell, columns, rows, Cell, tip);

            MenuKit.Heading(on, "LootTitle", "What you have found", 26, MenuKit.Subhead, right, top + 18f, half);
            _worth = MenuKit.Words(on, "Worth", "", 19, MenuKit.Body, right, top + 25f, half, TextAnchor.MiddleRight);
            _found = new ItemGrid(on, "Loot", right, foot - FoundRows * Cell, columns, FoundRows, Cell, tip);
            _nothing = MenuKit.Words(on, "Nothing", "Nothing yet.", 20, MenuKit.Quiet, right, foot - FoundRows * Cell * 0.5f - 15f, half, TextAnchor.MiddleCenter);

            MenuKit.Words(on, "Risk", "Die, and all of it is lost.", 19, MenuKit.Warning, left, foot + 20f, half);
            _gold = MenuKit.Words(on, "Gold", "", 19, MenuKit.Body, right, foot + 20f, half);
            MenuKit.Keys(on, "Keys", right + half, foot + 19f, TextAnchor.MiddleRight, "Tab", "close");
            _panel.gameObject.SetActive(false);
        }
    }
}
