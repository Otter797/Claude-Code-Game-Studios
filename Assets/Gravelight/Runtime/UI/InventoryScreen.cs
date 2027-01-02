using System.Collections.Generic;
using System.Globalization;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// The bag page of a raid (Tab or I, or Select on a gamepad; it opens by itself when something is opened): the weapon in hand and what
    /// is worn, the bag, and beside it what is being looked through, a chest or the floor before the player. A click moves a thing to the
    /// other side; it can also be dragged, and turned with R. F takes all there is. Armour is put on by dragging it to its place, with E
    /// or with the right button, and a click takes it off. What was opened shows its things one after another. The world does not stop
    /// meanwhile: the player stands still, and a blow closes the page.
    /// </summary>
    public sealed class InventoryScreen : MonoBehaviour
    {
        [SerializeField] private FighterController _player;
        [SerializeField] private RaidSession _raid;
        [SerializeField] private RaidConfig _config;
        [SerializeField] private ShopConfig _shop;
        [SerializeField] private PauseMenu _pause;

        /// <summary>So many cells of what is being looked through have room on the page.</summary>
        public const int MostColumns = 9, MostRows = 6;

        private const float Cell = 62f, Margin = 28f, Between = 44f, Head = 74f, Foot = 66f;
        private const int WeaponCells = 4;
        // Seconds the page stays when the last thing was taken out with F, and a word about what had no room.
        private const float StaysEmpty = 0.45f, SaidFor = 2.6f;

        private readonly ScriptedFighterInput _idle = new ScriptedFighterInput();
        private readonly List<GridStore.Block> _inBag = new List<GridStore.Block>(), _inBox = new List<GridStore.Block>();
        private Dictionary<string, int> _prices;
        private RectTransform _panel, _keysAtBox, _keys;
        private ItemGrid _weapon, _bag, _box;
        private WornPlaces _worn;
        private Text _weaponName, _wornNote, _bagNote, _boxName, _boxNote, _purse, _worth, _said;
        private IFighterInput _savedInput;
        private int _shown = -1, _openedIn = -1;
        private float _nextIn, _closeIn, _saidFor;
        private bool _takingAll;
        private int _heard;

        /// <summary>True while the page is open.</summary>
        public bool IsOpen => _panel != null && _panel.gameObject.activeSelf;
        /// <summary>The bag's grid, and the grid of what is being looked through (for tests).</summary>
        public ItemGrid BagGrid => _bag;
        /// <summary>The bag's grid, and the grid of what is being looked through (for tests).</summary>
        public ItemGrid BoxGrid => _box;
        /// <summary>The places for what is worn (for tests).</summary>
        public WornPlaces Worn => _worn;
        /// <summary>What the bag and the purse are worth as last shown, gold (for tests).</summary>
        public int WorthShown { get; private set; }
        /// <summary>What lies in the bag, and in what is being looked through, in the order of their grids' blocks (for tests).</summary>
        public IReadOnlyList<GridStore.Block> InBag => _inBag;
        /// <summary>What lies in the bag, and in what is being looked through, in the order of their grids' blocks (for tests).</summary>
        public IReadOnlyList<GridStore.Block> InBox => _inBox;

        /// <summary>Wires the page to the player, the raid, and the configs that name and price items.</summary>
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
            if (_raid != null) _raid.BoxOpened += HandleBoxOpened;
        }

        private void OnDestroy()
        {
            if (_player != null) _player.OnHitReceived -= HandleHit;
            if (_raid != null) _raid.BoxOpened -= HandleBoxOpened;
        }

        private void HandleHit(DamageResult result)
        {
            if (result.Outcome != HitOutcome.NoEffect) Close();
        }

        private void HandleBoxOpened()
        {
            if (!Open()) _raid.LeaveBox();
        }

        private void Update()
        {
            if (_panel == null) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool toggle = Pressed(kb?.tabKey) || Pressed(kb?.iKey) || Pressed(pad?.selectButton);
            if (!IsOpen)
            {
                if (toggle) Open();
                return;
            }
            // The key that opened it does nothing more on it.
            if (!MayStayOpen || (toggle || Pressed(kb?.escapeKey) || Pressed(pad?.buttonEast)) && _openedIn != Time.frameCount)
            {
                Close();
                return;
            }
            if ((Pressed(kb?.fKey) || Pressed(pad?.buttonWest)) && _openedIn != Time.frameCount) TakeAll();
            KeepSelection(pad);
            LookOn(Time.deltaTime);
            Tell(Time.unscaledDeltaTime);
            if (IsOpen) Refresh();
        }

        private static bool Pressed(ButtonControl key) => key != null && key.wasPressedThisFrame;

        private bool MayStayOpen =>
            _raid != null && _raid.CurrentPhase == RaidSession.Phase.Raid && _raid.Carry != null
            && (_player == null || !_player.IsDead) && (_pause == null || !_pause.IsOpen);

        /// <summary>Opens the page if a raid is under way and nothing else is up (also used by tests).</summary>
        /// <returns>True when it is open afterwards.</returns>
        public bool Open()
        {
            if (_panel == null) return false;
            if (IsOpen) return true;
            if (!MayStayOpen || !_raid.CanPause) return false;
            _raid.LookAtTheFloor();       // unless something was opened
            _panel.gameObject.SetActive(true);
            _raid.InventoryOpen = true;
            if (_player != null && _player.CurrentInput != _idle)
            {
                _savedInput = _player.CurrentInput;
                _player.SetInput(_idle);
            }
            (_shown, _openedIn, _takingAll, _closeIn, _saidFor) = (-1, Time.frameCount, false, 0f, 0f);
            _heard = _raid.MessagesSaid;
            _said.text = "";
            _nextIn = _config.SearchSeconds;
            _box.Resize(Mathf.Min(MostColumns, _raid.Box.Store.Columns), _raid.Box.Store.Rows);
            _keysAtBox.gameObject.SetActive(_raid.IsAtBox);
            Refresh();
            return true;
        }

        /// <summary>Closes the page and gives the player their controls back.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            _panel.gameObject.SetActive(false);
            if (_raid != null)
            {
                _raid.LeaveBox();
                _raid.InventoryOpen = false;
            }
            if (_player != null && _savedInput != null && _player.CurrentInput == _idle) _player.SetInput(_savedInput);
            _savedInput = null;
        }

        /// <summary>Takes all there is, each thing as soon as it is seen; once nothing is left in what was opened, the page closes.</summary>
        public void TakeAll()
        {
            if (!IsOpen) return;
            _takingAll = true;
            _raid.TakeAll();
            CloseSoonIfEmpty();
        }

        private void CloseSoonIfEmpty()
        {
            if (_raid.Box.HasUnseen) return;
            _takingAll = false;
            if (_raid.IsAtBox && _raid.Box.IsEmpty) _closeIn = StaysEmpty;
        }

        // One thing after another comes to light.
        private void LookOn(float deltaTime)
        {
            if (_closeIn > 0f && (_closeIn -= deltaTime) <= 0f)
            {
                Close();
                return;
            }
            if (!_raid.Box.HasUnseen) return;
            _nextIn -= deltaTime;
            if (_nextIn > 0f) return;
            _nextIn = _config.SearchSeconds;
            _raid.UncoverNext();
            if (!_takingAll) return;
            _raid.TakeAll();
            CloseSoonIfEmpty();
        }

        // What the raid says meanwhile is told on the page: its own place lies behind it.
        private void Tell(float deltaTime)
        {
            if (_raid.MessagesSaid != _heard)
            {
                _heard = _raid.MessagesSaid;
                _said.text = _raid.LastMessage;
                _saidFor = SaidFor;
            }
            else if (_saidFor > 0f && (_saidFor -= deltaTime) <= 0f) _said.text = "";
        }

        // A gamepad needs something to start from.
        private void KeepSelection(Gamepad pad)
        {
            EventSystem events = EventSystem.current;
            if (pad == null || events == null) return;
            GameObject chosen = events.currentSelectedGameObject;
            if (chosen != null && chosen.activeInHierarchy) return;
            if (!(Pressed(pad.dpad.up) || Pressed(pad.dpad.down) || Pressed(pad.dpad.left) || Pressed(pad.dpad.right)
                || Pressed(pad.leftStick.up) || Pressed(pad.leftStick.down) || Pressed(pad.leftStick.left) || Pressed(pad.leftStick.right))) return;
            Button first = _box.Block(0) != null ? _box.Block(0) : _bag.Block(0);
            if (first != null) events.SetSelectedGameObject(first.gameObject);
        }

        // ---------- what is on it ----------

        // The grids are laid out anew only when something has changed: that hides the description the pointer may be on.
        private void Refresh()
        {
            RaidCarry carry = _raid.Carry;
            _raid.Bag.Follow();
            GridStore bag = _raid.Bag.Store, box = _raid.Box.Store;
            int now = unchecked(((bag.Changes * 397 ^ box.Changes) * 397 ^ carry.LootGold) * 397 ^ _player.Outfit.Changes);
            if (now == _shown) return;
            _shown = now;

            CultureInfo plain = CultureInfo.InvariantCulture;
            string weapon = _raid.ChosenClass != null ? _raid.ChosenClass.WeaponItemId : null;
            bool armed = !string.IsNullOrEmpty(weapon) && carry.Gear.Count(weapon) > 0;
            _weapon.Show(armed ? new[] { _raid.GridSlot(weapon, 1) } : null);
            _weaponName.text = armed ? _raid.ItemName(weapon) : "No weapon";
            WornView worn = _raid.Worn();
            _worn.Show(worn);
            _wornNote.text = worn.Note;
            _bag.Show(Slots(bag, _inBag, _raid.IsAtBox ? "Click: put it back." : "Click: put it down."));
            _bagNote.text = $"{bag.CellsTaken} of {bag.Columns * bag.Rows}";

            _boxName.text = _raid.Box.Name;
            _boxNote.text = _raid.Box.IsEmpty ? _raid.IsAtBox ? "empty" : "nothing" : _raid.Box.HasUnseen ? "looking through it" : "";
            _box.Show(Slots(box, _inBox, "Click: take it."));

            WorthShown = InventoryList.HaulValue(carry, _prices);
            _purse.text = carry.LootGold.ToString("N0", plain);
            _worth.text = WorthShown.ToString("N0", plain);
        }

        private PackSlot[] Slots(GridStore store, List<GridStore.Block> shown, string tip)
        {
            shown.Clear();
            var slots = new PackSlot[store.Blocks.Count];
            for (int i = 0; i < slots.Length; i++)
            {
                GridStore.Block b = store.Blocks[i];
                shown.Add(b);
                PackSlot slot = b.Seen ? _raid.GridSlot(b.Id, b.Count) : new PackSlot { Name = "?", Kind = "Not looked at yet" };
                (slot.Width, slot.Height, slot.Turned) = (b.Wide, b.High, b.Turned);
                (slot.HasSpot, slot.Column, slot.Row) = (true, b.Column, b.Row);
                if (b.Seen) slot.Tip = slot.CanWear ? tip + "\nE, or the right button: put it on." : tip;
                slots[i] = slot;
            }
            return slots;
        }

        private static GridStore.Block At(List<GridStore.Block> shown, int index) => index >= 0 && index < shown.Count ? shown[index] : null;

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
            const float held = WeaponCells * Cell;
            float bagWide = columns * Cell, boxWide = MostColumns * Cell, wide = held + bagWide + boxWide + 2f * Between + 2f * Margin;
            float high = Head + Mathf.Max(rows, MostRows) * Cell + Foot, top = (MenuKit.Height - high) * 0.5f;
            float left = (MenuKit.Width - wide) * 0.5f + Margin, bag = left + held + Between, box = bag + bagWide + Between, grids = top + Head, foot = top + high - Foot;
            RectTransform board = MenuKit.Panel(on, "Board", left - Margin, top, wide, high);
            board.Find("Fill").GetComponent<Image>().color = MenuKit.Of(0x0D0A08, 0.995f);     // the raid's own words must not shine through
            var tip = new ItemTooltip(on);

            // What is on the player: the weapon in hand and the purse.
            MenuKit.Heading(on, "WeaponTitle", "In hand", 26, MenuKit.Subhead, left, top + 18f, held);
            _weapon = new ItemGrid(on, "GearWeapon", left, grids, WeaponCells, 1, Cell, tip, lines: false);
            _weaponName = MenuKit.Words(on, "WeaponName", "", 20, MenuKit.Body, left, grids + Cell + 8f, held);
            const float place = 56f, between = (held - 4f * place) / 3f, worn = Cell + 42f;
            MenuKit.Heading(on, "WornTitle", "Worn", 21, MenuKit.Subhead, left, grids + worn, held);
            _worn = new WornPlaces(on, "Worn", WornPlaces.Row(left, grids + worn + 34f, place, between), tip, Cell);
            _wornNote = MenuKit.Lines(on, "WornNote", "", 17, MenuKit.Body, left, grids + worn + 34f + place + 6f, held, 48f);
            float sums = grids + MostRows * Cell - 118f;
            _purse = Sum(on, "Purse", "Gold found", left, sums, held);
            _worth = Sum(on, "Worth", "Worth in all", left, sums + 40f, held);
            MenuKit.Lines(on, "Risk", "All of it is lost if you die.", 17, MenuKit.Warning, left, sums + 86f, held, 30f);

            MenuKit.Heading(on, "BagTitle", "Your bag", 26, MenuKit.Subhead, bag, top + 18f, bagWide);
            _bagNote = MenuKit.Words(on, "BagNote", "", 18, MenuKit.Quiet, bag, top + 25f, bagWide, TextAnchor.MiddleRight);
            _bag = new ItemGrid(on, "Bag", bag, grids, columns, rows, Cell, tip);

            _boxName = MenuKit.Heading(on, "BoxTitle", "", 26, MenuKit.Subhead, box, top + 18f, boxWide);
            _boxNote = MenuKit.Words(on, "BoxNote", "", 18, MenuKit.Quiet, box, top + 25f, boxWide, TextAnchor.MiddleRight);
            _box = new ItemGrid(on, "Box", box, grids, MostColumns, MostRows, Cell, tip);

            _bag.Clicked += i => _raid.PutAway(At(_inBag, i));
            _bag.Sent += i => { if (!_bag.ItemAt(i).CanWear) _raid.PutAway(At(_inBag, i)); else _raid.PutOn(At(_inBag, i)); };
            _bag.Used += i => _raid.PutOn(At(_inBag, i));
            _box.Clicked += i => _raid.TakeOut(At(_inBox, i));
            _box.Sent += i => { if (!_box.ItemAt(i).CanWear) _raid.TakeOut(At(_inBox, i)); else _raid.PutOn(At(_inBox, i)); };
            _box.Used += i => _raid.PutOn(At(_inBox, i));
            _bag.Received += (from, i, column, row, turned) =>
            {
                if (from == _box) _raid.TakeOutTo(At(_inBox, i), column, row, turned);
                else if (_worn.Is(from, out ArmourPlace off)) _raid.TakeOffTo(off, true, column, row, turned);
            };
            _box.Received += (from, i, column, row, turned) =>
            {
                if (from == _bag) _raid.PutAway(At(_inBag, i), column, row, turned);
                else if (_worn.Is(from, out ArmourPlace off)) _raid.TakeOffTo(off, false, column, row, turned);
            };
            _worn.PutOn += (from, i) => _raid.PutOn(At(from == _bag ? _inBag : _inBox, i));
            _worn.TakenOff += off => _raid.TakeOff(off);
            _bag.Moved += (i, column, row, turned) => _raid.MoveThing(At(_inBag, i), column, row, turned);
            _box.Moved += (i, column, row, turned) => _raid.MoveThing(At(_inBox, i), column, row, turned);

            _said = MenuKit.Words(on, "Said", "", 20, MenuKit.Warning, bag, foot + 17f, bagWide);
            _keys = MenuKit.Keys(on, "Keys", box + boxWide, foot + 18f, TextAnchor.MiddleRight, "R", "turn", "Tab", "close");
            _keysAtBox = MenuKit.Keys(on, "KeysAtBox", box, foot + 18f, TextAnchor.MiddleLeft, "F", "take all");
            _panel.gameObject.SetActive(false);
        }

        // A sum of gold with what it is before it. Returns its number, to be set.
        private static Text Sum(RectTransform on, string name, string what, float x, float y, float width)
        {
            MenuKit.Rule(on, x, y + 34f, width, MenuKit.PlaceLine);
            MenuKit.Words(on, name + "What", what, 19, MenuKit.Body, x, y, width);
            Text sum = MenuKit.Words(on, name, "0", 21, MenuKit.Gold, x, y, width, TextAnchor.MiddleRight);
            sum.font = UiSkin.PlainFont;
            return sum;
        }
    }
}
