using System;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Raid
{
    /// <summary>
    /// Skyrim-style lockpicking screen: a close-up lock with a bobby pin sweeping across the top
    /// half and a tension wrench below. Move the mouse to set the pick; hold D (or A, or LMB) to
    /// turn the lock. Near the sweet spot the keyhole turns further; forcing it makes the pick
    /// strain, shake and eventually snap. Drives a <see cref="LockpickModel"/> from
    /// <see cref="ILockpickInput"/>. It does not change the raid itself: the owner passes callbacks
    /// that use up a lockpick and open the chest. The world keeps running (enemies still attack),
    /// and a hit on the player knocks them out of the lock.
    /// </summary>
    public sealed class LockpickMinigame : MonoBehaviour
    {
        /// <summary>How far the keyhole turns when the lock opens, degrees (clockwise).</summary>
        private const float FullTurnDegrees = 90f;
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
        private RectTransform _lock;
        private RectTransform _cylinder;
        private RectTransform _pick;
        private Image _pickImage;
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
            _title.text = $"{LockTiers.Name(tier).ToUpperInvariant()} LOCK";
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
            // The pick sweeps across the top half: angle 0 points left, MaxAngle points right.
            float sweep = _config.MaxAngle > 0f ? _model.PickAngle / _config.MaxAngle * 180f : 90f;
            float jitter = _model.IsStraining ? UnityEngine.Random.Range(-2.5f, 2.5f) : 0f;
            _pick.localRotation = Quaternion.Euler(0f, 0f, 90f - sweep + jitter);
            _pickImage.enabled = !_model.IsPickBroken;
            _cylinder.localRotation = Quaternion.Euler(0f, 0f, -_model.Turn * FullTurnDegrees);

            int picks = _picksLeft != null ? _picksLeft() : 0;
            _picksText.text = $"Lockpicks: {picks}";

            Vector2 shake = _model.IsStraining ? UnityEngine.Random.insideUnitCircle * _config.StrainShakePixels : Vector2.zero;
            _lock.anchoredPosition = new Vector2(0f, 10f) + shake;
        }

        private void BuildUi(RectTransform root)
        {
            Image dim = UiKit.MakeImage(root, "LockpickPanel", new Color(0f, 0f, 0f, 0.72f));
            _panel = dim.rectTransform;
            UiKit.Stretch(_panel);
            dim.raycastTarget = true;
            Vector2 c = new Vector2(0.5f, 0.5f);

            _title = UiKit.MakeText(_panel, "Title", 40, TextAnchor.MiddleCenter, new Color(0.92f, 0.86f, 0.7f));
            UiKit.Anchor(_title.rectTransform, c, new Vector2(0f, 380f), new Vector2(900f, 56f), c);

            // The lock: iron ring, brass plate, a turning cylinder with the keyhole and the wrench.
            var lockGo = new GameObject("Lock", typeof(RectTransform));
            lockGo.transform.SetParent(_panel, false);
            _lock = (RectTransform)lockGo.transform;
            _lock.anchorMin = _lock.anchorMax = c;
            _lock.sizeDelta = new Vector2(560f, 560f);

            UiShapes.Disc(_lock, "Shadow", 560f, new Color(0f, 0f, 0f, 0.6f), new Vector2(8f, -10f));
            UiShapes.Disc(_lock, "Ring", 540f, new Color(0.13f, 0.12f, 0.11f));
            UiShapes.Disc(_lock, "Plate", 490f, new Color(0.47f, 0.35f, 0.15f));
            UiShapes.Disc(_lock, "PlateShine", 470f, new Color(0.56f, 0.43f, 0.2f), new Vector2(-6f, 8f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                UiShapes.Disc(_lock, "Rivet" + i, 20f, new Color(0.25f, 0.2f, 0.12f), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 218f);
            }

            Image cylinder = UiShapes.Disc(_lock, "Cylinder", 230f, new Color(0.36f, 0.27f, 0.11f));
            _cylinder = cylinder.rectTransform;
            UiShapes.Disc(_cylinder, "CylinderFace", 210f, new Color(0.43f, 0.32f, 0.13f));
            UiShapes.Disc(_cylinder, "KeyholeTop", 46f, new Color(0.02f, 0.02f, 0.02f), new Vector2(0f, 26f));
            UiShapes.Bar(_cylinder, "KeyholeSlot", new Vector2(22f, 78f), new Vector2(0.5f, 0.5f), new Color(0.02f, 0.02f, 0.02f), new Vector2(0f, -10f));
            // The tension wrench sits in the bottom of the keyhole and turns with the cylinder.
            Image wrench = UiShapes.Bar(_cylinder, "Wrench", new Vector2(16f, 230f), new Vector2(0.5f, 1f), new Color(0.62f, 0.64f, 0.68f), new Vector2(0f, -40f), 28f);
            UiShapes.Bar(wrench.rectTransform, "WrenchGrip", new Vector2(30f, 80f), new Vector2(0.5f, 1f), new Color(0.2f, 0.12f, 0.08f), new Vector2(0f, -170f));

            // The bobby pin: pivots in the keyhole and sweeps across the top half.
            _pickImage = UiShapes.Bar(_lock, "Pick", new Vector2(9f, 300f), new Vector2(0.5f, 0f), new Color(0.78f, 0.8f, 0.84f), new Vector2(0f, 26f));
            _pick = _pickImage.rectTransform;
            UiShapes.Bar(_pick, "PickTip", new Vector2(9f, 26f), new Vector2(0.5f, 0f), new Color(0.78f, 0.8f, 0.84f), new Vector2(4f, -2f), -60f);
            UiShapes.Disc(_pick, "PickLoop", 26f, new Color(0.7f, 0.72f, 0.76f), new Vector2(0f, 150f));

            _picksText = UiKit.MakeText(_panel, "Picks", 28, TextAnchor.MiddleCenter, Color.white);
            UiKit.Anchor(_picksText.rectTransform, c, new Vector2(0f, -330f), new Vector2(600f, 40f), c);

            Text help = UiKit.MakeText(_panel, "Help", 22, TextAnchor.MiddleCenter, new Color(0.75f, 0.75f, 0.78f));
            help.text = "Mouse: move the pick     Hold D (or A / LMB): turn the lock     Esc / F: leave";
            UiKit.Anchor(help.rectTransform, c, new Vector2(0f, -380f), new Vector2(1100f, 32f), c);

            _message = UiKit.MakeText(_panel, "Message", 30, TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.4f));
            UiKit.Anchor(_message.rectTransform, c, new Vector2(0f, 320f), new Vector2(900f, 40f), c);
            _message.enabled = false;

            _panel.gameObject.SetActive(false);
        }
    }
}
