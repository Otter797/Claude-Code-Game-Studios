using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Gravelight.Raid
{
    /// <summary>
    /// The main menu between raids: four screens behind a tab bar. Lobby (choose the map, start),
    /// stash (choose what to bring), character (class, skills, perks) and trader (buy, sell, quests).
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
        private HubTab _tab = HubTab.Lobby, _tabBeforeTrader = HubTab.Lobby;
        private readonly Dictionary<PlayerClass, PackPlan> _packs = new Dictionary<PlayerClass, PackPlan>();
        // Free placement: where each item sits in the stash grid and in each class's bag.
        private readonly Dictionary<string, ItemLayout> _layouts = new Dictionary<string, ItemLayout>();
        private readonly List<string> _shownStash = new List<string>(), _shownPack = new List<string>();
        private readonly List<QuestOffer> _shownQuests = new List<QuestOffer>();

        /// <summary>The main menu screen that is showing (stash phase).</summary>
        public HubTab CurrentTab => _tab;

        /// <summary>Shows one of the main menu's screens (stash phase only; the trader needs a shop).</summary>
        public void ShowTab(HubTab tab)
        {
            if (CurrentPhase != Phase.Stash) return;
            if (tab == HubTab.Trader && (_shopConfig == null || _shopScreen == null)) return;
            if (tab != HubTab.Trader) _tabBeforeTrader = tab;
            _tab = tab;
            if (_built) RefreshStashPanel();
        }

        // ---------- what to bring ----------

        /// <summary>
        /// The gear taken into a raid. Until the player changes it on the stash screen this is the
        /// usual kit (<see cref="DefaultLoadout"/>); after that, what they packed, as far as the
        /// stash still has it. The chosen class's weapon always comes.
        /// </summary>
        public Dictionary<string, int> CurrentLoadout()
        {
            ClassConfig cls = ChosenClass;
            PackPlan plan = cls != null ? PlanFor(cls, create: false) : null;
            return plan == null ? DefaultLoadout() : plan.Resolve(Stash != null ? Stash.Items : null, cls.WeaponItemId);
        }

        /// <summary>True when the player has packed their own kit for the chosen class.</summary>
        public bool HasCustomPack => ChosenClass != null && PlanFor(ChosenClass, create: false) != null;

        /// <summary>True when <paramref name="itemId"/> can go on a raid: not treasure, and not another class's weapon.</summary>
        public bool CanBring(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || IsTreasure(itemId)) return false;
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
        /// (column, row) (a drag from the stash). An item already in the bag just gains the count.
        /// </summary>
        /// <returns>How many went in; 0 when the spot is off the bag or taken.</returns>
        public int PackAddAt(string itemId, int column, int row)
        {
            if (CurrentPhase != Phase.Stash || ChosenClass == null || Stash == null || !CanBring(itemId)) return 0;
            if (IsOtherOwnWeapon(itemId)) return SelectWeapon(itemId) ? 1 : 0;
            if (!CurrentLoadout().ContainsKey(itemId))
            {
                var ids = new List<string>(_shownPack.Count > 0 ? _shownPack : BagIds(CurrentLoadout()));
                ids.Remove(itemId);
                ids.Add(itemId);
                Sizes(ids, out int[] w, out int[] h);
                if (!BagLayout(ChosenClass).Move(_config.BagColumns, _config.BagRows, ids, w, h, ids.Count - 1, column, row))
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
        public int PackRemoveAt(string itemId, int column, int row)
        {
            int removed = PackRemove(itemId, int.MaxValue);
            if (removed > 0) MoveInStash(itemId, column, row);
            return removed;
        }

        /// <summary>Moves a stash item so its block's top left is on cell (column, row); false when that is off the grid or taken.</summary>
        public bool MoveInStash(string itemId, int column, int row)
        {
            if (CurrentPhase != Phase.Stash || _config == null) return false;
            List<string> ids = IsShopOpen ? _shownSell : _shownStash;
            if (!ids.Contains(itemId)) return false;
            Sizes(ids, out int[] w, out int[] h);
            bool moved = StashLayout().Move(_config.StashColumns, _config.StashRows, ids, w, h, ids.IndexOf(itemId), column, row);
            AfterLayoutChange();
            return moved;
        }

        /// <summary>Moves a bag item so its block's top left is on cell (column, row); false when that is off the bag or taken.</summary>
        public bool MoveInBag(string itemId, int column, int row)
        {
            if (CurrentPhase != Phase.Stash || _config == null || ChosenClass == null) return false;
            var ids = new List<string>(_shownPack);
            if (!ids.Contains(itemId)) return false;
            Sizes(ids, out int[] w, out int[] h);
            bool moved = BagLayout(ChosenClass).Move(_config.BagColumns, _config.BagRows, ids, w, h, ids.IndexOf(itemId), column, row);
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
            else if (_built) RefreshStashPanel();
        }

        // What takes room in the bag: everything packed but the weapon in hand.
        private List<string> BagIds(Dictionary<string, int> packed)
        {
            var ids = new List<string>(packed.Keys);
            if (ChosenClass != null) ids.Remove(ChosenClass.WeaponItemId);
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
            if (_built) RefreshStashPanel();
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
            Save();
            Time.timeScale = 1f;
            SceneManager.LoadScene(map.SceneName);
            return true;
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
                    Toast($"Bring {q.Count} {ItemName(q.ItemId).ToLowerInvariant()} first.");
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
                rows.Add(new ShopRow
                {
                    Text = $"<b>{q.Title}</b>\n<size=13><i>{q.Pitch}</i></size>\nBring {q.Count} {ItemName(q.ItemId).ToLowerInvariant()}  <size=13>(have {have})</size>\n"
                        + (ready ? $"<color=#7CE08F>Hand in for {q.Reward} gold</color>" : $"Pays {q.Reward} gold"),
                    Enabled = ready,
                    Icon = ItemIcon(q.ItemId),
                });
            }
            if (rows.Count == 0) rows.Add(new ShopRow { Text = "No more work for now.", Enabled = false });
            return rows.ToArray();
        }

        // ---------- the screens ----------

        private void BuildHubUi(RectTransform root)
        {
            _lobby = new LobbyScreen(root, _config.BagColumns, _config.BagRows);
            _showcase = LobbyShowcase.Create(transform);
            _lobby.MapClicked += i => { if (!TravelToMap(i) && i != MapIndex()) Toast("That map is not in this build."); };
            _lobby.StartClicked += () => { if (!BeginRaid()) Toast("No weapon in the stash for this class."); };
            _lobby.ResetClicked += ResetStash;
            _packScreen = new PackScreen(root, _config.BagColumns, _config.BagRows, _config.StashColumns, _config.StashRows);
            _packScreen.StashClicked += i => { if (i < _shownStash.Count) PackAdd(_shownStash[i]); };
            _packScreen.PackClicked += i => { if (i < _shownPack.Count) PackRemove(_shownPack[i]); };
            _packScreen.StashDraggedToBag += (i, c, r) => { if (i < _shownStash.Count) PackAddAt(_shownStash[i], c, r); };
            _packScreen.PackDraggedToStash += (i, c, r) => { if (i < _shownPack.Count) PackRemoveAt(_shownPack[i], c, r); };
            _packScreen.StashMoved += (i, c, r) => { if (i < _shownStash.Count && !MoveInStash(_shownStash[i], c, r)) Toast("No room there."); };
            _packScreen.PackMoved += (i, c, r) => { if (i < _shownPack.Count && !MoveInBag(_shownPack[i], c, r)) Toast("No room there."); };
            _packScreen.UsualClicked += PackUsualKit;
            _hubBar = new HubBar(root);
            _hubBar.TabClicked += ShowTab;
        }

        // Shows the tab bar and the current screen, each with fresh contents (stash phase).
        private void ShowHub()
        {
            if (_hubBar == null || CurrentPhase != Phase.Stash) return;
            bool trader = _tab == HubTab.Trader && _shopConfig != null && _shopScreen != null;
            if (_tab == HubTab.Trader && !trader) _tab = HubTab.Lobby;
            _lobby.Panel.gameObject.SetActive(_tab == HubTab.Lobby);
            if (_showcase != null) _showcase.SetVisible(_tab == HubTab.Lobby);
            _packScreen.Panel.gameObject.SetActive(_tab == HubTab.Stash);
            _stashPanel.gameObject.SetActive(_tab == HubTab.Character);
            if (_shopScreen != null) _shopScreen.SetOpen(trader);
            if (_tab == HubTab.Lobby) RefreshLobby();
            if (_tab == HubTab.Stash) RefreshPack();
            if (trader) RefreshShop();
            _hubBar.Show(true, _tab, Stash.Gold);
        }

        private void HideHub()
        {
            if (_hubBar == null) return;
            _hubBar.Show(false, _tab, 0);
            _lobby.Panel.gameObject.SetActive(false);
            if (_showcase != null) _showcase.SetVisible(false);
            _packScreen.Panel.gameObject.SetActive(false);
            if (_stashPanel != null) _stashPanel.gameObject.SetActive(false);
            if (_shopScreen != null) _shopScreen.SetOpen(false);
        }

        // Tab (or the gamepad's shoulder buttons) steps through the screens.
        private void HandleHubKeys(Keyboard kb, Gamepad pad)
        {
            int step = 0;
            if (kb != null && kb.tabKey.wasPressedThisFrame) step = kb.shiftKey.isPressed ? -1 : 1;
            if (pad != null && pad.rightShoulder.wasPressedThisFrame) step = 1;
            if (pad != null && pad.leftShoulder.wasPressedThisFrame) step = -1;
            if (step == 0) return;
            const int count = 4;
            for (int i = 1; i <= count; i++)
            {
                var next = (HubTab)((((int)_tab + step * i) % count + count) % count);
                if (next == HubTab.Trader && _shopConfig == null) continue;
                ShowTab(next);
                return;
            }
        }

        private void RefreshLobby()
        {
            var view = new LobbyView();
            int current = MapIndex();
            if (_config.Maps != null && _config.Maps.Length > 0 && current >= 0)
            {
                view.Maps = new ChoiceView[_config.Maps.Length];
                for (int i = 0; i < _config.Maps.Length; i++)
                {
                    MapEntry map = _config.Maps[i];
                    bool loadable = !string.IsNullOrEmpty(map.SceneName) && Application.CanStreamedLevelBeLoaded(map.SceneName);
                    view.Maps[i] = new ChoiceView
                    {
                        Title = map.DisplayName,
                        Detail = i == current ? "You are here" : loadable ? "Travel here" : "Not in this build",
                        Selected = i == current,
                        Available = loadable,
                    };
                }
            }
            else view.Maps = new[] { new ChoiceView { Title = CurrentMapName, Detail = "You are here", Selected = true, Available = true } };

            ClassConfig cls = ChosenClass;
            string weapon = cls != null ? cls.WeaponItemId : null;
            view.ClassName = cls != null ? cls.DisplayName.ToUpperInvariant() : "";
            view.WeaponName = string.IsNullOrEmpty(weapon) ? "" : ItemName(weapon);
            _sb.Clear();
            AppendNames(ChosenSkills, s => ClassKits.DisplayName(s), "");
            AppendNames(ChosenPerks, p => ClassKits.DisplayName(p), ChosenSkills.Count > 0 ? "  ·  " : "");
            view.Kit = _sb.ToString();
            if (_showcase != null) _showcase.Show(_config.ModelFor(weapon), cls != null && cls.HeldModel != null ? cls.HeldParts : null);
            view.Showcase = _showcase != null && _showcase.Showing != null ? _showcase.Texture : null;
            view.WeaponPhoto = string.IsNullOrEmpty(weapon) ? null : ItemIcon(weapon);
            if (_showcase != null) _showcase.SetVisible(_tab == HubTab.Lobby);

            Dictionary<string, int> loadout = CurrentLoadout();
            List<string> bagIds = BagIds(loadout);
            var bag = new List<PackSlot>();
            bool enough = string.IsNullOrEmpty(weapon) || !loadout.ContainsKey(weapon) || Stash.Items.Count(weapon) >= loadout[weapon];
            foreach (string id in bagIds)
            {
                PackSlot slot = GridSlot(id, loadout[id]);
                if (Stash.Items.Count(id) < loadout[id])
                {
                    enough = false;
                    slot.Enabled = false;
                    slot.Note = "<color=#D23A2A>None left in the stash.</color>";
                }
                bag.Add(slot);
            }
            if (cls != null) PlaceSlots(BagLayout(cls), _config.BagColumns, _config.BagRows, bagIds, bag, record: false);
            view.Bag = bag.ToArray();
            view.Summary = enough
                ? "<color=#D9A39A>Everything in your bag is lost if you die.</color>"
                : "<color=#D23A2A>Something in your bag is no longer in the stash.</color>";
            view.CanStart = enough;
            _lobby.Show(view);
        }

        private void AppendNames<T>(IReadOnlyList<T> list, System.Func<T, string> name, string lead)
        {
            for (int i = 0; i < list.Count; i++) _sb.Append(i == 0 ? lead : ", ").Append(name(list[i]));
        }

        private void RefreshPack()
        {
            Dictionary<string, int> packed = CurrentLoadout();
            string weapon = ChosenClass != null ? ChosenClass.WeaponItemId : null;
            ClassRoster roster = _caster != null ? _caster.Roster : null;

            // The stash: what is left after packing; things that can come first, then the rest.
            var ids = new List<string>(Stash.Items.Counts.Keys);
            ids.Sort((a, b) => CanBring(a) != CanBring(b) ? (CanBring(a) ? -1 : 1) : string.CompareOrdinal(ItemName(a), ItemName(b)));
            _shownStash.Clear();
            var stash = new List<PackSlot>();
            foreach (string id in ids)
            {
                packed.TryGetValue(id, out int out_);
                int left = Stash.Items.Count(id) - out_;
                if (left <= 0) continue;
                bool can = CanBring(id);
                _shownStash.Add(id);
                PackSlot slot = GridSlot(id, left);
                slot.Enabled = can;
                slot.Note = can ? null : IsTreasure(id) ? "<color=#D9C08A>Treasure: sell it at the trader.</color>" : roster != null && roster.IsClassWeapon(id) ? "Another class's weapon." : null;
                slot.Tip = can ? "Click: pack one.  Drag to the bag: pack them all." : null;
                if (IsOtherOwnWeapon(id))
                {
                    slot.Note = "Click: wield this instead.";
                    slot.Tip = "Click or drag: make this your weapon.";
                }
                stash.Add(slot);
            }

            // The bag: everything packed but the weapon, which is in hand and shown on its own.
            List<string> packIds = BagIds(packed);
            packIds.Sort((a, b) => string.CompareOrdinal(ItemName(a), ItemName(b)));
            _shownPack.Clear();
            var pack = new List<PackSlot>();
            int total = 0;
            foreach (string id in packIds)
            {
                _shownPack.Add(id);
                total += packed[id];
                bool missing = Stash.Items.Count(id) < packed[id];
                PackSlot slot = GridSlot(id, packed[id]);
                slot.Note = missing ? "<color=#D23A2A>None left in the stash.</color>" : null;
                slot.Tip = "Click: put one back.  Drag to the stash: put them all back.";
                pack.Add(slot);
            }

            ClassConfig cls = ChosenClass;
            PackSlot weaponSlot = default;
            _sb.Clear();
            if (cls != null)
            {
                if (!string.IsNullOrEmpty(weapon))
                {
                    weaponSlot = GridSlot(weapon, 1);
                    weaponSlot.Enabled = true;
                    weaponSlot.Note = Stash.Items.Count(weapon) > 0 ? "Your weapon: it always comes." : "<color=#D23A2A>None in the stash: buy one at the trader.</color>";
                }
                _sb.Append("<color=#C79A3D>SKILLS</color>\n");
                for (int i = 0; i < ChosenSkills.Count; i++) _sb.Append(ClassKits.DisplayName(ChosenSkills[i])).Append('\n');
                _sb.Append("\n<color=#C79A3D>PERKS</color>\n");
                for (int i = 0; i < ChosenPerks.Count; i++) _sb.Append(ClassKits.DisplayName(ChosenPerks[i])).Append('\n');
            }
            PlaceSlots(StashLayout(), _config.StashColumns, _config.StashRows, _shownStash, stash, record: true);
            if (cls != null) PlaceSlots(BagLayout(cls), _config.BagColumns, _config.BagRows, _shownPack, pack, record: true);
            int kinds = 0;
            foreach (string id in Stash.Items.Counts.Keys) if (Stash.Items.Count(id) > 0) kinds++;
            _packScreen.Show(new PackView
            {
                Stash = stash.ToArray(),
                Bringing = pack.ToArray(),
                BringingHeader = $"YOUR BAG  ·  {total} {(total == 1 ? "item" : "items")}{(HasCustomPack ? "" : "  <size=16>(the usual kit)</size>")}",
                StashHeader = $"YOUR STASH  ·  {kinds} {(kinds == 1 ? "kind" : "kinds")} of item",
                Weapon = weaponSlot,
                ClassName = cls != null ? cls.DisplayName : "",
                Kit = _sb.ToString(),
            });
        }

        /// <summary>The name shown for an item: a treasure's own name, else its id in plain words.</summary>
        public string ItemName(string itemId)
        {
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

        // An item's block for a grid: its picture, name, count and size; brass-framed when it is treasure.
        private PackSlot GridSlot(string itemId, int count)
        {
            var slot = new PackSlot { Icon = ItemIcon(itemId), Name = ItemName(itemId), Count = count, Enabled = true };
            if (_config != null) _config.SizeOf(itemId, out slot.Width, out slot.Height);
            if (IsTreasure(itemId)) slot.Frame = UiSkin.Brass;
            return slot;
        }

        private Sprite ItemIcon(string itemId)
        {
            Sprite photo = _config != null ? _config.IconFor(itemId) : null;
            return photo != null ? photo : ItemArt.Icon(itemId);
        }
    }
}
