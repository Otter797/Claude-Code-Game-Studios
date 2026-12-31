using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Raid;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// The pause menu of a raid (Esc, or Start on a gamepad), and between raids the settings: mouse sensitivity, field of view, master
    /// volume, graphics quality, fullscreen, saved and applied as they change. Under them, in a raid: give it up; between raids:
    /// start again with a new stash. Both ask twice. During a raid the world stops while the menu is open.
    /// Display and requests only: the raid session decides what giving up a raid or starting again means.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private FighterController _player;
        [SerializeField] private RaidSession _raid;
        [SerializeField] private Step1Session _session;

        private const float Left = 124f, First = 300f, Apart = 60f;
        private readonly ScriptedFighterInput _idle = new ScriptedFighterInput();
        private GameSettings _settings;
        private RectTransform _panel;
        private Button _resume, _give;
        private Text _title, _resumeLabel, _giveLabel, _giveNote;
        // How much of the picture behind the lower layer takes away: in a raid, and between raids.
        private const float DimInRaid = 0.85f, DimBetween = 0.978f;

        private Image _dim;
        private bool _asked;
        private Text _sensitivity, _fov, _volume, _quality, _fullscreen;
        private IFighterInput _savedInput;
        private float _savedTimeScale = 1f;
        private bool _busyLastFrame = true;

        /// <summary>True while the menu is open.</summary>
        public bool IsOpen => _panel != null && _panel.gameObject.activeSelf;
        /// <summary>The live settings.</summary>
        public GameSettings Settings => _settings;

        /// <summary>Wires the menu to the player, and to the raid when there is one.</summary>
        public void Configure(FighterController player, RaidSession raid, Step1Session session)
        {
            _player = player;
            _raid = raid;
            _session = session;
        }

        private void Start()
        {
            _settings = SettingsStore.Load();
            SettingsStore.Apply(_settings, _player);
            BuildUi();
            if (_raid != null) _raid.SettingsAsked += Open;
        }

        private void OnDestroy()
        {
            if (_raid != null) _raid.SettingsAsked -= Open;
        }

        private void Update()
        {
            if (_panel == null) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool toggle = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);

            // Esc also closes the lock screen, minigames and the pages between raids: only open when
            // nothing else had the key this frame or the last.
            bool busy = _raid != null && !_raid.CanPause;
            if (IsOpen && (toggle || (pad != null && pad.buttonEast.wasPressedThisFrame))) Close();
            else if (toggle && !busy && !_busyLastFrame) Open();
            _busyLastFrame = busy;
        }

        /// <summary>Opens the menu (also used by tests).</summary>
        public void Open()
        {
            if (IsOpen) return;
            _panel.gameObject.SetActive(true);
            bool inRaid = InRaid;
            if (_raid != null) _raid.SettingsOpen = true;
            _title.text = inRaid ? "Paused" : "Settings";
            _resumeLabel.text = inRaid ? "Go on" : "Back";
            _give.gameObject.SetActive(_raid != null);
            _dim.color = new Color(0f, 0f, 0f, inRaid ? DimInRaid : DimBetween);
            Ask(false);
            if (inRaid)
            {
                _savedTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                if (_player != null && _player.CurrentInput != _idle)
                {
                    _savedInput = _player.CurrentInput;
                    _player.SetInput(_idle);
                }
            }
            if (_session != null) _session.AutoLockCursor = false;
            if (!Application.isBatchMode) Step1Session.LockCursor(false);
            Refresh();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_resume.gameObject);
        }

        /// <summary>Closes the menu and resumes.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            _panel.gameObject.SetActive(false);
            if (_raid != null) _raid.SettingsOpen = false;
            if (!InRaid)
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                return;
            }
            Time.timeScale = _savedTimeScale;
            if (_player != null && _savedInput != null && _player.CurrentInput == _idle) _player.SetInput(_savedInput);
            _savedInput = null;
            if (_session != null) _session.AutoLockCursor = true;
            if (!Application.isBatchMode) Step1Session.LockCursor(true);
        }

        private bool InRaid => _raid == null || _raid.CurrentPhase == RaidSession.Phase.Raid;

        // What cannot be taken back is asked for twice.
        private void Ask(bool asked)
        {
            _asked = asked;
            _giveLabel.text = InRaid ? "Give up the raid" : "Start again";
            _giveNote.text = InRaid ? "All that you carry is lost." : "Your stash is emptied, and you get the starter kit.";
            if (asked) _giveNote.text += " Press again if you mean it.";
            _giveNote.color = asked ? MenuKit.Warning : MenuKit.Quiet;
        }

        private void Give()
        {
            if (!_asked)
            {
                Ask(true);
                return;
            }
            bool inRaid = InRaid;
            Close();
            if (_raid == null) return;
            if (inRaid) _raid.AbandonRaid();
            else _raid.ResetStash();
        }

        private void Change(System.Action change)
        {
            change();
            _settings.Clamp(QualitySettings.names.Length);
            SettingsStore.Apply(_settings, _player);
            SettingsStore.Save(_settings);
            Refresh();
        }

        private void Refresh()
        {
            _sensitivity.text = _settings.Sensitivity.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            _fov.text = $"{_settings.FieldOfView:0}\u00B0";
            _volume.text = $"{Mathf.RoundToInt(_settings.MasterVolume * 100f)}%";
            int q = _settings.Quality >= 0 ? _settings.Quality : QualitySettings.GetQualityLevel();
            string[] names = QualitySettings.names;
            _quality.text = q >= 0 && q < names.Length ? names[q] : "Default";
            _fullscreen.text = _settings.Fullscreen ? "On" : "Off";
        }

        private void BuildUi()
        {
            RectTransform root = MenuKit.MakeCanvas(transform, "PauseCanvas", 300);
            _panel = MenuKit.MakePage(root, "PausePanel", out RectTransform on);
            // In a raid the room is still to be seen on the right; the menus between raids go dark all over. It takes two layers:
            // one alone that is dark enough for the words ends in an edge, as the last step a screen has before black can be seen.
            MenuKit.Veil(_panel, true, 0f, 0.93f, 0.36f, 0.83f, 0.62f, 0.34f, 1f, 0.05f).raycastTarget = true;
            _dim = UiKit.MakeImage(_panel, "Dim", Color.black);
            UiKit.Stretch(_dim.rectTransform);
            _dim.transform.SetAsFirstSibling();

            _title = MenuKit.Heading(on, "Title", "", 76, MenuKit.Bright, Left - 4f, 104f, 900f, spaced: 6f);
            MenuKit.Rule(on, Left, 232f, 640f, MenuKit.Accent);
            _sensitivity = Row(on, "Mouse sensitivity", 0,
                d => Change(() => _settings.Sensitivity = GameSettings.Step(_settings.Sensitivity, GameSettings.SensitivityStep,
                    GameSettings.MinSensitivity, GameSettings.MaxSensitivity, d)));
            _fov = Row(on, "Field of view", 1,
                d => Change(() => _settings.FieldOfView = GameSettings.Step(_settings.FieldOfView, GameSettings.FieldOfViewStep,
                    GameSettings.MinFieldOfView, GameSettings.MaxFieldOfView, d)));
            _volume = Row(on, "Volume", 2,
                d => Change(() => _settings.MasterVolume = GameSettings.Step(_settings.MasterVolume, GameSettings.VolumeStep, 0f, 1f, d)));
            _quality = Row(on, "Picture quality", 3,
                d => Change(() => _settings.Quality = GameSettings.CycleQuality(_settings.Quality, QualitySettings.GetQualityLevel(),
                    QualitySettings.names.Length, d)));
            _fullscreen = Row(on, "Fullscreen", 4, d => Change(() => _settings.Fullscreen = !_settings.Fullscreen));

            const float words = First + 5f * Apart + 44f;
            _resume = Word(on, "Resume", 46, words, out _resumeLabel);
            _resume.onClick.AddListener(Close);
            _give = Word(on, "GiveUp", 34, words + 84f, out _giveLabel);
            _give.onClick.AddListener(Give);
            _giveNote = MenuKit.Words(_give.GetComponent<RectTransform>(), "Note", "", 19, MenuKit.Quiet, 2f, 50f, 800f);
            Button quit = Word(on, "Quit", 34, words + 180f, out Text quitLabel);
            quitLabel.text = "Quit the game";
            quit.onClick.AddListener(QuitGame);
            MenuKit.Keys(on, "Keys", Left, 1012f, TextAnchor.MiddleLeft, "Esc", "back");

            _panel.gameObject.SetActive(false);
        }

        // One of the words under the settings, with a mark beside it while it is lit.
        private static Button Word(RectTransform on, string name, int size, float y, out Text label)
        {
            Button word = MenuKit.WordButton(on, name, "", size, Left, y, 520f, size * 1.35f, TextAnchor.MiddleLeft, out label, 1.5f);
            Text mark = MenuKit.Heading(on, "Mark", "\u203A", size, MenuKit.Accent, Left - 38f, y - size * 0.1f, 34f, spaced: 0f);
            mark.enabled = false;
            var touch = word.GetComponent<MenuTouch>();
            (touch.Beside, touch.Selects) = (mark, true);
            return word;
        }

        // A setting with an arrow on either side of its value; returns the value's text.
        private static Text Row(RectTransform on, string label, int place, System.Action<int> step)
        {
            const float less = 470f, wide = 260f, arrow = 44f, high = 48f;
            float y = First + place * Apart;
            MenuKit.Words(on, label, label, 28, MenuKit.Body, Left, y + 3f, 380f);
            MenuKit.WordButton(on, label + "Less", "\u2039", 40, less, y, arrow, high, TextAnchor.MiddleCenter, out _, 0f).onClick.AddListener(() => step(-1));
            Text value = MenuKit.Words(on, label + "Value", "", 26, MenuKit.Bright, less + arrow, y + 4f, wide, TextAnchor.MiddleCenter);
            value.font = UiSkin.PlainFont;
            MenuKit.WordButton(on, label + "More", "\u203A", 40, less + arrow + wide, y, arrow, high, TextAnchor.MiddleCenter, out _, 0f).onClick.AddListener(() => step(+1));
            return value;
        }

        /// <summary>Ends the game.</summary>
        internal static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
