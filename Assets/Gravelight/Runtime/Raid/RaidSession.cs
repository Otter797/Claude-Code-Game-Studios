using System.Collections.Generic;
using System.Text;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Skills;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>
    /// Build step 2's raid loop in the greybox room. Flow:
    /// stash screen (game paused) → Enter takes the loadout out of the stash and starts the raid →
    /// pick chest locks for loot, hold F at the exit to extract → summary → Enter reloads into the stash.
    /// Dying loses the raid's loot and all carried gear; the stash is saved at each step.
    /// </summary>
    public sealed partial class RaidSession : MonoBehaviour
    {
        /// <summary>Where the raid is.</summary>
        public enum Phase { Stash, Raid, Summary }

        [SerializeField] private RaidConfig _config;
        [SerializeField] private LockpickConfig _lockpickConfig;
        [SerializeField] private FighterController _player;
        [SerializeField] private CombatHud _combatHud;
        [SerializeField] private Step1Session _step1Session;
        [SerializeField] private LockedChest[] _chests = new LockedChest[0];
        [SerializeField] private ExitPoint[] _exits = new ExitPoint[0];
        [SerializeField] private ManorNavigator _navigator;

        private readonly Dictionary<Component, LockpickModel> _locks = new Dictionary<Component, LockpickModel>();
        [SerializeField] private LockedDoor[] _doors = new LockedDoor[0];
        private readonly ScriptedFighterInput _idleInput = new ScriptedFighterInput();
        private readonly StringBuilder _sb = new StringBuilder();
        private IFighterInput _savedInput;
        private bool _persist = true;
        private bool _built;
        private float _extractProgress;

        [SerializeField] private LootConfig _loot;
        [SerializeField] private LootInteractable[] _lootSpots = new LootInteractable[0];
        [SerializeField] private ClueNote[] _clues = new ClueNote[0];
        private LootMinigameHost _lootHost;
        private LootInteractable _looted;   // what is or was last tried there
        private SkillCaster _caster;
        private int _classIndex;
        private readonly Dictionary<PlayerClass, LoadoutPicker<SkillId>> _skillPicks = new Dictionary<PlayerClass, LoadoutPicker<SkillId>>();
        private readonly Dictionary<PlayerClass, LoadoutPicker<PerkId>> _perkPicks = new Dictionary<PlayerClass, LoadoutPicker<PerkId>>();
        private readonly List<string> _savedLoadouts = new List<string>();
        private LockpickMinigame _minigame;

        /// <summary>Current phase.</summary>
        public Phase CurrentPhase { get; private set; } = Phase.Stash;
        /// <summary>The stash (always safe).</summary>
        public StashModel Stash { get; private set; }
        /// <summary>What is at risk in the current raid, or null outside one.</summary>
        public RaidCarry Carry { get; private set; }
        /// <summary>How the last raid ended.</summary>
        public RaidSummary LastSummary { get; private set; }
        /// <summary>Extraction progress, 0..1.</summary>
        public float ExtractProgress => _config != null && _config.ExtractHoldTime > 0f ? _extractProgress / _config.ExtractHoldTime : 0f;
        /// <summary>The lockpicking screen.</summary>
        public LockpickMinigame Minigame => _minigame;
        /// <summary>The room's chests.</summary>
        public IReadOnlyList<LockedChest> Chests => _chests;
        /// <summary>All exits, open or barred.</summary>
        public IReadOnlyList<ExitPoint> Exits => _exits;
        /// <summary>The first open exit (the first exit before a raid starts), or null.</summary>
        public ExitPoint Exit
        {
            get
            {
                foreach (ExitPoint e in _exits) if (e != null && e.IsOpen) return e;
                return _exits.Length > 0 ? _exits[0] : null;
            }
        }
        /// <summary>The class chosen on the stash screen, armed with its chosen weapon; null without a roster.</summary>
        public ClassConfig ChosenClass => Armed(ChosenBaseClass);

        /// <summary>The class chosen on the stash screen as configured (its own weapon), or null.</summary>
        public ClassConfig ChosenBaseClass =>
            _caster != null && _caster.Roster != null && _classIndex >= 0 && _classIndex < _caster.Roster.Classes.Length
                ? _caster.Roster.Classes[_classIndex] : null;

        // ---------- the weapon each class takes ----------

        private const string WeaponPrefKey = "Gravelight.Weapon.";
        private readonly Dictionary<PlayerClass, string> _weaponChoice = new Dictionary<PlayerClass, string>();
        private ClassConfig _armedFrom;
        private string _armedWith;
        private ClassConfig _armed;

        /// <summary>The weapon item <paramref name="cls"/> takes: the one picked for it while the stash holds it, else its own.</summary>
        public string WeaponOf(ClassConfig cls)
        {
            if (cls == null) return null;
            if (!_weaponChoice.TryGetValue(cls.Class, out string id))
            {
                id = _persist ? PlayerPrefs.GetString(WeaponPrefKey + cls.Class, "") : "";
                _weaponChoice[cls.Class] = id;
            }
            if (string.IsNullOrEmpty(id) || id == cls.WeaponItemId || !cls.CanWield(id)) return cls.WeaponItemId;
            // Between raids a weapon the stash no longer holds (lost on a death) gives way to the class's own.
            if (CurrentPhase == Phase.Stash && Stash != null && Stash.Items.Count(id) <= 0) return cls.WeaponItemId;
            return id;
        }

        /// <summary>
        /// Makes <paramref name="itemId"/> the chosen class's weapon (stash phase or before a raid).
        /// </summary>
        /// <returns>False when the class cannot wield it.</returns>
        public bool SelectWeapon(string itemId)
        {
            ClassConfig cls = ChosenBaseClass;
            if (cls == null || !cls.CanWield(itemId)) return false;
            if (itemId != cls.WeaponItemId && Stash != null && Stash.Items.Count(itemId) <= 0) return false;
            _weaponChoice[cls.Class] = itemId;
            if (_persist)
            {
                PlayerPrefs.SetString(WeaponPrefKey + cls.Class, itemId);
                PlayerPrefs.Save();
            }
            if (CurrentPhase == Phase.Stash && _caster != null) _caster.ApplyClass(ChosenClass, ChosenSkills, ChosenPerks);
            if (_built && CurrentPhase == Phase.Stash) RefreshMenus();
            return true;
        }

        // The class config with its chosen weapon overlaid (one copy kept for the current choice).
        private ClassConfig Armed(ClassConfig cls)
        {
            if (cls == null) return null;
            string weapon = WeaponOf(cls);
            if (weapon == cls.WeaponItemId) return cls;
            if (_armed != null && _armedFrom == cls && _armedWith == weapon) return _armed;
            if (_armed != null && _armed != cls) Destroy(_armed);
            _armedFrom = cls;
            _armedWith = weapon;
            _armed = cls.WithWeapon(weapon);
            return _armed;
        }

        /// <summary>The chest or exit the player is aiming at, or null.</summary>
        public Component Target { get; private set; }

        /// <summary>Wires dependencies (used by ArenaBuilder).</summary>
        public void Configure(RaidConfig config, LockpickConfig lockpick, FighterController player, CombatHud hud,
            Step1Session step1, LockedChest[] chests, ExitPoint[] exits)
        {
            _config = config;
            _lockpickConfig = lockpick;
            _player = player;
            _combatHud = hud;
            _step1Session = step1;
            _chests = chests ?? new LockedChest[0];
            _exits = exits ?? new ExitPoint[0];
        }

        /// <summary>Loot interactions and clue notes (manor only).</summary>
        public void SetLoot(LootConfig loot, LootInteractable[] spots, ClueNote[] clues)
        {
            _loot = loot;
            _lootSpots = spots ?? new LootInteractable[0];
            _clues = clues ?? new ClueNote[0];
        }

        /// <summary>The loot interactions.</summary>
        public IReadOnlyList<LootInteractable> LootSpots => _lootSpots;
        /// <summary>The clue notes.</summary>
        public IReadOnlyList<ClueNote> Clues => _clues;
        /// <summary>The loot minigame host.</summary>
        public LootMinigameHost LootHost => _lootHost;

        /// <summary>Locked doors anyone can pick (manor only).</summary>
        public void SetDoors(LockedDoor[] doors) => _doors = doors ?? new LockedDoor[0];

        /// <summary>The locked doors.</summary>
        public IReadOnlyList<LockedDoor> Doors => _doors;

        /// <summary>Opens the lock screen on <paramref name="door"/> (also used by tests).</summary>
        public bool TryStartLockpicking(LockedDoor door)
        {
            if (door == null || door.IsOpen) return false;
            return StartLock(door, door.Tier, () =>
            {
                door.Open(_player != null ? _player.transform.position : door.transform.position - door.transform.forward);
                MakeNoise(door.transform.position, 6f);
            });
        }

        /// <summary>Room-and-door map, for the room name banner (manor only).</summary>
        public void SetNavigator(ManorNavigator navigator) => _navigator = navigator;

        /// <summary>
        /// Starts a raid from a fresh starter stash that is never saved (scripted demo, tests),
        /// so the player's real stash is not touched.
        /// </summary>
        public bool BeginEphemeralRaid() => BeginEphemeralRaid(null);

        /// <summary>As <see cref="BeginEphemeralRaid()"/>, as <paramref name="playerClass"/> when given.</summary>
        public bool BeginEphemeralRaid(PlayerClass? playerClass)
        {
            _persist = false;
            EnsureCaster();
            StashStore.Loot = _loot;
            Stash = StashStore.CreateStarter(_config, _caster != null ? _caster.Roster : null);
            if (playerClass.HasValue) SelectClass(playerClass.Value);
            return BeginRaid();
        }

        /// <summary>Chooses the class on the stash screen.</summary>
        /// <returns>False when the class is not in the roster or not playable yet.</returns>
        public bool SelectClass(PlayerClass playerClass)
        {
            EnsureCaster();
            if (_caster == null || _caster.Roster == null) return false;
            ClassConfig[] classes = _caster.Roster.Classes;
            for (int i = 0; i < classes.Length; i++)
            {
                if (classes[i] == null || classes[i].Class != playerClass) continue;
                if (!classes[i].Playable) return false;
                _classIndex = i;
                if (CurrentPhase == Phase.Stash) _caster.ApplyClass(ChosenClass, SkillPicks(classes[i]).Chosen, PerkPicks(classes[i]).Chosen);   // preview
                if (_built && CurrentPhase == Phase.Stash) RefreshMenus();
                return true;
            }
            return false;
        }

        /// <summary>
        /// The usual kit for the chosen class: RaidConfig.Loadout without any class weapon, plus the
        /// chosen class's weapon and tools, as far as the stash has them.
        /// </summary>
        public Dictionary<string, int> DefaultLoadout()
        {
            Dictionary<string, int> loadout = _config.LoadoutDictionary();
            ClassRoster roster = _caster != null ? _caster.Roster : null;
            ClassConfig chosen = ChosenClass;
            if (roster == null || chosen == null) return loadout;
            var result = new Dictionary<string, int>();
            foreach (KeyValuePair<string, int> pair in loadout)
                if (!roster.IsClassWeapon(pair.Key)) result[pair.Key] = pair.Value;
            if (!string.IsNullOrEmpty(chosen.WeaponItemId)) result[chosen.WeaponItemId] = 1;
            if (_loot != null)
            {
                AddTools(result, _loot.CommonTools);
                AddTools(result, _loot.ToolsFor(chosen.Class));
                if (_loot.TakeIfOwned != null && Stash != null)
                    foreach (ItemCount item in _loot.TakeIfOwned)
                        if (!string.IsNullOrEmpty(item.ItemId) && Stash.Items.Count(item.ItemId) >= item.Count) AddTools(result, new[] { item });
            }
            if (chosen.ExtraLoadout != null)
                foreach (ItemCount extra in chosen.ExtraLoadout)
                    if (!string.IsNullOrEmpty(extra.ItemId) && extra.Count > 0)
                    {
                        result.TryGetValue(extra.ItemId, out int have);
                        result[extra.ItemId] = have + extra.Count;
                    }
            return TakeWhatYouHave(result, chosen.WeaponItemId);
        }

        // Only the weapon is required: tools and ammo come along as far as the stash has them,
        // so a player who lost everything can still raid with a loaner weapon (build step 7).
        private Dictionary<string, int> TakeWhatYouHave(Dictionary<string, int> wanted, string weaponId)
        {
            if (Stash == null) return wanted;
            var taken = new Dictionary<string, int>();
            foreach (KeyValuePair<string, int> pair in wanted)
            {
                int count = pair.Key == weaponId ? pair.Value : Mathf.Min(pair.Value, Stash.Items.Count(pair.Key));
                if (count > 0) taken[pair.Key] = count;
            }
            return taken;
        }

        /// <summary>Skills chosen for the chosen class (slot order).</summary>
        public IReadOnlyList<SkillId> ChosenSkills => ChosenClass != null ? SkillPicks(ChosenClass).Chosen : (IReadOnlyList<SkillId>)new SkillId[0];
        /// <summary>Perks chosen for the chosen class.</summary>
        public IReadOnlyList<PerkId> ChosenPerks => ChosenClass != null ? PerkPicks(ChosenClass).Chosen : (IReadOnlyList<PerkId>)new PerkId[0];

        /// <summary>Chooses or un-chooses a skill of the chosen class (at most two; a third drops the oldest).</summary>
        public bool ToggleSkill(SkillId skill)
        {
            ClassConfig cls = ChosenClass;
            if (cls == null || CurrentPhase != Phase.Stash) return false;
            if (ClassKits.Owns(cls.Class, skill) && !IsUnlocked(cls, skill))
            {
                Toast($"The trainer teaches {ClassKits.DisplayName(skill)}.");
                return false;
            }
            bool changed = SkillPicks(cls).Toggle(skill, s => ClassKits.Owns(cls.Class, s) && SkillCaster.IsBuilt(s) && IsUnlocked(cls, s));
            if (changed) OnLoadoutChanged();
            return changed;
        }

        /// <summary>Chooses or un-chooses a perk of the chosen class (at most two; a third drops the oldest).</summary>
        public bool TogglePerk(PerkId perk)
        {
            ClassConfig cls = ChosenClass;
            if (cls == null || CurrentPhase != Phase.Stash) return false;
            if (ClassKits.Owns(cls.Class, perk) && !IsUnlocked(cls, perk))
            {
                Toast($"The trainer teaches {ClassKits.DisplayName(perk)}.");
                return false;
            }
            bool changed = PerkPicks(cls).Toggle(perk, p => ClassKits.Owns(cls.Class, p) && SkillCaster.IsBuilt(p) && IsUnlocked(cls, p));
            if (changed) OnLoadoutChanged();
            return changed;
        }

        private void OnLoadoutChanged()
        {
            _caster.ApplyClass(ChosenClass, ChosenSkills, ChosenPerks);
            Save();
            if (_built) RefreshMenus();
        }

        private LoadoutPicker<SkillId> SkillPicks(ClassConfig cls)
        {
            if (_skillPicks.TryGetValue(cls.Class, out LoadoutPicker<SkillId> picker)) return picker;
            picker = new LoadoutPicker<SkillId>(LoadoutRules.MaxSkills);
            IEnumerable<SkillId> start = cls.DefaultSkills;
            if (TryParseSaved(cls.Class, out List<SkillId> saved, out _)) start = saved;
            picker.Set(start, s => ClassKits.Owns(cls.Class, s) && SkillCaster.IsBuilt(s) && IsUnlocked(cls, s));
            _skillPicks[cls.Class] = picker;
            return picker;
        }

        private LoadoutPicker<PerkId> PerkPicks(ClassConfig cls)
        {
            if (_perkPicks.TryGetValue(cls.Class, out LoadoutPicker<PerkId> picker)) return picker;
            picker = new LoadoutPicker<PerkId>(LoadoutRules.MaxPerks);
            IEnumerable<PerkId> start = cls.DefaultPerks;
            if (TryParseSaved(cls.Class, out _, out List<PerkId> saved)) start = saved;
            picker.Set(start, p => ClassKits.Owns(cls.Class, p) && SkillCaster.IsBuilt(p) && IsUnlocked(cls, p));
            _perkPicks[cls.Class] = picker;
            return picker;
        }

        // Saved form: "Rogue|Vanish,SmokeBomb|Backstab,Ambusher".
        private bool TryParseSaved(PlayerClass cls, out List<SkillId> skills, out List<PerkId> perks)
        {
            skills = new List<SkillId>();
            perks = new List<PerkId>();
            foreach (string line in _savedLoadouts)
            {
                string[] parts = line.Split('|');
                if (parts.Length != 3 || parts[0] != cls.ToString()) continue;
                foreach (string s in parts[1].Split(','))
                    if (System.Enum.TryParse(s, out SkillId skill)) skills.Add(skill);
                foreach (string p in parts[2].Split(','))
                    if (System.Enum.TryParse(p, out PerkId perk)) perks.Add(perk);
                return true;
            }
            return false;
        }

        private List<string> LoadoutLines()
        {
            var lines = new List<string>();
            var done = new HashSet<PlayerClass>();
            foreach (KeyValuePair<PlayerClass, LoadoutPicker<SkillId>> pair in _skillPicks)
            {
                PerkPicks(_caster.Roster.Find(pair.Key));
                lines.Add($"{pair.Key}|{string.Join(",", pair.Value.Chosen)}|{string.Join(",", _perkPicks[pair.Key].Chosen)}");
                done.Add(pair.Key);
            }
            foreach (string line in _savedLoadouts)
            {
                string[] parts = line.Split('|');
                if (parts.Length == 3 && System.Enum.TryParse(parts[0], out PlayerClass c) && !done.Contains(c)) lines.Add(line);
            }
            AddPackLines(lines);
            return lines;
        }

        private static void AddTools(Dictionary<string, int> loadout, ItemCount[] items)
        {
            if (items == null) return;
            foreach (ItemCount item in items)
            {
                if (string.IsNullOrEmpty(item.ItemId) || item.Count <= 0) continue;
                loadout.TryGetValue(item.ItemId, out int have);
                loadout[item.ItemId] = have + item.Count;
            }
        }

        private void EnsureCaster()
        {
            if (_caster == null && _player != null) _caster = _player.GetComponent<SkillCaster>();
        }

        /// <summary>Takes the loadout out of the stash and starts the raid.</summary>
        /// <returns>False when the stash lacks the loadout.</returns>
        public bool BeginRaid()
        {
            if (CurrentPhase != Phase.Stash) return false;
            if (!RaidResolver.TryStartRaid(Stash, CurrentLoadout(), out RaidCarry carry)) return false;
            Carry = carry;
            BeginTally();
            if (ChosenClass != null) _caster.ApplyClass(ChosenClass, ChosenSkills, ChosenPerks);
            HookUpArrows();
            Save();
            RandomizeRaid();
            RollFreeLoot();
            if (_navigator != null) _navigator.FeelOut();   // some of the chests are gone
            StartClock();

            foreach (LockedChest chest in _chests)
            {
                if (chest == null) continue;
                int gold = Random.Range(_config.ChestGold.x, _config.ChestGold.y + 1);
                string item = null;
                if (_config.TreasureItems.Length > 0 && Random.value < _config.TreasureChance)
                    item = _config.TreasureItems[Random.Range(0, _config.TreasureItems.Length)];
                LockTier tier = LockTiers.Roll(_lockpickConfig.Tiers, Random.value);
                gold = Mathf.RoundToInt(gold * _lockpickConfig.Tuning(tier).GoldMultiplier);
                chest.SetContents(gold, item, tier);
            }

            OpenRandomExits();
            foreach (LootInteractable l in _lootSpots)
            {
                if (l == null) continue;
                l.Roll();
                l.Ready(_loot);
                if (ChosenClass != null) l.ShowGlintFor(ChosenClass.Class);
            }

            CurrentPhase = Phase.Raid;
            Time.timeScale = 1f;
            SetMenuCursor(false);
            RestorePlayerInput();
            HideMenus();   // does nothing when started before Start built them
            ShowWaysOut();
            return true;
        }

        /// <summary>Opens the lock screen on <paramref name="chest"/> (also used by the demo).</summary>
        public bool TryStartLockpicking(LockedChest chest)
        {
            if (CurrentPhase != Phase.Raid || chest == null || chest.IsOpen || !chest.gameObject.activeInHierarchy || _minigame.IsActive) return false;
            if (Carry.Gear.Count(_config.LockpickId) <= 0)
            {
                Toast("Locked. You need a lockpick.");
                return false;
            }

            return StartLock(chest, chest.Tier, () => OpenChest(chest));
        }

        // Shared by chests and doors: one lock (and sweet spot) per object for the whole raid.
        private bool StartLock(Component key, LockTier tier, System.Action onOpened)
        {
            if (CurrentPhase != Phase.Raid || _minigame.IsActive) return false;
            if (Carry.Gear.Count(_config.LockpickId) <= 0)
            {
                Toast("Locked. You need a lockpick.");
                return false;
            }
            if (!_locks.TryGetValue(key, out LockpickModel lockModel))
            {
                LockpickSettings settings = _lockpickConfig.ToSettings(tier);
                settings.PickDurability *= _player.Modifiers.PickDurability;   // Light Fingers
                lockModel = new LockpickModel(settings, _lockpickConfig.RandomSweetSpot());
                _locks[key] = lockModel;
            }

            TakePlayerInput();
            _minigame.Begin(lockModel, tier,
                () => Carry.Gear.TryRemove(_config.LockpickId) && Carry.Gear.Count(_config.LockpickId) > 0,
                () => Carry.Gear.Count(_config.LockpickId),
                onOpened);
            return true;
        }

        /// <summary>The context loot minigames act through.</summary>
        public LootContext LootContext() => new LootContext
        {
            Player = _player,
            Carry = Carry,
            Config = _loot,
            Toast = t => Toast(t),
            ItemName = ItemName,
            MakeNoise = MakeNoise,
        };

        /// <summary>Tries a loot interaction (also used by the tour and tests): checks the class lock and item, then opens its minigame.</summary>
        public bool TryStartLoot(LootInteractable loot)
        {
            if (CurrentPhase != Phase.Raid || loot == null || _loot == null || loot.Done || _lootHost.IsActive || _minigame.IsActive) return false;
            LockCheck check = LootLocks.Check(ChosenClass != null ? ChosenClass.Class : PlayerClass.Fighter, loot.RequiredClass,
                loot.RequiredItem(_loot), id => Carry.Gear.Count(id) > 0);
            if (check != LockCheck.Ok)
            {
                Toast($"{loot.DisplayName}: {WhyNot(loot)}");
                return false;
            }
            LootContext ctx = LootContext();
            ctx.WorkedOn = loot.gameObject;
            TakePlayerInput();
            _looted = loot;
            _lootHost.Begin(loot.CreateGame(ctx), ctx, state =>
            {
                RestorePlayerInput();
                string message = loot.Resolve(state, ctx);
                if (!string.IsNullOrEmpty(message)) Toast(message, 3f);
            });
            return true;
        }

        // Why the player cannot try it; null when they can.
        private string WhyNot(LootInteractable loot)
        {
            PlayerClass me = ChosenClass != null ? ChosenClass.Class : PlayerClass.Fighter;
            switch (LootLocks.Check(me, loot.RequiredClass, loot.RequiredItem(_loot), id => Carry != null && Carry.Gear.Count(id) > 0))
            {
                case LockCheck.WrongClass: return $"only a {loot.RequiredClass.Value.ToString().ToLowerInvariant()} could manage this";
                case LockCheck.MissingItem: return $"needs {ItemName(loot.RequiredItem(_loot)).ToLowerInvariant()}";
                default: return null;
            }
        }

        private static void MakeNoise(Vector3 at, float radius)
        {
            var living = Enemies.BanditAI.Living;
            for (int i = living.Count - 1; i >= 0; i--) living[i].HearNoise(at, radius);
        }

        // Opens OpenExitCount exits at random and bars the rest.
        private void OpenRandomExits()
        {
            int n = _exits.Length;
            if (n == 0) return;
            int open = Mathf.Clamp(_config.OpenExitCount, 1, n);
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            for (int i = n - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            for (int k = 0; k < n; k++) _exits[order[k]].SetOpen(k < open);
        }

        // A bow shoots the raid's carried arrows.
        private void HookUpArrows()
        {
            var bow = _player.GetComponent<RangedAttack>();
            if (bow == null) return;
            if (!bow.enabled || bow.Config == null)
            {
                bow.AmmoSource = null;
                bow.AmmoCount = null;
                return;
            }
            string arrows = bow.Config.ArrowItemId;
            if (string.IsNullOrEmpty(arrows))
            {
                bow.AmmoSource = null;
                bow.AmmoCount = null;
            }
            else
            {
                bow.AmmoSource = () => Carry != null && Carry.Gear.TryRemove(arrows);
                bow.AmmoCount = () => Carry != null ? Carry.Gear.Count(arrows) : 0;
            }
            bow.OnOutOfArrows -= HandleOutOfArrows;
            bow.OnOutOfArrows += HandleOutOfArrows;
        }

        private void HandleOutOfArrows()
        {
            var ranged = _player != null ? _player.GetComponent<RangedAttack>() : null;
            BowConfig c = ranged != null ? ranged.Config : null;
            Toast(c == null ? "Out of arrows." : c.Mode == RangedMode.Magic ? "Not enough mana." : c.Mode == RangedMode.Thrown ? "No knives left: pick them up."
                : c.ArrowItemId == "bolts" ? "Out of bolts." : "Out of arrows.");
        }

        private void Save()
        {
            if (_persist) StashStore.Save(Stash, _config, ChosenClass != null ? ChosenClass.Class.ToString() : null,
                _caster != null && _caster.Roster != null ? LoadoutLines() : null);
        }

        private void OpenChest(LockedChest chest)
        {
            chest.Open(Carry);
            _player.NotifyLooted();
            // Scavenger: more gold and some arrows from every chest.
            PerkModifiers mods = _player.Modifiers;
            int bonusGold = Mathf.RoundToInt(chest.Gold * (mods.ChestGold - 1f));
            if (bonusGold > 0) Carry.AddLootGold(bonusGold);
            var bow = _player.GetComponent<RangedAttack>();
            if (mods.ChestArrows > 0 && bow != null && bow.enabled && bow.Config != null && !string.IsNullOrEmpty(bow.Config.ArrowItemId)) Carry.Gear.Add(bow.Config.ArrowItemId, mods.ChestArrows);
            _sb.Clear();
            _sb.Append("+").Append(chest.Gold).Append(" gold");
            if (!string.IsNullOrEmpty(chest.ItemId)) _sb.Append(", ").Append(ItemName(chest.ItemId).ToLowerInvariant());
            Toast(_sb.ToString());
        }

        private void Start()
        {
            if (_config == null || _lockpickConfig == null || _player == null) return;
            EnsureCaster();
            ClassRoster roster = _caster != null ? _caster.Roster : null;
            StashStore.Loot = _loot;
            if (Stash == null)
            {
                Stash = StashStore.LoadOrCreate(_config, roster, out string lastClass, out List<string> loadouts);
                _savedLoadouts.Clear();
                _savedLoadouts.AddRange(loadouts);
                _classIndex = roster != null ? Mathf.Clamp(roster.DefaultIndex, 0, Mathf.Max(0, roster.Classes.Length - 1)) : 0;
                if (!string.IsNullOrEmpty(lastClass) && System.Enum.TryParse(lastClass, out PlayerClass saved)) SelectClass(saved);
            }
            if (_combatHud != null) _combatHud.ShowDeathMessage = false;
            if (_step1Session != null) _step1Session.AllowRestart = false;
            _player.OnDied += HandlePlayerDied;
            _player.OnHitReceived += HandlePlayerHit;
            Enemies.BanditAI.Fell += HandleEnemyFell;
            BuildUi();

            if (CurrentPhase == Phase.Stash)
            {
                Time.timeScale = 0f;
                TakePlayerInput();
                SetMenuCursor(true);
                if (ChosenClass != null) _caster.ApplyClass(ChosenClass, ChosenSkills, ChosenPerks);
                OpenMenus();
            }
        }

        private void OnDestroy()
        {
            Enemies.BanditAI.Fell -= HandleEnemyFell;
            if (_player != null)
            {
                _player.OnDied -= HandlePlayerDied;
                _player.OnHitReceived -= HandlePlayerHit;
            }
            if (Time.timeScale == 0f) Time.timeScale = 1f;
        }

        private void Update()
        {
            if (!_built) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool confirm = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                           || (pad != null && pad.buttonSouth.wasPressedThisFrame);

            switch (CurrentPhase)
            {
                case Phase.Stash:
                    UpdateMenus(kb, pad);
                    break;

                case Phase.Raid:
                    _inside += Time.deltaTime;
                    TickClock(Time.deltaTime);
                    UpdateRaid();
                    break;

                case Phase.Summary:
                    UpdateEnd(confirm);
                    break;
            }
            UpdateDisplay();
        }

        private void UpdateRaid()
        {
            if (_lootHost != null && _lootHost.IsActive && _looted != null && _looted.IsLost) _lootHost.Close();   // a sleeper that something else has woken
            if (_minigame.IsActive || _player.IsDead || (_lootHost != null && _lootHost.IsActive))
            {
                Target = null;
                ClearTheMiddle();
                return;
            }

            NameTheRoom();
            Target = FindTarget();
            FighterInputFrame input = _player.LastInput;
            var exitTarget = Target as ExitPoint;
            bool atExit = exitTarget != null && exitTarget.IsOpen;

            if (atExit && input.InteractHeld) _extractProgress += Time.deltaTime;
            else _extractProgress = 0f;

            if (atExit && _extractProgress >= _config.ExtractHoldTime)
            {
                Extract();
                return;
            }

            if (Target is LockedChest chest && input.InteractPressed) TryStartLockpicking(chest);
            if (Target is LockedDoor lockedDoor && input.InteractPressed) TryStartLockpicking(lockedDoor);
            if (Target is LootInteractable loot && input.InteractPressed) TryStartLoot(loot);
            if (Target is ClueNote note && input.InteractPressed) Toast(note.Read(), 5f);
            if (Target is LootBarrel barrel && input.InteractPressed) TrySearchBarrel(barrel);
            if (Target is TreasurePickup pickup && input.InteractPressed) TryTakeTreasure(pickup);
            ShowPrompt(atExit && _extractProgress > 0f);
        }

        private Component FindTarget()
        {
            Transform eyes = _player.Eyes;
            if (eyes == null) return null;
            Component best = null;
            float bestAngle = _config.InteractMaxAngle;
            for (int i = 0; i < _chests.Length; i++)
            {
                LockedChest chest = _chests[i];
                // Chest spots the raid left empty are switched off: never offer them.
                if (chest == null || chest.IsOpen || !chest.gameObject.activeInHierarchy) continue;
                Consider(chest, chest.InteractPoint, eyes, ref best, ref bestAngle);
            }
            for (int i = 0; i < _exits.Length; i++)
                if (_exits[i] != null) Consider(_exits[i], _exits[i].InteractPoint, eyes, ref best, ref bestAngle);
            for (int i = 0; i < _doors.Length; i++)
                if (_doors[i] != null && !_doors[i].IsOpen) Consider(_doors[i], _doors[i].InteractPoint, eyes, ref best, ref bestAngle);
            if (_loot != null)
            {
                for (int i = 0; i < _lootSpots.Length; i++)
                {
                    LootInteractable l = _lootSpots[i];
                    if (l != null && l.IsOffered(_player, _loot)) Consider(l, l.InteractPoint, eyes, ref best, ref bestAngle);
                }
                for (int i = 0; i < _clues.Length; i++)
                    if (_clues[i] != null) Consider(_clues[i], _clues[i].InteractPoint, eyes, ref best, ref bestAngle);
            }
            ConsiderFreeLoot(eyes, ref best, ref bestAngle);
            return best;
        }

        private void Consider(Component candidate, Vector3 point, Transform eyes, ref Component best, ref float bestAngle)
        {
            Vector3 to = point - eyes.position;
            if (to.magnitude > _config.InteractRange) return;
            float angle = Vector3.Angle(eyes.forward, to);
            if (angle > bestAngle) return;
            bestAngle = angle;
            best = candidate;
        }

        private void HandlePlayerHit(DamageResult result)
        {
            if (result.Outcome == HitOutcome.NoEffect) return;
            _extractProgress = 0f;
            if (_lootHost != null && _lootHost.IsActive) _lootHost.Close();
            if (_minigame != null && _minigame.IsActive) _minigame.Close("A blow knocks you off the lock!");
        }

        /// <summary>True when the pause menu may open: on the main menu, where it holds the settings, or mid-raid with no lock or minigame up.</summary>
        public bool CanPause =>
            (CurrentPhase == Phase.Stash && _tab == HubTab.Home && !_curtain.IsDown)
            || (CurrentPhase == Phase.Raid && !InventoryOpen && _minigame != null && !_minigame.IsActive && (_lootHost == null || !_lootHost.IsActive)
                && _player != null && !_player.IsDead);

        /// <summary>Set by the inventory screen while it is open: nothing else opens over it, and the pointer is free.</summary>
        public bool InventoryOpen
        {
            get => _inventoryOpen;
            set
            {
                if (value == _inventoryOpen) return;
                _inventoryOpen = value;
                if (CurrentPhase == Phase.Raid) SetMenuCursor(value);
            }
        }

        private bool _inventoryOpen;

        private void SetMenuCursor(bool menu)
        {
            if (_step1Session != null) _step1Session.AutoLockCursor = !menu;
            if (!Application.isBatchMode) Step1Session.LockCursor(!menu);
        }

        /// <summary>Throws the stash away, with all that was packed, for a fresh starter kit (between raids).</summary>
        public void ResetStash()
        {
            if (CurrentPhase != Phase.Stash) return;
            Stash = StashStore.CreateStarter(_config, _caster != null ? _caster.Roster : null);
            _packs.Clear();
            _savedLoadouts.RemoveAll(line => line.StartsWith(PackLinePrefix + "|"));
            ForgetLayouts();
            Save();
            RefreshMenus();
            Toast("You start again with the starter kit.");
        }

        private void TakePlayerInput()
        {
            if (_player.CurrentInput != _idleInput) _savedInput = _player.CurrentInput;
            _idleInput.Move = Vector2.zero;
            _idleInput.BlockHeld = false;
            _player.SetInput(_idleInput);
        }

        private void RestorePlayerInput()
        {
            if (_savedInput != null && _player.CurrentInput == _idleInput) _player.SetInput(_savedInput);
        }

        private void HandleMinigameClosed(string reason)
        {
            RestorePlayerInput();
            if (!string.IsNullOrEmpty(reason) && CurrentPhase == Phase.Raid) Toast(reason);
        }

        private static int IndexOf<T>(IReadOnlyList<T> list, T item)
        {
            for (int i = 0; i < list.Count; i++)
                if (EqualityComparer<T>.Default.Equals(list[i], item)) return i;
            return -1;
        }

        private static string Pretty(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return itemId;
            string s = itemId.Replace('_', ' ');
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        private void BuildUi()
        {
            _screen = new RaidScreen(transform, _combatHud != null ? _combatHud.Margin : new Vector2(44f, 38f));
            ShowWaysOut();
            RectTransform root = UiKit.MakeCanvas(transform, "RaidCanvas", 110);      // what is worked on up close
            BuildMenus();

            if (EventSystem.current == null && FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }

            _end = new EndScreen(transform, _config);
            _end.WentOn += ReturnToStash;

            _lootHost = gameObject.AddComponent<LootMinigameHost>();
            _lootHost.Configure(root);

            _minigame = gameObject.AddComponent<LockpickMinigame>();
            _minigame.Configure(_lockpickConfig, root);
            _minigame.OnClosed += HandleMinigameClosed;

            _built = true;
        }
    }
}
