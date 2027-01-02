using System;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>
    /// Skyrim-style lockpicking screen: a close-up lock (see <see cref="LockpickView"/>) with a pick
    /// sweeping across the top half and a tension wrench below. Move the mouse to set the pick; hold
    /// D (or A, or LMB) to turn the lock. Near the sweet spot the keyhole turns further; forcing it makes
    /// the pick strain, shake and eventually snap. Drives a <see cref="LockpickModel"/> from
    /// <see cref="ILockpickInput"/>. It does not change the raid itself: the owner passes callbacks
    /// that use up a lockpick and open the chest. The world keeps running (enemies still attack),
    /// and a hit on the player knocks them out of the lock.
    /// </summary>
    public sealed class LockpickMinigame : MonoBehaviour
    {
        private const float StrainSoundInterval = 0.35f;

        private LockpickConfig _config;
        private ILockpickInput _input;
        private LockpickModel _model;
        private Func<bool> _tryReplacePick;
        private Func<int> _picksLeft;
        private Action _onOpened;
        private int _startFrame;
        private bool _wasTurning;
        private bool _wasStraining;
        private float _strainSoundTimer;

        private RectTransform _panel;
        private LockpickView _view;
        private Text _title;
        private Text _picksText;
        private Text _message;
        private float _messageTimer;

        /// <summary>True while the lock screen is up.</summary>
        public bool IsActive { get; private set; }
        /// <summary>The lock being picked (for the demo and tests), or null.</summary>
        public LockpickModel Model => IsActive ? _model : null;
        /// <summary>Raised when the minigame closes, with the reason shown to the player.</summary>
        public event Action<string> OnClosed;
        /// <summary>The cylinder started to turn (tension applied): a click.</summary>
        public event Action TensionStarted;
        /// <summary>The pick is straining against a stuck cylinder (raised on start and every so often while it lasts).</summary>
        public event Action Straining;
        /// <summary>A pick snapped.</summary>
        public event Action PickSnapped;

        /// <summary>Builds the (hidden) lock screen under <paramref name="canvasRoot"/>.</summary>
        public void Configure(LockpickConfig config, RectTransform canvasRoot)
        {
            _config = config;
            _input ??= new MouseLockpickInput();
            BuildUi(canvasRoot);
        }

        /// <summary>Replaces the input source (scripted demo).</summary>
        public void SetInput(ILockpickInput input) => _input = input;

        /// <summary>Opens the lock screen for a Novice lock (kept for callers without tiers).</summary>
        public void Begin(LockpickModel lockModel, Func<bool> tryReplacePick, Func<int> picksLeft, Action onOpened) =>
            Begin(lockModel, LockTier.Novice, tryReplacePick, picksLeft, onOpened);

        /// <summary>Opens the lock screen for <paramref name="lockModel"/>.</summary>
        /// <param name="lockModel">The chest's lock; kept by the owner so the sweet spot stays put between attempts.</param>
        /// <param name="tier">Shown in the title.</param>
        /// <param name="tryReplacePick">Uses up a lockpick after one snaps; false when none are left.</param>
        /// <param name="picksLeft">Lockpicks still carried, for the display.</param>
        /// <param name="onOpened">Called once when the lock opens.</param>
        public void Begin(LockpickModel lockModel, LockTier tier, Func<bool> tryReplacePick, Func<int> picksLeft, Action onOpened)
        {
            _model = lockModel ?? throw new ArgumentNullException(nameof(lockModel));
            _tryReplacePick = tryReplacePick;
            _picksLeft = picksLeft;
            _onOpened = onOpened;
            _startFrame = Time.frameCount;
            _messageTimer = 0f;
            _wasTurning = false;
            _wasStraining = false;
            _title.text = $"{LockTiers.Name(tier)} lock";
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
            // Before it is read: told a frame late, a quick scripted pick swings past its place and back for ever.
            if (_input is ScriptedLockpickInput scripted) scripted.CurrentAngle = _model.PickAngle;
            LockpickInputFrame input = _input.Read(dt, _config);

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
                    PickSnapped?.Invoke();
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

            bool turning = _model.Turn > 0.02f;
            if (turning && !_wasTurning) TensionStarted?.Invoke();
            _wasTurning = turning;
            if (_model.IsStraining)
            {
                _strainSoundTimer -= dt;
                if (!_wasStraining || _strainSoundTimer <= 0f)
                {
                    Straining?.Invoke();
                    _strainSoundTimer = StrainSoundInterval;
                }
            }
            _wasStraining = _model.IsStraining;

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
            float swing = _config.MaxAngle > 0f ? _model.PickAngle / _config.MaxAngle : 0.5f;
            _view.Draw(swing, _model.Turn, _model.IsPickBroken, _model.IsStraining ? _config.StrainShakePixels : 0f);

            int picks = _picksLeft != null ? _picksLeft() : 0;
            _picksText.text = picks == 1 ? "1 lockpick" : $"{picks} lockpicks";
        }

        private void BuildUi(RectTransform root)
        {
            Image dim = UiKit.MakeImage(root, "LockpickPanel", new Color(0f, 0f, 0f, 0.72f));
            _panel = dim.rectTransform;
            UiKit.Stretch(_panel);
            dim.raycastTarget = true;
            Vector2 c = new Vector2(0.5f, 0.5f);

            _view = new LockpickView(_panel, _config.Pictures, new Vector2(0f, 30f));

            _title = MenuKit.OnPicture(MenuKit.Heading(_panel, "Title", "", 44, MenuKit.Bright, 0f, 0f, 0f, TextAnchor.MiddleCenter, 4f));
            UiKit.Anchor(_title.rectTransform, c, new Vector2(0f, 405f), new Vector2(900f, 56f), c);

            _picksText = MenuKit.OnPicture(MenuKit.Words(_panel, "Picks", "", 26, MenuKit.Bright, 0f, 0f, 0f, TextAnchor.MiddleCenter));
            UiKit.Anchor(_picksText.rectTransform, c, new Vector2(0f, -345f), new Vector2(600f, 40f), c);

            RectTransform help = MenuKit.KeysOnPicture(MenuKit.Keys(_panel, "Help", 0f, 0f, TextAnchor.MiddleCenter,
                "Mouse", "move the pick", "D", "", "Click", "hold to turn the lock", "Esc", "leave"));
            UiKit.Anchor(help, c, new Vector2(0f, -395f), help.sizeDelta, c);

            _message = MenuKit.OnPicture(MenuKit.Words(_panel, "Message", "", 26, MenuKit.Of(0xF0B98A), 0f, 0f, 0f, TextAnchor.MiddleCenter));
            UiKit.Anchor(_message.rectTransform, c, new Vector2(0f, 358f), new Vector2(900f, 40f), c);
            _message.enabled = false;

            _panel.gameObject.SetActive(false);
        }
    }
}
