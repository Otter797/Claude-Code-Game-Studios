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
    /// The pause menu (Esc, or Start on a gamepad): resume, settings (mouse sensitivity, field of
    /// view, master volume, graphics quality, fullscreen), abandon the raid, quit. Settings are
    /// saved and applied as they change. During a raid the world stops while the menu is open.
    /// Display and requests only: the raid session decides what abandoning a raid means.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private FighterController _player;
        [SerializeField] private RaidSession _raid;
        [SerializeField] private Step1Session _session;

        private static readonly Color ButtonColor = new Color(0.17f, 0.17f, 0.21f, 1f);
        private readonly ScriptedFighterInput _idle = new ScriptedFighterInput();
        private GameSettings _settings;
        private RectTransform _panel;
        private Button _resume;
        private Button _abandon;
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
        }

        private void Update()
        {
            if (_panel == null) return;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool toggle = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);

            // Esc also closes the lock screen, minigames and the shop: only pause when nothing
            // else had the key this frame or the last.
            bool busy = _raid != null && !_raid.CanPause;
            if (toggle && IsOpen) Close();
            else if (toggle && !busy && !_busyLastFrame) Open();
            _busyLastFrame = busy;
        }

        /// <summary>Opens the menu (also used by tests).</summary>
        public void Open()
        {
            if (IsOpen) return;
            _panel.gameObject.SetActive(true);
            bool inRaid = _raid == null || _raid.CurrentPhase == RaidSession.Phase.Raid;
            _abandon.gameObject.SetActive(_raid != null && _raid.CurrentPhase == RaidSession.Phase.Raid);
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
            bool inRaid = _raid == null || _raid.CurrentPhase == RaidSession.Phase.Raid;
            if (!inRaid) return;
            Time.timeScale = _savedTimeScale;
            if (_player != null && _savedInput != null && _player.CurrentInput == _idle) _player.SetInput(_savedInput);
            _savedInput = null;
            if (_session != null) _session.AutoLockCursor = true;
            if (!Application.isBatchMode) Step1Session.LockCursor(true);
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
            _sensitivity.text = $"x{_settings.Sensitivity:0.00}";
            _fov.text = $"{_settings.FieldOfView:0}";
            _volume.text = $"{Mathf.RoundToInt(_settings.MasterVolume * 100f)}%";
            int q = _settings.Quality >= 0 ? _settings.Quality : QualitySettings.GetQualityLevel();
            string[] names = QualitySettings.names;
            _quality.text = q >= 0 && q < names.Length ? names[q] : "Default";
            _fullscreen.text = _settings.Fullscreen ? "On" : "Off";
        }

        private void BuildUi()
        {
            RectTransform root = UiKit.MakeCanvas(transform, "PauseCanvas", 300);
            Image bg = UiKit.MakeImage(root, "PausePanel", new Color(0.02f, 0.02f, 0.03f, 1f));
            _panel = bg.rectTransform;
            UiKit.Stretch(_panel);
            bg.raycastTarget = true;
            Vector2 c = new Vector2(0.5f, 0.5f);

            Text title = UiKit.MakeText(_panel, "Title", 56, TextAnchor.MiddleCenter, new Color(0.92f, 0.86f, 0.7f));
            title.text = "PAUSED";
            UiKit.Anchor(title.rectTransform, c, new Vector2(0f, 360f), new Vector2(600f, 80f), c);

            _resume = UiKit.MakeButton(_panel, "Resume", c, new Vector2(0f, 260f), new Vector2(420f, 60f), 28, out Text resumeLabel);
            resumeLabel.text = "Resume  [Esc]";
            _resume.GetComponent<Image>().color = new Color(0.2f, 0.45f, 0.25f);
            _resume.onClick.AddListener(Close);

            Text header = UiKit.MakeText(_panel, "SettingsHeader", 24, TextAnchor.MiddleCenter, new Color(0.9f, 0.85f, 0.7f));
            header.text = "SETTINGS";
            UiKit.Anchor(header.rectTransform, c, new Vector2(0f, 180f), new Vector2(600f, 32f), c);

            _sensitivity = Row("Mouse sensitivity", 125f,
                d => Change(() => _settings.Sensitivity = GameSettings.Step(_settings.Sensitivity, GameSettings.SensitivityStep,
                    GameSettings.MinSensitivity, GameSettings.MaxSensitivity, d)));
            _fov = Row("Field of view", 70f,
                d => Change(() => _settings.FieldOfView = GameSettings.Step(_settings.FieldOfView, GameSettings.FieldOfViewStep,
                    GameSettings.MinFieldOfView, GameSettings.MaxFieldOfView, d)));
            _volume = Row("Master volume", 15f,
                d => Change(() => _settings.MasterVolume = GameSettings.Step(_settings.MasterVolume, GameSettings.VolumeStep, 0f, 1f, d)));
            _quality = Row("Graphics quality", -40f,
                d => Change(() => _settings.Quality = GameSettings.CycleQuality(_settings.Quality, QualitySettings.GetQualityLevel(),
                    QualitySettings.names.Length, d)));
            _fullscreen = Row("Fullscreen", -95f, d => Change(() => _settings.Fullscreen = !_settings.Fullscreen));

            _abandon = UiKit.MakeButton(_panel, "Abandon", c, new Vector2(0f, -185f), new Vector2(520f, 52f), 22, out Text abandonLabel);
            abandonLabel.text = "Abandon the raid  (counts as a death)";
            _abandon.GetComponent<Image>().color = new Color(0.45f, 0.14f, 0.12f);
            _abandon.onClick.AddListener(() =>
            {
                Close();
                _raid?.AbandonRaid();
            });

            Button quit = UiKit.MakeButton(_panel, "Quit", c, new Vector2(0f, -255f), new Vector2(420f, 52f), 22, out Text quitLabel);
            quitLabel.text = "Quit the game";
            quit.GetComponent<Image>().color = ButtonColor;
            quit.onClick.AddListener(Quit);

            Text keys = UiKit.MakeText(_panel, "Keys", 18, TextAnchor.MiddleCenter, new Color(0.6f, 0.6f, 0.65f));
            keys.text = "Click the arrows, or use a gamepad: D-pad to move, A to press, Start to resume";
            UiKit.Anchor(keys.rectTransform, c, new Vector2(0f, -330f), new Vector2(1100f, 30f), c);

            _panel.gameObject.SetActive(false);
        }

        // A labelled setting with arrows either side of its value; returns the value text.
        private Text Row(string label, float y, System.Action<int> step)
        {
            Vector2 c = new Vector2(0.5f, 0.5f);
            Text name = UiKit.MakeText(_panel, label, 24, TextAnchor.MiddleRight, Color.white);
            name.text = label;
            UiKit.Anchor(name.rectTransform, c, new Vector2(-60f, y), new Vector2(320f, 44f), new Vector2(1f, 0.5f));
            Button less = UiKit.MakeButton(_panel, label + "Less", c, new Vector2(10f, y), new Vector2(50f, 44f), 26, out Text lessLabel);
            lessLabel.text = "<";
            less.GetComponent<Image>().color = ButtonColor;
            less.onClick.AddListener(() => step(-1));
            Text value = UiKit.MakeText(_panel, label + "Value", 24, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.45f));
            UiKit.Anchor(value.rectTransform, c, new Vector2(140f, y), new Vector2(200f, 44f), c);
            Button more = UiKit.MakeButton(_panel, label + "More", c, new Vector2(270f, y), new Vector2(50f, 44f), 26, out Text moreLabel);
            moreLabel.text = ">";
            more.GetComponent<Image>().color = ButtonColor;
            more.onClick.AddListener(() => step(+1));
            return value;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
