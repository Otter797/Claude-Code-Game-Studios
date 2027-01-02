using System.Collections;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Skills;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>
    /// The menus between raids: the main menu, and behind it four pages with a strip along the top. Raid (choose the map, start),
    /// stash (choose what to bring), character (class, skills, perks) and merchants (buy, sell, quests). Behind them all stands
    /// the chosen class's figure in a corner of the map (<see cref="HubStage"/>).
    /// </summary>
    public sealed partial class RaidSession
    {
        private const string PackLinePrefix = "pack";
        private const string GridLinePrefix = "grid";
        private const string StashGridName = "stash";

        private HubBar _hubBar;
        private LobbyScreen _lobby;
        private LobbyShowcase _showcase;
        private PackScreen _packScreen;
        /// <summary>The page with the stash, the bag and what is worn; null until the pages between raids are first shown.</summary>
        public PackScreen StashPage => _packScreen;
        private HubTab _tab = HubTab.Home, _tabBeforeTrader = HubTab.Home;
        private readonly Dictionary<PlayerClass, PackPlan> _packs = new Dictionary<PlayerClass, PackPlan>();
        // Free placement: where each item sits in the stash grid and in each class's bag.
        private readonly Dictionary<string, ItemLayout> _layouts = new Dictionary<string, ItemLayout>();
        private readonly List<string> _shownStash = new List<string>(), _shownPack = new List<string>();
        private readonly List<QuestOffer> _shownQuests = new List<QuestOffer>();

        /// <summary>The page that is showing (between raids).</summary>
        public HubTab CurrentTab => _tab;

        /// <summary>Shows one of the pages (between raids only; the merchants need a shop).</summary>
        public void ShowTab(HubTab tab)
        {
            if (CurrentPhase != Phase.Stash) return;
            if (tab == HubTab.Trader && (_shopConfig == null || _shopScreen == null)) return;
            if (tab != HubTab.Trader) _tabBeforeTrader = tab;
            // What was selected goes out of sight with its page.
            if (tab != _tab && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (tab != _tab) _turnedIn = Time.frameCount;
            _tab = tab;
            if (_built) RefreshMenus();
        }

        // ---------- what to bring ----------

        /// <summary>
        /// The gear taken into a raid. Until the player changes it on the stash screen this is the
        /// usual kit (<see cref="DefaultLoadout"/>); after that, what they packed, as far as the
        /// stash still has it. The chosen class's weapon always comes, and so does what it wears.
        /// </summary>
        public Dictionary<string, int> CurrentLoadout()
        {
            ClassConfig cls = ChosenClass;
            PackPlan plan = cls != null ? PlanFor(cls, create: false) : null;
            Dictionary<string, int> taken = plan == null ? DefaultLoadout() : plan.Resolve(Stash != null ? Stash.Items : null, cls.WeaponItemId);
            foreach (ArmourItem worn in GoesIn()) taken[worn.Piece.ItemId] = 1;
            return taken;
        }

        /// <summary>True when the player has packed their own kit for the chosen class.</summary>
        public bool HasCustomPack => ChosenClass != null && PlanFor(ChosenClass, create: false) != null;

        /// <summary>True when <paramref name="itemId"/> can go into the bag for a raid, or in hand: not treasure, not armour (that is worn), and not another class's weapon.</summary>
        public bool CanBring(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || IsTreasure(itemId) || IsArmour(itemId)) return false;
            ClassConfig cls = ChosenClass;
            ClassRoster roster = _caster != null ? _caster.Roster : null;
            return roster == null || cls == null || ChosenBaseClass.CanWield(itemId) || !roster.IsClassWeapon(itemId);
        }

        // Another weapon this class can wield: taking it means wielding it instead.
        private bool IsOtherOwnWeapon(string itemId)
        {
            ClassConfig cls = ChosenClass, own = ChosenBaseClass;
            return cls != null && own != null && itemId != cls.WeaponItemId && own.CanWield(itemId);
        }

        /// <summary>Packs one more of an item from the stash (stash phase).</summary>
        /// <returns>False when it cannot be brought, the stash has no more of it, or the bag has no room for it.</returns>
        public bool PackAdd(string itemId) => PackAdd(itemId, 1) > 0;

        /// <summary>Packs up to <paramref name="count"/> more of an item from the stash (stash phase); returns how many went in.</summary>
        public int PackAdd(string itemId, int count)
        {
            if (CurrentPhase != Phase.Stash || ChosenClass == null || Stash == null || !CanBring(itemId) || count <= 0) return 0;
            if (IsOtherOwnWeapon(itemId)) return SelectWeapon(itemId) ? 1 : 0;
            if (!BagHasRoomFor(itemId))
            {
                Toast($"No room in your bag for the {ItemName(itemId).ToLowerInvariant()}.");
                return 0;
            }
            PackPlan plan = PlanFor(ChosenClass, create: true);
            int added = 0;
            while (added < count && plan.Add(itemId, Stash.Items)) added++;
            if (added > 0) AfterPackChange();
            return added;
        }

        /// <summary>Puts one of a packed item back in the stash (stash phase). The class weapon stays.</summary>
        public bool PackRemove(string itemId) => PackRemove(itemId, 1) > 0;

        /// <summary>Puts up to <paramref name="count"/> of a packed item back (stash phase); returns how many came out.</summary>
        public int PackRemove(string itemId, int count)
        {
            if (CurrentPhase != Phase.Stash || ChosenClass == null || count <= 0) return 0;
            PackPlan plan = PlanFor(ChosenClass, create: true);
            int removed = 0;
            while (removed < count && plan.Remove(itemId, ChosenClass.WeaponItemId)) removed++;
            if (removed > 0) AfterPackChange();
            return removed;
        }

        /// <summary>
        /// True when <paramref name="itemId"/> can go in the bag: it is already packed (its block just
        /// counts one more), or its block still fits beside everything packed.
        /// </summary>
        public bool BagHasRoomFor(string itemId)
        {
            Dictionary<string, int> packed = CurrentLoadout();
            if (packed.ContainsKey(itemId) || _config == null || ChosenClass == null) return true;
            List<string> ids = BagIds(packed);
            ids.Add(itemId);
            Sizes(ids, out int[] w, out int[] h);
            return BagLayout(ChosenClass).Fits(_config.BagColumns, _config.BagRows, ids, w, h, itemId);
        }

        // ---------- free placement ----------

        /// <summary>
        /// Packs every one of a stash item that the stash still has, its block's top left on bag cell
        /// (column, row), upright or on its side (a drag from the stash). An item already in the bag just gains the count.
        /// </summary>
        /// <returns>How many went in; 0 when the spot is off the bag or taken.</returns>
        public int PackAddAt(string itemId, int column, int row, bool turned = false)
        {
            if (CurrentPhase != Phase.Stash || ChosenClass == null || Stash == null || !CanBring(itemId)) return 0;
            if (IsOtherOwnWeapon(itemId)) return SelectWeapon(itemId) ? 1 : 0;
            if (!CurrentLoadout().ContainsKey(itemId))
            {
                var ids = new List<string>(_shownPack.Count > 0 ? _shownPack : BagIds(CurrentLoadout()));
                ids.Remove(itemId);
                ids.Add(itemId);
                Sizes(ids, out int[] w, out int[] h);
                if (!BagLayout(ChosenClass).Move(_config.BagColumns, _config.BagRows, ids, w, h, ids.Count - 1, column, row, turned))
                {
                    Toast("No room there in your bag.");
                    return 0;
                }
            }
            return PackAdd(itemId, int.MaxValue);
        }

        /// <summary>
        /// Puts every one of a packed item back (a drag from the bag), its block's top left on stash
        /// cell (column, row) when that is free; elsewhere in the stash when it is not.
        /// </summary>
        public int PackRemoveAt(string itemId, int column, int row, bool turned = false)
        {
            int removed = PackRemove(itemId, int.MaxValue);
            if (removed > 0) MoveInStash(itemId, column, row, turned);
            return removed;
        }

        /// <summary>Moves a stash item so its block's top left is on cell (column, row), upright or on its side; false when that is off the grid or taken.</summary>
        public bool MoveInStash(string itemId, int column, int row, bool turned = false)
        {
            if (CurrentPhase != Phase.Stash || _config == null) return false;
            List<string> ids = IsShopOpen ? _shownSell : _shownStash;
            if (!ids.Contains(itemId)) return false;
            Sizes(ids, out int[] w, out int[] h);
            bool moved = StashLayout().Move(_config.StashColumns, _config.StashRows, ids, w, h, ids.IndexOf(itemId), column, row, turned);
            AfterLayoutChange();
            return moved;
        }

        /// <summary>Moves a bag item so its block's top left is on cell (column, row), upright or on its side; false when that is off the bag or taken.</summary>
        public bool MoveInBag(string itemId, int column, int row, bool turned = false)
        {
            if (CurrentPhase != Phase.Stash || _config == null || ChosenClass == null) return false;
            var ids = new List<string>(_shownPack);
            if (!ids.Contains(itemId)) return false;
            Sizes(ids, out int[] w, out int[] h);
            bool moved = BagLayout(ChosenClass).Move(_config.BagColumns, _config.BagRows, ids, w, h, ids.IndexOf(itemId), column, row, turned);
            AfterLayoutChange();
            return moved;
        }

        /// <summary>Where an item's block sits now (its top-left cell) in the stash or the chosen class's bag.</summary>
        public bool ItemSpot(bool inBag, string itemId, out int column, out int row)
        {
            column = row = -1;
            if (inBag && ChosenClass == null) return false;
            return (inBag ? BagLayout(ChosenClass) : StashLayout()).TryGet(itemId, out column, out row);
        }

        private void AfterLayoutChange()
        {
            Save();
            if (IsShopOpen) RefreshShop();
            else if (_built) RefreshMenus();
        }

        // What takes room in the bag: everything packed but the weapon in hand and what is worn.
        private List<string> BagIds(Dictionary<string, int> packed)
        {
            var ids = new List<string>(packed.Keys);
            if (ChosenClass != null) ids.Remove(ChosenClass.WeaponItemId);
            ids.RemoveAll(IsArmour);
            return ids;
        }

        private ItemLayout StashLayout() => Layout(StashGridName);

        private ItemLayout BagLayout(ClassConfig cls) => Layout("bag-" + cls.Class);

        // A grid's layout: from this session, else from the save file, else empty.
        private ItemLayout Layout(string grid)
        {
            if (_layouts.TryGetValue(grid, out ItemLayout layout)) return layout;
            layout = new ItemLayout();
            foreach (string line in _savedLoadouts)
            {
                string[] parts = line.Split('|');
                if (parts.Length == 3 && parts[0] == GridLinePrefix && parts[1] == grid) layout = ItemLayout.Decode(parts[2]);
            }
            return _layouts[grid] = layout;
        }

        // Saved form: "grid|stash|longsword=0.0,holy_water=7.4" and "grid|bag-Rogue|...".
        private void AddGridLines(List<string> lines)
        {
            foreach (KeyValuePair<string, ItemLayout> pair in _layouts)
                if (pair.Value.Count > 0) lines.Add($"{GridLinePrefix}|{pair.Key}|{pair.Value.Encode()}");
            foreach (string line in _savedLoadouts)
            {
                string[] parts = line.Split('|');
                if (parts.Length == 3 && parts[0] == GridLinePrefix && !_layouts.ContainsKey(parts[1])) lines.Add(line);
            }
        }

        private void ForgetLayouts(string grid = null)
        {
            if (grid == null) _layouts.Clear(); else _layouts.Remove(grid);
            _savedLoadouts.RemoveAll(line => line.StartsWith(GridLinePrefix + "|") && (grid == null || line.Split('|')[1] == grid));
        }

        // Each item's block size in cells.
        private void Sizes(List<string> ids, out int[] widths, out int[] heights)
        {
            widths = new int[ids.Count];
            heights = new int[ids.Count];
            for (int i = 0; i < ids.Count; i++)
            {
                widths[i] = heights[i] = 1;
                if (_config != null) _config.SizeOf(ids[i], out widths[i], out heights[i]);
            }
        }

        // Gives each slot its spot from the layout (recording new spots when asked).
        private void PlaceSlots(ItemLayout layout, int columns, int rows, List<string> ids, List<PackSlot> slots, bool record)
        {
            Sizes(ids, out int[] w, out int[] h);
            GridPacker.Placement[] placed = layout.Arrange(columns, rows, ids, w, h, record);
            for (int i = 0; i < slots.Count && i < placed.Length; i++)
            {
                if (!placed[i].Placed) continue;
                PackSlot slot = slots[i];
                slot.HasSpot = true;
                slot.Column = placed[i].Column;
                slot.Row = placed[i].Row;
                slot.Turned = layout.IsTurned(ids[i]);
                slots[i] = slot;
            }
        }

        /// <summary>Forgets the chosen class's own packing: back to the usual kit.</summary>
        public void PackUsualKit()
        {
            if (ChosenClass == null) return;
            _packs.Remove(ChosenClass.Class);
            _savedLoadouts.RemoveAll(line => IsPackLine(line, ChosenClass.Class));
            ForgetLayouts("bag-" + ChosenClass.Class);
            AfterPackChange();
        }

        private void AfterPackChange()
        {
            Save();
            if (_built) RefreshMenus();
        }

        // The chosen plan for a class: from this session, else from the save file, else (when asked)
        // a new one that starts as what the usual kit really takes from the stash.
        private PackPlan PlanFor(ClassConfig cls, bool create)
        {
            if (_packs.TryGetValue(cls.Class, out PackPlan plan)) return plan;
            foreach (string line in _savedLoadouts)
            {
                if (!IsPackLine(line, cls.Class)) continue;
                plan = PackPlan.Decode(line.Split('|')[2]);
                break;
            }
            if (plan == null && create) plan = new PackPlan(DefaultLoadout());
            if (plan != null) _packs[cls.Class] = plan;
            return plan;
        }

        private static bool IsPackLine(string line, PlayerClass cls)
        {
            string[] parts = line.Split('|');
            return parts.Length == 3 && parts[0] == PackLinePrefix && parts[1] == cls.ToString();
        }

        // Saved form: "pack|Rogue|daggers=1,lockpick=3", beside the skill and perk lines.
        private void AddPackLines(List<string> lines)
        {
            foreach (KeyValuePair<PlayerClass, PackPlan> pair in _packs)
                lines.Add($"{PackLinePrefix}|{pair.Key}|{pair.Value.Encode()}");
            foreach (string line in _savedLoadouts)
            {
                string[] parts = line.Split('|');
                if (parts.Length == 3 && parts[0] == PackLinePrefix && System.Enum.TryParse(parts[1], out PlayerClass c) && !_packs.ContainsKey(c))
                    lines.Add(line);
            }
            AddWornLines(lines);
            AddGridLines(lines);
        }

        private bool IsTreasure(string itemId)
        {
            if (_shopConfig != null && _shopConfig.TreasurePrices().ContainsKey(itemId)) return true;
            if (_config != null && _config.LooseTreasures != null)
                foreach (TreasureItem t in _config.LooseTreasures)
                    if (t.ItemId == itemId) return true;
            return false;
        }

        // ---------- maps ----------

        /// <summary>Leaves for the map at <paramref name="index"/> in the config's list (stash phase). The stash is saved first.</summary>
        /// <returns>False when it is this map, or it is not in the build.</returns>
        public bool TravelToMap(int index)
        {
            if (CurrentPhase != Phase.Stash || _config == null || _config.Maps == null || index < 0 || index >= _config.Maps.Length) return false;
            MapEntry map = _config.Maps[index];
            if (index == MapIndex() || string.IsNullOrEmpty(map.SceneName) || !Application.CanStreamedLevelBeLoaded(map.SceneName)) return false;
            LeaveFor(map);
            return true;
        }

        private void LeaveFor(MapEntry map)
        {
            Save();
            StartCoroutine(Load(map.DisplayName, () => SceneManager.LoadScene(map.SceneName)));
        }

        // The loading holds the picture still, whatever it shows: so first black, with the place's name on it.
        private IEnumerator Load(string place, System.Action load)
        {
            _opensOn = HubTab.Lobby;
            _curtain.Lower(place);
            yield return null;
            yield return null;
            Time.timeScale = 1f;
            load();
        }

        // ---------- quests ----------

        /// <summary>The quests the trader offers now: the first unfinished ones, in config order.</summary>
        public List<QuestOffer> OpenQuests()
        {
            var open = new List<QuestOffer>();
            if (_shopConfig == null || _shopConfig.Quests == null || Stash == null) return open;
            foreach (QuestOffer q in _shopConfig.Quests)
            {
                if (string.IsNullOrEmpty(q.Id) || Quests.IsDone(Stash, q.Id)) continue;
                open.Add(q);
                if (open.Count >= _shopConfig.QuestsShown) break;
            }
            return open;
        }

        /// <summary>Hands in an open quest's items from the stash for its reward (stash phase).</summary>
        public bool TurnInQuest(string questId)
        {
            if (CurrentPhase != Phase.Stash) return false;
            foreach (QuestOffer q in OpenQuests())
            {
                if (q.Id != questId) continue;
                if (!Quests.TryTurnIn(Stash, q.ToDef()))
                {
                    Toast($"Still wanted: {ItemName(q.ItemId).ToLowerInvariant()}{Times(q.Count)}.");
                    return false;
                }
                Save();
                Toast($"{q.Title}: paid {q.Reward} gold.", 3f);
                RefreshShopIfOpen();
                return true;
            }
            return false;
        }

        private ShopRow[] QuestRows()
        {
            _shownQuests.Clear();
            var rows = new List<ShopRow>();
            foreach (QuestOffer q in OpenQuests())
            {
                _shownQuests.Add(q);
                int have = Stash.Items.Count(q.ItemId);
                bool ready = Quests.CanTurnIn(Stash, q.ToDef());
                PackSlot item = GridSlot(q.ItemId, q.Count);
                rows.Add(new ShopRow
                {
                    Title = q.Title,
                    Text = $"<i>{q.Pitch}</i>",
                    Have = $"{item.Name}: {Mathf.Min(have, q.Count)} of {q.Count}",
                    Price = ready ? $"Hand in for {q.Reward} gold" : $"Pays {q.Reward} gold",
                    Enabled = ready,
                    Icon = item.Icon,
                    Look = item.Look,
                });
            }
            if (rows.Count == 0) rows.Add(new ShopRow { Title = "No more work for now", Enabled = false });
            return rows.ToArray();
        }

        // ---------- the pages ----------

        // Seconds in which the black before the menus lifts when they open, and before the raid when it starts.
        private const float MenusLift = 0.7f, RaidLift = 1.1f;
        // The page the menus open on: the main menu when the game starts; after a raid or a journey the raid page.
        private static HubTab _opensOn = HubTab.Home;

        private RectTransform _menus;
        private HomeScreen _home;
        private CharacterScreen _characterScreen;
        private HubStage _stage;
        private MenuCurtain _curtain;
        private Image _backdrop, _notice;
        private Text _noticeText;
        private int _turnedIn = -1;     // the frame in which a page was opened last

        /// <summary>What is seen behind the pages, or null when this map has no place for it.</summary>
        public HubStage Stage => _stage;

        /// <summary>Set by the settings while they are open over the pages, so that no key does two things.</summary>
        public bool SettingsOpen
        {
            get => _settingsOpen;
            set
            {
                _settingsOpen = value;
                if (_pages != null) _pages.alpha = value ? 0f : 1f;     // their words would shine through
            }
        }

        private bool _settingsOpen;
        private CanvasGroup _pages;

        /// <summary>The settings are wanted (from the main menu).</summary>
        public event System.Action SettingsAsked;

        private void BuildMenus()
        {
            _menus = MenuKit.MakeCanvas(transform, "HubCanvas", 120);
            _pages = _menus.gameObject.AddComponent<CanvasGroup>();
            _backdrop = UiKit.MakeImage(_menus, "Backdrop", Color.white);
            _backdrop.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;     // it stays behind the settings too
            _backdrop.sprite = MenuArt.Dark;
            UiKit.Stretch(_backdrop.rectTransform);

            _home = new HomeScreen(_menus);
            _home.Chosen += HandleHomeWord;
            _home.ClassStepped += step => StepClass(step);

            _lobby = new LobbyScreen(_menus, _config.BagColumns, _config.BagRows);
            _lobby.MapClicked += i => { if (!TravelToMap(i) && i != MapIndex()) Toast("That map is not in this build."); };
            _lobby.StartClicked += StartRaid;

            _packScreen = new PackScreen(_menus, _config.BagColumns, _config.BagRows, _config.StashColumns, _config.StashRows);
            _packScreen.StashClicked += i => FromStash(i, id => PackAdd(id));
            _packScreen.StashSent += i => FromStash(i, id => PackAdd(id, int.MaxValue));
            _packScreen.PackClicked += i => { if (i < _shownPack.Count) PackRemove(_shownPack[i]); };
            _packScreen.PackSent += i => { if (i < _shownPack.Count) PackRemove(_shownPack[i], int.MaxValue); };
            _packScreen.StashDraggedToBag += (i, c, r, turned) =>
            {
                if (i < _shownStash.Count && IsArmour(_shownStash[i])) Toast("Armour is worn, not packed.");
                else FromStash(i, id => PackAddAt(id, c, r, turned));
            };
            _packScreen.WornClicked += place => TakeOff(place);
            _packScreen.WornDraggedToStash += (place, c, r, turned) =>
            {
                string id = WornAt(place);
                if (TakeOff(place)) MoveInStash(id, c, r, turned);
            };
            _packScreen.PackDraggedToStash += (i, c, r, turned) => { if (i < _shownPack.Count) PackRemoveAt(_shownPack[i], c, r, turned); };
            _packScreen.StashMoved += (i, c, r, turned) => { if (i < _shownStash.Count && !MoveInStash(_shownStash[i], c, r, turned)) Toast("No room there."); };
            _packScreen.PackMoved += (i, c, r, turned) => { if (i < _shownPack.Count && !MoveInBag(_shownPack[i], c, r, turned)) Toast("No room there."); };
            _packScreen.UsualClicked += PackUsualKit;
            _packScreen.SortClicked += SortStash;

            _characterScreen = new CharacterScreen(_menus);
            _characterScreen.ClassClicked += HandleClassClicked;
            _characterScreen.SkillClicked += i => { if (ChosenClass != null) ToggleSkill(ClassKits.SkillsOf(ChosenClass.Class)[i]); };
            _characterScreen.PerkClicked += i => { if (ChosenClass != null) TogglePerk(ClassKits.PerksOf(ChosenClass.Class)[i]); };

            BuildShopUi(_menus);
            _hubBar = new HubBar(_menus);
            _hubBar.TabClicked += ShowTab;

            // Short messages, in the strip between the names of the pages and the gold: there they cover nothing.
            const float ends = 1716f, noticeHigh = 42f;
            _notice = UiKit.MakeImage(_menus, "Notice", MenuKit.Of(0x0B0908, 0.96f));
            UiKit.Anchor(_notice.rectTransform, new Vector2(0.5f, 1f), new Vector2(ends - MenuKit.Width * 0.5f, -14f), new Vector2(400f, noticeHigh), Vector2.one);
            MenuKit.Line(_notice.rectTransform, MenuKit.Of(0x8A7550));
            _noticeText = MenuKit.Words(_notice.rectTransform, "Text", "", 20, MenuKit.Bright, 0f, 0f, 0f, TextAnchor.MiddleCenter);
            UiKit.Stretch(_noticeText.rectTransform);
            _notice.gameObject.SetActive(false);

            _curtain = MenuCurtain.Create(transform);
            _menus.gameObject.SetActive(false);
        }

        // The menus open: the player rests, the stage is set, and the black before it lifts.
        private void OpenMenus()
        {
            (_tab, _opensOn) = (_opensOn, HubTab.Home);
            int map = MapIndex();
            if (map >= 0) _stage = HubStage.Create(transform, _player.GetComponentInChildren<Camera>(), _config.Maps[map]);
            _backdrop.enabled = _stage == null;
            if (_combatHud != null) _combatHud.Hidden = true;
            _curtain.Lift(MenusLift);
            RefreshMenus();
        }

        // An item shown in the stash is wanted: into the bag with it, or on with it, or a word on why it stays.
        private void FromStash(int shown, System.Action<string> pack)
        {
            if (shown >= _shownStash.Count) return;
            string id = _shownStash[shown];
            if (CanBring(id)) pack(id);
            else if (CanWear(id)) Wear(id);
            else Toast(WhyItStays(id));
        }

        private string WhyItStays(string itemId)
        {
            if (IsTreasure(itemId)) return "Treasure stays in the stash.";
            string who = $"The {ChosenClass.DisplayName.ToLowerInvariant()} cannot";
            return TryArmour(itemId, out ArmourItem armour) ? $"{who} wear {MadeOf(armour.Piece.Weight).ToLowerInvariant()}." : $"{who} use it.";
        }

        // Shows the open page with fresh contents (between raids).
        private void RefreshMenus()
        {
            if (_hubBar == null || CurrentPhase != Phase.Stash) return;
            EnsureLoanerWeapon();
            if (_tab == HubTab.Trader && _shopConfig == null) _tab = HubTab.Home;
            _menus.gameObject.SetActive(true);
            _home.Panel.gameObject.SetActive(_tab == HubTab.Home);
            _lobby.Panel.gameObject.SetActive(_tab == HubTab.Lobby);
            _packScreen.Panel.gameObject.SetActive(_tab == HubTab.Stash);
            _characterScreen.Panel.gameObject.SetActive(_tab == HubTab.Character);
            _shopScreen.SetOpen(_tab == HubTab.Trader);
            if (_stage != null)
            {
                _stage.Show(ChosenClass);
                _stage.Frame(FigureX(_tab), _tab != HubTab.Trader, atOnce: !_stage.Framed);
            }
            switch (_tab)
            {
                case HubTab.Home: RefreshHome(); break;
                case HubTab.Lobby: RefreshLobby(); break;
                case HubTab.Stash: RefreshPack(); break;
                case HubTab.Character: RefreshCharacter(); break;
                default: RefreshShop(); break;
            }
            if (_showcase != null) _showcase.SetVisible(_tab == HubTab.Lobby);
            _hubBar.Show(_tab != HubTab.Home, _tab, Stash.Gold);
        }

        private void HideMenus()
        {
            if (_hubBar == null) return;
            _shopScreen.SetOpen(false);
            _menus.gameObject.SetActive(false);
            if (_showcase != null) _showcase.SetVisible(false);
            if (_stage != null) _stage.End();
            _stage = null;
            if (_combatHud != null) _combatHud.Hidden = false;
        }

        private static float FigureX(HubTab tab) =>
            tab == HubTab.Home ? HomeScreen.FigureX : tab == HubTab.Stash ? PackScreen.FigureX : tab == HubTab.Character ? CharacterScreen.FigureX : LobbyScreen.FigureX;

        private void HandleHomeWord(HomeWord word)
        {
            switch (word)
            {
                case HomeWord.Raid: ShowTab(HubTab.Lobby); break;
                case HomeWord.Stash: ShowTab(HubTab.Stash); break;
                case HomeWord.Character: ShowTab(HubTab.Character); break;
                case HomeWord.Merchants: ShowTab(HubTab.Trader); break;
                case HomeWord.Settings: SettingsAsked?.Invoke(); break;
                case HomeWord.Quit: PauseMenu.QuitGame(); break;
            }
        }

        /// <summary>Chooses the next class that can be played (+1), or the one before (-1).</summary>
        public void StepClass(int step)
        {
            ClassRoster roster = _caster != null ? _caster.Roster : null;
            if (roster == null || CurrentPhase != Phase.Stash) return;
            int count = roster.Classes.Length;
            for (int i = 1; i < count; i++)
            {
                ClassConfig next = roster.Classes[((_classIndex + step * i) % count + count) % count];
                if (next != null && next.Playable && SelectClass(next.Class)) return;
            }
        }

        private void HandleClassClicked(int index)
        {
            if (_caster == null || _caster.Roster == null || index >= _caster.Roster.Classes.Length) return;
            ClassConfig c = _caster.Roster.Classes[index];
            if (c != null && !SelectClass(c.Class)) Toast($"The {c.DisplayName} is coming in a later build.");
        }

        // From the raid page into the raid, behind black that lifts.
        private void StartRaid()
        {
            if (_curtain.IsDown || CurrentPhase != Phase.Stash) return;
            if (BeginRaid()) _curtain.Lift(RaidLift);
            else Toast("Not all of what you bring is in your stash.");
        }

        /// <summary>Puts the stash in order: what can be brought first, then by name.</summary>
        public void SortStash()
        {
            if (CurrentPhase != Phase.Stash) return;
            ForgetLayouts(StashGridName);
            AfterLayoutChange();
        }

        // ---------- their keys ----------

        // A button that is selected takes Enter, a gamepad's A and the arrows itself, through the EventSystem.
        private void UpdateMenus(Keyboard kb, Gamepad pad)
        {
            // The key that opened a page does nothing more on it.
            if (SettingsOpen || _curtain.IsDown || _turnedIn == Time.frameCount) return;
            bool enter = Pressed(kb?.enterKey) || Pressed(kb?.numpadEnterKey);
            bool right = Pressed(kb?.rightArrowKey) || Pressed(pad?.dpad.right) || Pressed(pad?.leftStick.right);
            bool left = Pressed(kb?.leftArrowKey) || Pressed(pad?.dpad.left) || Pressed(pad?.leftStick.left);
            if (_tab == HubTab.Home)
            {
                _home.KeepSelection();
                if (right || Pressed(kb?.dKey)) StepClass(1);
                else if (left || Pressed(kb?.aKey)) StepClass(-1);
            }
            else if (Pressed(kb?.escapeKey) || Pressed(pad?.buttonEast))
            {
                ShowTab(HubTab.Home);
                return;
            }
            else if (!HasSelection)
            {
                bool updown = Pressed(kb?.upArrowKey) || Pressed(kb?.downArrowKey) || Pressed(pad?.dpad.up) || Pressed(pad?.dpad.down) || Pressed(pad?.leftStick.up) || Pressed(pad?.leftStick.down);
                if ((right || left || updown) && EventSystem.current != null && FirstOn(_tab) is Selectable first) EventSystem.current.SetSelectedGameObject(first.gameObject);
                else if (enter && _tab == HubTab.Lobby)
                {
                    StartRaid();
                    return;
                }
            }

            StepTab(kb, pad);
            if (kb == null) return;
            if (kb.mKey.wasPressedThisFrame) { if (IsShopOpen) CloseShop(); else OpenShop(); }
            if (_tab == HubTab.Lobby && kb.tKey.wasPressedThisFrame) TravelToNextMap();
            if (_tab == HubTab.Character) HandleDigits(kb, HandleClassClicked);
            if (_tab == HubTab.Trader) HandleDigits(kb, SelectMerchant);
        }

        private static bool Pressed(ButtonControl key) => key != null && key.wasPressedThisFrame;

        private static bool HasSelection => EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null && EventSystem.current.currentSelectedGameObject.activeInHierarchy;

        // What the arrows and a gamepad start from on a page.
        private Selectable FirstOn(HubTab tab)
        {
            switch (tab)
            {
                case HubTab.Lobby: return _lobby.StartButton;
                case HubTab.Stash: return _packScreen.StashGrid.Block(0) ?? _packScreen.BagGrid.Block(0);
                case HubTab.Character: return _characterScreen.Class(Mathf.Clamp(_classIndex, 0, 3));
                case HubTab.Trader: return _shopScreen.Card(Mathf.Clamp(_merchant, 0, ShopScreen.MaxMerchants - 1));
                default: return null;
            }
        }

        // Tab (with Shift: back), or the gamepad's shoulder buttons, steps through the pages.
        private void StepTab(Keyboard kb, Gamepad pad)
        {
            int step = 0;
            if (Pressed(kb?.tabKey)) step = kb.shiftKey.isPressed ? -1 : 1;
            if (Pressed(pad?.rightShoulder)) step = 1;
            if (Pressed(pad?.leftShoulder)) step = -1;
            if (step == 0) return;
            const int count = (int)HubTab.Home;           // the main menu is not one of them
            int from = _tab == HubTab.Home ? (step > 0 ? -1 : count) : (int)_tab;
            for (int i = 1; i <= count; i++)
            {
                var next = (HubTab)(((from + step * i) % count + count) % count);
                if (next == HubTab.Trader && _shopConfig == null) continue;
                ShowTab(next);
                return;
            }
        }

        private static readonly Key[] Digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };

        private static void HandleDigits(Keyboard kb, System.Action<int> chosen)
        {
            for (int i = 0; i < Digits.Length; i++)
                if (kb[Digits[i]].wasPressedThisFrame) chosen(i);
        }

        // ---------- what is on them ----------

        private void RefreshHome()
        {
            ClassConfig cls = ChosenClass;
            _sb.Clear();
            if (cls != null) _sb.Append(ItemName(cls.WeaponItemId));
            AppendNames(ChosenSkills, s => ClassKits.DisplayName(s), "  \u00B7  ");
            _home.Show(new HomeView { ClassName = cls != null ? cls.DisplayName : "", Kit = _sb.ToString(), Gold = Stash.Gold, Merchants = _shopConfig != null });
        }

        private void RefreshLobby()
        {
            var view = new LobbyView();
            int here = MapIndex();
            if (here < 0) view.Maps = new[] { new MapView { Name = CurrentMapName, Selected = true, Available = true } };
            else
            {
                view.Maps = new MapView[_config.Maps.Length];
                for (int i = 0; i < view.Maps.Length; i++)
                {
                    MapEntry map = _config.Maps[i];
                    view.Maps[i] = new MapView
                    {
                        Name = map.DisplayName, Line = map.Line, Picture = map.Picture, Selected = i == here,
                        Available = !string.IsNullOrEmpty(map.SceneName) && Application.CanStreamedLevelBeLoaded(map.SceneName),
                    };
                }
            }

            ClassConfig cls = ChosenClass;
            string weapon = cls != null ? cls.WeaponItemId : null;
            view.ClassName = cls != null ? cls.DisplayName : "";
            view.Skills = Names(ChosenSkills, s => ClassKits.DisplayName(s));
            view.Perks = string.Join(", ", Names(ChosenPerks, p => ClassKits.DisplayName(p)));
            if (!string.IsNullOrEmpty(weapon)) view.Weapon = GridSlot(weapon, 1);
            view.Worn = Worn();
            if (_stage == null || !_stage.HasFigure)
            {
                // Nobody to hold it: the weapon itself, turning.
                if (_showcase == null) _showcase = LobbyShowcase.Create(transform);
                _showcase.Show(_config.ModelFor(weapon), cls != null && cls.HeldModel != null ? cls.HeldParts : null);
                view.Showcase = _showcase.Showing != null ? _showcase.Texture : null;
            }

            Dictionary<string, int> loadout = CurrentLoadout();
            List<string> bagIds = BagIds(loadout);
            var bag = new List<PackSlot>();
            bool enough = string.IsNullOrEmpty(weapon) || !loadout.ContainsKey(weapon) || Stash.Items.Count(weapon) >= loadout[weapon];
            if (!enough) view.Missing = $"There is no {ItemName(weapon).ToLowerInvariant()} in your stash.";
            foreach (string id in bagIds)
            {
                PackSlot slot = GridSlot(id, loadout[id]);
                if (Stash.Items.Count(id) < loadout[id])
                {
                    enough = false;
                    slot.Enabled = false;
                    slot.Note = NoneLeft;
                    view.Missing = $"There is no {slot.Name.ToLowerInvariant()} left in your stash.";
                }
                bag.Add(slot);
            }
            if (cls != null) PlaceSlots(BagLayout(cls), _config.BagColumns, _config.BagRows, bagIds, bag, record: false);
            view.Bag = bag.ToArray();
            view.CanStart = enough;
            _lobby.Show(view);
        }

        private static readonly string NoneLeft = $"<color={MenuKit.Tag(MenuKit.Warning)}>None left in the stash.</color>";

        private static string[] Names<T>(IReadOnlyList<T> list, System.Func<T, string> name)
        {
            var names = new string[list.Count];
            for (int i = 0; i < names.Length; i++) names[i] = name(list[i]);
            return names;
        }

        private void AppendNames<T>(IReadOnlyList<T> list, System.Func<T, string> name, string lead)
        {
            for (int i = 0; i < list.Count; i++) _sb.Append(i == 0 ? lead : ", ").Append(name(list[i]));
        }

        private void RefreshPack()
        {
            Dictionary<string, int> packed = CurrentLoadout();
            ClassConfig cls = ChosenClass;
            string weapon = cls != null ? cls.WeaponItemId : null;

            // The stash: what is left after packing; things that can come first, then the rest.
            var ids = new List<string>(Stash.Items.Counts.Keys);
            bool IsOfUse(string id) => CanBring(id) || CanWear(id);
            ids.Sort((a, b) => IsOfUse(a) != IsOfUse(b) ? (IsOfUse(a) ? -1 : 1) : string.CompareOrdinal(ItemName(a), ItemName(b)));
            _shownStash.Clear();
            var stash = new List<PackSlot>();
            foreach (string id in ids)
            {
                packed.TryGetValue(id, out int out_);
                int left = Stash.Items.Count(id) - out_;
                if (left <= 0) continue;
                _shownStash.Add(id);
                PackSlot slot = GridSlot(id, left);
                if (CanWear(id)) slot.Tip = "Click to put it on.";
                else if (IsArmour(id)) slot.Tip = null;     // its description says so
                else if (!CanBring(id)) slot.Tip = WhyItStays(id);
                else if (IsOtherOwnWeapon(id)) slot.Tip = "Click to bring this one instead.";
                else slot.Tip = left > 1 ? "Click to pack one, with Shift to pack all." : "Click to pack it.";
                stash.Add(slot);
            }

            // The bag: everything packed but the weapon, which is in hand and shown on its own.
            List<string> packIds = BagIds(packed);
            packIds.Sort((a, b) => string.CompareOrdinal(ItemName(a), ItemName(b)));
            _shownPack.Clear();
            var pack = new List<PackSlot>();
            int cells = 0;
            foreach (string id in packIds)
            {
                _shownPack.Add(id);
                PackSlot slot = GridSlot(id, packed[id]);
                if (Stash.Items.Count(id) < packed[id]) slot.Note = NoneLeft;
                slot.Tip = packed[id] > 1 ? "Click to put one back, with Shift to put all back." : "Click to put it back.";
                cells += Mathf.Max(1, slot.Width) * Mathf.Max(1, slot.Height);
                pack.Add(slot);
            }

            PackSlot weaponSlot = default;
            if (!string.IsNullOrEmpty(weapon))
            {
                weaponSlot = GridSlot(weapon, 1);
                weaponSlot.Note = Stash.Items.Count(weapon) > 0 ? "It always comes along."
                    : $"<color={MenuKit.Tag(MenuKit.Warning)}>There is none in your stash.</color>";
            }
            PlaceSlots(StashLayout(), _config.StashColumns, _config.StashRows, _shownStash, stash, record: true);
            if (cls != null) PlaceSlots(BagLayout(cls), _config.BagColumns, _config.BagRows, _shownPack, pack, record: true);
            _packScreen.Show(new PackView
            {
                Stash = stash.ToArray(),
                Bringing = pack.ToArray(),
                BagNote = $"{cells} of {_config.BagColumns * _config.BagRows}",
                StashNote = StashNote(),
                IsUsual = !HasCustomPack,
                Weapon = weaponSlot,
                Worn = Worn(),
                ClassName = cls != null ? cls.DisplayName : "",
                Skills = Names(ChosenSkills, s => ClassKits.DisplayName(s)),
                Perks = Names(ChosenPerks, p => ClassKits.DisplayName(p)),
            });
        }

        // What the treasure in the stash would fetch.
        private string StashNote()
        {
            if (_shopConfig == null) return "";
            int worth = 0;
            foreach (KeyValuePair<string, int> price in _shopConfig.TreasurePrices()) worth += price.Value * Stash.Items.Count(price.Key);
            return worth > 0 ? $"treasure worth {worth.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} gold" : "";
        }

        private void RefreshCharacter()
        {
            var view = new CharacterView();
            ClassRoster roster = _caster != null ? _caster.Roster : null;
            if (roster != null)
            {
                view.Classes = new ChoiceView[roster.Classes.Length];
                for (int i = 0; i < view.Classes.Length; i++)
                {
                    ClassConfig c = roster.Classes[i];
                    view.Classes[i] = new ChoiceView { Title = c != null ? c.DisplayName : "", Selected = i == _classIndex, Available = c != null && c.Playable };
                }
            }
            ClassConfig cls = ChosenClass;
            if (cls != null)
            {
                view.ClassName = cls.DisplayName;
                view.ClassSummary = cls.Summary;
                if (Armour != null)
                    view.Wears = cls.HeaviestArmour == ArmourWeight.Plate ? "Wears leather, mail and plate" : cls.HeaviestArmour == ArmourWeight.Mail ? "Wears leather and mail" : "Wears leather only";
                IReadOnlyList<SkillId> skills = ClassKits.SkillsOf(cls.Class), ready = ChosenSkills;
                view.Skills = new ChoiceView[skills.Count];
                for (int i = 0; i < skills.Count; i++)
                {
                    SkillId skill = skills[i];
                    int slot = IndexOf(ready, skill);
                    view.Skills[i] = Choice(ClassKits.DisplayName(skill), KitText.Describe(skill), slot >= 0, SkillCaster.IsBuilt(skill), IsUnlocked(cls, skill), _shopConfig != null ? _shopConfig.PriceOf(skill) : 0);
                    view.Skills[i].Key = slot == 0 ? "Q" : slot == 1 ? "E" : null;
                }
                view.SkillNote = $"{ready.Count} of {LoadoutRules.MaxSkills} chosen";

                IReadOnlyList<PerkId> perks = ClassKits.PerksOf(cls.Class), worn = ChosenPerks;
                view.Perks = new ChoiceView[perks.Count];
                for (int i = 0; i < perks.Count; i++)
                    view.Perks[i] = Choice(ClassKits.DisplayName(perks[i]), KitText.Describe(perks[i]), IndexOf(worn, perks[i]) >= 0, SkillCaster.IsBuilt(perks[i]), IsUnlocked(cls, perks[i]), _shopConfig != null ? _shopConfig.PriceOf(perks[i]) : 0);
                view.PerkNote = $"{worn.Count} of {LoadoutRules.MaxPerks} chosen";
            }
            _characterScreen.Show(view);
        }

        // One skill or perk: what it does, and while it is not known, what the trainer asks for it.
        private static ChoiceView Choice(string title, string what, bool chosen, bool built, bool known, int price) => new ChoiceView
        {
            Title = title, Detail = built ? what : "Coming in a later build.", Selected = chosen, Available = built && known,
            Price = built && !known ? $"{price} gold" : null,
        };

        /// <summary>The name shown for an item: its own, else its id in plain words.</summary>
        public string ItemName(string itemId)
        {
            if (itemId == LootBox.Coins) return "Gold coins";
            if (TryArmour(itemId, out ArmourItem armour) && !string.IsNullOrEmpty(armour.DisplayName)) return armour.DisplayName;
            if (_config != null && _config.LooseTreasures != null)
                foreach (TreasureItem t in _config.LooseTreasures)
                    if (t.ItemId == itemId && !string.IsNullOrEmpty(t.DisplayName)) return t.DisplayName;
            ClassRoster roster = _caster != null ? _caster.Roster : null;
            if (roster != null && roster.Classes != null)
                foreach (ClassConfig c in roster.Classes)
                {
                    WeaponConfig w = c != null ? c.FindWeapon(itemId) : null;
                    if (w != null && !string.IsNullOrEmpty(w.DisplayName)) return w.DisplayName;
                }
            return Pretty(itemId);
        }

        /// <summary>
        /// An item's block for a grid: its picture, name, count, size and what it is; a treasure or a piece of armour on the tile of its
        /// worth, with what the fence gives for it.
        /// </summary>
        public PackSlot GridSlot(string itemId, int count)
        {
            var slot = new PackSlot { Icon = ItemIcon(itemId), Name = ItemName(itemId), Count = count, Enabled = true };
            if (_config != null) _config.SizeOf(itemId, out slot.Width, out slot.Height);
            ClassRoster roster = _caster != null ? _caster.Roster : null;
            if (itemId == LootBox.Coins)
            {
                (slot.Kind, slot.Note, slot.Look) = ("Coins", "They go into your purse and need no room.", MenuKit.LookOf(count, _shopConfig != null ? _shopConfig.WorthTiers : null));
                return slot;
            }
            if (TryArmour(itemId, out ArmourItem armour))
            {
                int worth = SecondHand(itemId);
                Describe(ref slot, armour, worth);
                if (worth > 0) (slot.PriceOf, slot.Price) = ($"{FenceName} pays", $"{worth} gold");
                return slot;
            }
            if (!IsTreasure(itemId))
            {
                slot.Kind = roster != null && roster.IsClassWeapon(itemId) ? "Weapon" : "Supplies";
                slot.CanWield = ChosenBaseClass != null && ChosenBaseClass.CanWield(itemId);
                return slot;
            }
            slot.Kind = "Treasure";
            slot.Look = TileLook.Grey;
            if (_shopConfig == null || !_shopConfig.TreasurePrices().TryGetValue(itemId, out int price)) return slot;
            slot.Look = MenuKit.LookOf(price, _shopConfig.WorthTiers);
            (slot.PriceOf, slot.Price) = ($"{FenceName} pays", $"{price} gold");
            return slot;
        }

        private string FenceName
        {
            get
            {
                if (_shopConfig != null && _shopConfig.Merchants != null)
                    foreach (Merchant m in _shopConfig.Merchants)
                        if (m.Kind == MerchantKind.Fence) return m.Name;
                return "The fence";
            }
        }

        private Sprite ItemIcon(string itemId)
        {
            Sprite photo = _config != null ? _config.IconFor(itemId) : null;
            return photo != null ? photo : ItemArt.Icon(itemId);
        }
    }
}
