using System.Collections.Generic;
using System.Text;
using Gravelight.Combat;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.InputSystem;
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
    public sealed class RaidSession : MonoBehaviour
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

        private readonly Dictionary<LockedChest, LockpickModel> _locks = new Dictionary<LockedChest, LockpickModel>();
        private readonly ScriptedFighterInput _idleInput = new ScriptedFighterInput();
        private readonly StringBuilder _sb = new StringBuilder();
        private IFighterInput _savedInput;
        private bool _persist = true;
        private bool _built;
        private float _extractProgress;
        private float _summaryDelay;
        private string _toast;
        private float _toastTimer;

        private LockpickMinigame _minigame;
        private RectTransform _stashPanel;
        private Text _stashText;
        private RectTransform _summaryPanel;
        private Text _summaryText;
        private Text _carryText;
        private Text _prompt;
        private Image _extractFill;
        private Text _toastText;
        private Text _roomText;
        private string _lastRoom;
        private float _roomTimer;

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

        /// <summary>Room-and-door map, for the room name banner (manor only).</summary>
        public void SetNavigator(ManorNavigator navigator) => _navigator = navigator;

        /// <summary>
        /// Starts a raid from a fresh starter stash that is never saved (scripted demo, tests),
        /// so the player's real stash is not touched.
        /// </summary>
        public bool BeginEphemeralRaid()
        {
            _persist = false;
            Stash = StashStore.CreateStarter(_config);
            return BeginRaid();
        }

        /// <summary>Takes the loadout out of the stash and starts the raid.</summary>
        /// <returns>False when the stash lacks the loadout.</returns>
        public bool BeginRaid()
        {
            if (CurrentPhase != Phase.Stash) return false;
            if (!RaidResolver.TryStartRaid(Stash, _config.LoadoutDictionary(), out RaidCarry carry)) return false;
            Carry = carry;
            if (_persist) StashStore.Save(Stash, _config);

            foreach (LockedChest chest in _chests)
            {
                if (chest == null) continue;
                int gold = Random.Range(_config.ChestGold.x, _config.ChestGold.y + 1);
                string item = null;
                if (_config.TreasureItems.Length > 0 && Random.value < _config.TreasureChance)
                    item = _config.TreasureItems[Random.Range(0, _config.TreasureItems.Length)];
                chest.SetContents(gold, item);
            }

            OpenRandomExits();

            CurrentPhase = Phase.Raid;
            Time.timeScale = 1f;
            RestorePlayerInput();
            _stashPanel.gameObject.SetActive(false);
            return true;
        }

        /// <summary>Opens the lock screen on <paramref name="chest"/> (also used by the demo).</summary>
        public bool TryStartLockpicking(LockedChest chest)
        {
            if (CurrentPhase != Phase.Raid || chest == null || chest.IsOpen || _minigame.IsActive) return false;
            if (Carry.Gear.Count(_config.LockpickId) <= 0)
            {
                Toast("Locked. You need a lockpick.");
                return false;
            }

            if (!_locks.TryGetValue(chest, out LockpickModel lockModel))
            {
                lockModel = new LockpickModel(_lockpickConfig.ToSettings(), _lockpickConfig.RandomSweetSpot());
                _locks[chest] = lockModel;
            }

            TakePlayerInput();
            _minigame.Begin(lockModel,
                () => Carry.Gear.TryRemove(_config.LockpickId) && Carry.Gear.Count(_config.LockpickId) > 0,
                () => Carry.Gear.Count(_config.LockpickId),
                () => OpenChest(chest));
            return true;
        }

        /// <summary>Extracts now (end of the exit channel; also used by tests).</summary>
        public void Extract()
        {
            if (CurrentPhase != Phase.Raid) return;
            if (_minigame.IsActive) _minigame.Close("");
            LastSummary = RaidResolver.Extract(Stash, Carry);
            if (_persist) StashStore.Save(Stash, _config);
            ShowSummary(0f);
        }

        // Opens OpenExitCount exits at random and bars the rest; tells the player which.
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
            if (n <= 1) return;

            _sb.Clear();
            _sb.Append("Open exits tonight: ");
            bool first = true;
            foreach (ExitPoint e in _exits)
            {
                if (!e.IsOpen) continue;
                if (!first) _sb.Append(", ");
                first = false;
                _sb.Append(e.DisplayName);
            }
            Toast(_sb.ToString(), 5f);
        }

        private void OpenChest(LockedChest chest)
        {
            chest.Open(Carry);
            _sb.Clear();
            _sb.Append("+").Append(chest.Gold).Append(" gold");
            if (!string.IsNullOrEmpty(chest.ItemId)) _sb.Append(", ").Append(Pretty(chest.ItemId));
            Toast(_sb.ToString());
        }

        private void Start()
        {
            if (_config == null || _lockpickConfig == null || _player == null) return;
            Stash ??= StashStore.LoadOrCreate(_config);
            if (_combatHud != null) _combatHud.ShowDeathMessage = false;
            if (_step1Session != null) _step1Session.AllowRestart = false;
            _player.OnDied += HandlePlayerDied;
            _player.OnHitReceived += HandlePlayerHit;
            BuildUi();

            if (CurrentPhase == Phase.Stash)
            {
                Time.timeScale = 0f;
                TakePlayerInput();
                RefreshStashPanel();
            }
        }

        private void OnDestroy()
        {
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
                    if (confirm && !BeginRaid()) Toast("Not enough gear in the stash for the loadout.");
                    if (kb != null && kb.nKey.wasPressedThisFrame) ResetStash();
                    break;

                case Phase.Raid:
                    UpdateRaid();
                    break;

                case Phase.Summary:
                    _summaryDelay -= Time.unscaledDeltaTime;
                    bool show = _summaryDelay <= 0f;
                    if (show && !_summaryPanel.gameObject.activeSelf) _summaryPanel.gameObject.SetActive(true);
                    if (show && confirm) ReturnToStash();
                    break;
            }

            _toastTimer -= Time.unscaledDeltaTime;
            _toastText.enabled = _toastTimer > 0f;
            RefreshCarryText();
        }

        private void UpdateRaid()
        {
            if (_minigame.IsActive || _player.IsDead)
            {
                Target = null;
                _prompt.enabled = false;
                _extractFill.transform.parent.gameObject.SetActive(false);
                return;
            }

            UpdateRoomBanner();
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

            _extractFill.transform.parent.gameObject.SetActive(atExit && _extractProgress > 0f);
            UiKit.SetFill(_extractFill, ExtractProgress);

            _prompt.enabled = Target != null;
            if (Target is LockedChest c)
                _prompt.text = Carry.Gear.Count(_config.LockpickId) > 0 ? "[F] Pick the lock" : "Locked - no lockpicks left";
            else if (atExit)
                _prompt.text = _extractProgress > 0f ? "Extracting..." : $"[F] Hold to extract ({exitTarget.DisplayName})";
            else if (exitTarget != null)
                _prompt.text = $"{exitTarget.DisplayName} is barred tonight";
        }

        private void UpdateRoomBanner()
        {
            if (_navigator == null) return;
            string room = _navigator.RoomName(_player.transform.position);
            if (room != null && room != _lastRoom)
            {
                _lastRoom = room;
                _roomText.text = room.ToUpperInvariant();
                _roomTimer = 2.5f;
            }
            _roomTimer -= Time.deltaTime;
            _roomText.enabled = _roomTimer > 0f;
            if (_roomText.enabled)
            {
                Color c = _roomText.color;
                c.a = Mathf.Clamp01(_roomTimer / 0.8f);
                _roomText.color = c;
            }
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
                if (chest == null || chest.IsOpen) continue;
                Consider(chest, chest.InteractPoint, eyes, ref best, ref bestAngle);
            }
            for (int i = 0; i < _exits.Length; i++)
                if (_exits[i] != null) Consider(_exits[i], _exits[i].InteractPoint, eyes, ref best, ref bestAngle);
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
            if (result.Outcome == HitOutcome.Dodged) return;
            _extractProgress = 0f;
            if (_minigame != null && _minigame.IsActive) _minigame.Close("A blow knocks you off the lock!");
        }

        private void HandlePlayerDied()
        {
            if (CurrentPhase != Phase.Raid) return;
            if (_minigame.IsActive) _minigame.Close("");
            LastSummary = RaidResolver.Die(Stash, Carry);
            if (_persist) StashStore.Save(Stash, _config);
            ShowSummary(1.2f);
        }

        private void ShowSummary(float delay)
        {
            CurrentPhase = Phase.Summary;
            _summaryDelay = delay;
            _prompt.enabled = false;
            _extractFill.transform.parent.gameObject.SetActive(false);
            if (LastSummary.Extracted)
            {
                Time.timeScale = 0f;
                TakePlayerInput();
            }

            RaidSummary s = LastSummary;
            _sb.Clear();
            if (s.Extracted)
            {
                _sb.Append("<color=#7CE08F><size=72>EXTRACTED</size></color>\n\n");
                _sb.Append("Banked ").Append(s.Gold).Append(" gold");
                if (s.LootItems > 0) _sb.Append(" and ").Append(s.LootItems).Append(s.LootItems == 1 ? " treasure" : " treasures");
                _sb.Append(".\n").Append(s.GearItems).Append(" pieces of gear returned to the stash.");
            }
            else
            {
                _sb.Append("<color=#D23A2A><size=72>YOU DIED</size></color>\n\n");
                _sb.Append("Lost ").Append(s.Gold).Append(" gold");
                if (s.LootItems > 0) _sb.Append(", ").Append(s.LootItems).Append(s.LootItems == 1 ? " treasure" : " treasures");
                _sb.Append(" and ").Append(s.GearItems).Append(" pieces of gear.\nYour stash is safe.");
            }
            _sb.Append("\n\n<size=24>Stash: ").Append(Stash.Gold).Append(" gold</size>");
            _sb.Append("\n\n<size=26>[Enter] Back to the stash</size>");
            _summaryText.text = _sb.ToString();
            _summaryPanel.gameObject.SetActive(delay <= 0f);
        }

        private void ReturnToStash()
        {
            Time.timeScale = 1f;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
            {
                SceneManager.LoadScene(scene.buildIndex);
                return;
            }
            Debug.LogWarning("[Gravelight] Returning to the stash needs the scene in Build Settings (Gravelight > Build Step 1 Greybox adds it).");
        }

        private void ResetStash()
        {
            Stash = StashStore.CreateStarter(_config);
            if (_persist) StashStore.Save(Stash, _config);
            RefreshStashPanel();
            Toast("Stash reset to the starter kit.");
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

        private void Toast(string text, float seconds = 2.2f)
        {
            _toast = text;
            _toastText.text = _toast;
            _toastTimer = seconds;
        }

        private void RefreshStashPanel()
        {
            _sb.Clear();
            _sb.Append("<size=64>STASH</size>\n\n");
            _sb.Append("Gold: ").Append(Stash.Gold).Append('\n');
            if (Stash.Items.TotalCount == 0) _sb.Append("No items.\n");
            foreach (KeyValuePair<string, int> pair in Stash.Items.Counts)
                _sb.Append(Pretty(pair.Key)).Append(" x").Append(pair.Value).Append('\n');

            _sb.Append("\n<size=24>Taking into the raid: ");
            Dictionary<string, int> loadout = _config.LoadoutDictionary();
            bool first = true, enough = true;
            foreach (KeyValuePair<string, int> pair in loadout)
            {
                if (!first) _sb.Append(", ");
                first = false;
                _sb.Append(pair.Value).Append(' ').Append(Pretty(pair.Key));
                if (Stash.Items.Count(pair.Key) < pair.Value) enough = false;
            }
            _sb.Append("\nEverything you carry is lost if you die.</size>\n\n");
            _sb.Append(enough
                ? "<size=30>[Enter] Start the raid</size>"
                : "<size=30><color=#D23A2A>Not enough gear for the loadout.</color></size>");
            _sb.Append("\n<size=20>[N] Reset the stash to the starter kit</size>");
            _stashText.text = _sb.ToString();
            _stashPanel.gameObject.SetActive(true);
        }

        private void RefreshCarryText()
        {
            if (CurrentPhase != Phase.Raid || Carry == null)
            {
                _carryText.enabled = false;
                return;
            }
            _carryText.enabled = true;
            _sb.Clear();
            _sb.Append("Carrying  <color=#FFD15A>").Append(Carry.LootGold).Append(" gold</color>");
            int treasures = Carry.LootItems.TotalCount;
            if (treasures > 0) _sb.Append("  ·  ").Append(treasures).Append(treasures == 1 ? " treasure" : " treasures");
            _sb.Append("  ·  Lockpicks ").Append(Carry.Gear.Count(_config.LockpickId));
            _carryText.text = _sb.ToString();
        }

        private static string Pretty(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return itemId;
            string s = itemId.Replace('_', ' ');
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        private void BuildUi()
        {
            RectTransform root = UiKit.MakeCanvas(transform, "RaidCanvas", 110);

            _carryText = UiKit.MakeText(root, "Carry", 24, TextAnchor.UpperRight, Color.white);
            UiKit.Anchor(_carryText.rectTransform, new Vector2(1f, 1f), new Vector2(-32f, -28f), new Vector2(900f, 36f), new Vector2(1f, 1f));

            _prompt = UiKit.MakeText(root, "Prompt", 28, TextAnchor.MiddleCenter, Color.white);
            UiKit.Anchor(_prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(800f, 40f), new Vector2(0.5f, 0.5f));
            _prompt.enabled = false;

            _extractFill = UiKit.MakeBar(root, "Extract", new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(360f, 16f), _config.ExitColor);
            _extractFill.transform.parent.gameObject.SetActive(false);

            _toastText = UiKit.MakeText(root, "Toast", 28, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.45f));
            UiKit.Anchor(_toastText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1000f, 40f), new Vector2(0.5f, 0.5f));
            _toastText.enabled = false;

            _roomText = UiKit.MakeText(root, "RoomName", 40, TextAnchor.MiddleCenter, new Color(0.9f, 0.88f, 0.8f));
            UiKit.Anchor(_roomText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(900f, 60f), new Vector2(0.5f, 0.5f));
            _roomText.enabled = false;

            Image stash = UiKit.MakeImage(root, "StashPanel", new Color(0.03f, 0.03f, 0.05f, 0.88f));
            _stashPanel = stash.rectTransform;
            UiKit.Stretch(_stashPanel);
            _stashText = UiKit.MakeText(_stashPanel, "StashText", 30, TextAnchor.MiddleCenter, Color.white);
            UiKit.Stretch(_stashText.rectTransform);
            _stashPanel.gameObject.SetActive(false);

            Image summary = UiKit.MakeImage(root, "SummaryPanel", new Color(0.03f, 0.03f, 0.05f, 0.8f));
            _summaryPanel = summary.rectTransform;
            UiKit.Stretch(_summaryPanel);
            _summaryText = UiKit.MakeText(_summaryPanel, "SummaryText", 30, TextAnchor.MiddleCenter, Color.white);
            UiKit.Stretch(_summaryText.rectTransform);
            _summaryPanel.gameObject.SetActive(false);

            _minigame = gameObject.AddComponent<LockpickMinigame>();
            _minigame.Configure(_lockpickConfig, root);
            _minigame.OnClosed += HandleMinigameClosed;

            _built = true;
        }
    }
}
