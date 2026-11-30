using System;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>
    /// Lockpicking screen: drives a <see cref="LockpickModel"/> from <see cref="ILockpickInput"/>
    /// and draws it. It does not change the raid itself: the owner passes in callbacks that
    /// use up a lockpick and open the chest. The world keeps running (enemies still attack),
    /// and a hit on the player knocks them out of the lock.
    /// </summary>
    public sealed class LockpickMinigame : MonoBehaviour
    {
        private LockpickConfig _config;
        private ILockpickInput _input;
        private LockpickModel _model;
        private Func<bool> _tryReplacePick;
        private Func<int> _picksLeft;
        private Action _onOpened;
        private int _startFrame;

        private RectTransform _panel;
        private Vector2 _panelHome;
        private RectTransform _pickMarker;
        private float _trackWidth;
        private Image _turnFill;
        private Image _pickHealthFill;
        private Text _title;
        private Text _message;
        private float _messageTimer;

        /// <summary>True while the lock screen is up.</summary>
        public bool IsActive { get; private set; }
        /// <summary>The lock being picked (for the demo and tests), or null.</summary>
        public LockpickModel Model => IsActive ? _model : null;
        /// <summary>Raised when the minigame closes, with the reason shown to the player.</summary>
        public event Action<string> OnClosed;

        /// <summary>Builds the (hidden) lock screen under <paramref name="canvasRoot"/>.</summary>
        public void Configure(LockpickConfig config, RectTransform canvasRoot)
        {
            _config = config;
            _input ??= new MouseLockpickInput();
            BuildUi(canvasRoot);
        }

        /// <summary>Replaces the input source (scripted demo).</summary>
        public void SetInput(ILockpickInput input) => _input = input;

        /// <summary>Opens the lock screen for <paramref name="lockModel"/>.</summary>
        /// <param name="lockModel">The chest's lock; kept by the owner so the sweet spot stays put between attempts.</param>
        /// <param name="tryReplacePick">Uses up a lockpick after one snaps; false when none are left.</param>
        /// <param name="picksLeft">Lockpicks still carried, for the display.</param>
        /// <param name="onOpened">Called once when the lock opens.</param>
        public void Begin(LockpickModel lockModel, Func<bool> tryReplacePick, Func<int> picksLeft, Action onOpened)
        {
            _model = lockModel ?? throw new ArgumentNullException(nameof(lockModel));
            _tryReplacePick = tryReplacePick;
            _picksLeft = picksLeft;
            _onOpened = onOpened;
            _startFrame = Time.frameCount;
            _messageTimer = 0f;
            IsActive = true;
            _panel.gameObject.SetActive(true);
            Refresh();
        }

        /// <summary>Closes the lock screen (the player left, or got hit).</summary>
        public void Close(string reason)
        {
            if (!IsActive) return;
            IsActive = false;
            _panel.gameObject.SetActive(false);
            _model.Tick(1f, false);
            OnClosed?.Invoke(reason);
        }

        private void Update()
        {
            if (!IsActive) return;
            float dt = Time.deltaTime;
            LockpickInputFrame input = _input.Read(dt, _config);
            if (_input is ScriptedLockpickInput scripted) scripted.CurrentAngle = _model.PickAngle;

            if (input.CancelPressed && Time.frameCount > _startFrame)
            {
                Close("You leave the lock.");
                return;
            }

            if (Mathf.Abs(input.PickDelta) > 0f) _model.SetPickAngle(_model.PickAngle + input.PickDelta);

            switch (_model.Tick(dt, input.TensionHeld))
            {
                case LockpickEvent.Opened:
                    _onOpened?.Invoke();
                    Close("The lock gives with a click.");
                    return;
                case LockpickEvent.PickBroke:
                    if (_tryReplacePick != null && _tryReplacePick())
                    {
                        _model.ReplacePick();
                        Flash("Snap! You take out a fresh pick.");
                    }
                    else
                    {
                        Close("Your last pick snapped.");
                        return;
                    }
                    break;
            }

            Refresh();
            _messageTimer -= dt;
            _message.enabled = _messageTimer > 0f;
        }

        private void Flash(string text)
        {
            _message.text = text;
            _messageTimer = 1.4f;
        }

        private void Refresh()
        {
            float x = _model.PickAngle / _config.MaxAngle * _trackWidth - _trackWidth * 0.5f;
            _pickMarker.anchoredPosition = new Vector2(x, 0f);
            UiKit.SetFill(_turnFill, _model.Turn);
            _turnFill.color = _model.IsStraining ? new Color(0.9f, 0.25f, 0.15f) : new Color(0.95f, 0.75f, 0.3f);
            UiKit.SetFill(_pickHealthFill, _model.PickHealth);
            int picks = _picksLeft != null ? _picksLeft() : 0;
            _title.text = $"LOCKPICKING    <size=22>Picks: {picks}</size>";

            Vector2 shake = _model.IsStraining
                ? UnityEngine.Random.insideUnitCircle * _config.StrainShakePixels
                : Vector2.zero;
            _panel.anchoredPosition = _panelHome + shake;
        }

        private void BuildUi(RectTransform root)
        {
            Image panel = UiKit.MakeImage(root, "LockpickPanel", new Color(0.05f, 0.05f, 0.07f, 0.82f));
            _panel = panel.rectTransform;
            _panelHome = new Vector2(0f, -170f);
            UiKit.Anchor(_panel, new Vector2(0.5f, 0.5f), _panelHome, new Vector2(760f, 300f), new Vector2(0.5f, 0.5f));

            _title = UiKit.MakeText(_panel, "Title", 30, TextAnchor.MiddleCenter, Color.white);
            UiKit.Anchor(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(700f, 40f), new Vector2(0.5f, 0.5f));

            _trackWidth = 640f;
            Text pickLabel = UiKit.MakeText(_panel, "PickLabel", 18, TextAnchor.MiddleLeft, new Color(0.8f, 0.8f, 0.85f));
            pickLabel.text = "Pick";
            UiKit.Anchor(pickLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(-_trackWidth * 0.5f, -78f), new Vector2(200f, 24f), new Vector2(0f, 0.5f));
            Image track = UiKit.MakeImage(_panel, "Track", new Color(0.2f, 0.2f, 0.22f, 1f));
            UiKit.Anchor(track.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -106f), new Vector2(_trackWidth, 10f), new Vector2(0.5f, 0.5f));
            Image marker = UiKit.MakeImage(track.rectTransform, "PickMarker", new Color(0.85f, 0.87f, 0.92f));
            _pickMarker = marker.rectTransform;
            UiKit.Anchor(_pickMarker, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 44f), new Vector2(0.5f, 0.5f));

            Text turnLabel = UiKit.MakeText(_panel, "TurnLabel", 18, TextAnchor.MiddleLeft, new Color(0.8f, 0.8f, 0.85f));
            turnLabel.text = "Cylinder";
            UiKit.Anchor(turnLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(-_trackWidth * 0.5f, -146f), new Vector2(200f, 24f), new Vector2(0f, 0.5f));
            _turnFill = UiKit.MakeBar(_panel, "Turn", new Vector2(0.5f, 1f), new Vector2(0f, -174f), new Vector2(_trackWidth, 22f), Color.yellow);

            Text healthLabel = UiKit.MakeText(_panel, "PickHealthLabel", 18, TextAnchor.MiddleLeft, new Color(0.8f, 0.8f, 0.85f));
            healthLabel.text = "Pick wear";
            UiKit.Anchor(healthLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(-_trackWidth * 0.5f, -208f), new Vector2(200f, 24f), new Vector2(0f, 0.5f));
            _pickHealthFill = UiKit.MakeBar(_panel, "PickHealth", new Vector2(0.5f, 1f), new Vector2(60f, -208f), new Vector2(520f, 12f), new Color(0.6f, 0.7f, 0.8f));

            Text help = UiKit.MakeText(_panel, "Help", 19, TextAnchor.MiddleCenter, new Color(0.75f, 0.75f, 0.78f));
            help.text = "Mouse: move the pick     Hold LMB: turn the cylinder     RMB / F: leave";
            UiKit.Anchor(help.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(740f, 28f), new Vector2(0.5f, 0.5f));

            _message = UiKit.MakeText(_panel, "Message", 24, TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.4f));
            UiKit.Anchor(_message.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 24f), new Vector2(740f, 30f), new Vector2(0.5f, 0f));
            _message.enabled = false;

            _panel.gameObject.SetActive(false);
        }
    }
}
