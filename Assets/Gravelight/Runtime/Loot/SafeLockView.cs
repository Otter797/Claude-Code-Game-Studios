using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Loot
{
    /// <summary>
    /// The strongbox's lock, drawn full screen (display only): the front of the box close up, a brass dial that turns under a fixed
    /// pointer, and one brass pin per number of the combination that pushes out of its socket as each is set. The box, the dial and
    /// its handle are photographs of the model that stands in the house (see <see cref="Pictures"/>); the light that lies over what
    /// turns, and does not turn with it, is painted by <see cref="SafeLockArt"/>.
    /// <example><code>
    /// var picture = new SafeLockView(view.UseStage(), model.DialSize, model.Length, new SafeLockView.Pictures(front, dial, handle, shadow));
    /// picture.Draw(model.Position, model.Step, Time.deltaTime);
    /// </code></example>
    /// </summary>
    public sealed class SafeLockView
    {
        /// <summary>What the lock is shown with. Without a picture its place stays dark.</summary>
        public readonly struct Pictures
        {
            /// <summary>The front of the box round the middle of the dial, <see cref="FrontSize"/> large, without the dial.</summary>
            public readonly Sprite Front;
            /// <summary>The dial, marked with its numbers against the clock from the top, the handle on it, and the handle's shadow, <see cref="ShadowSize"/> large.</summary>
            public readonly Sprite Dial, Handle, Shadow;

            public Pictures(Sprite front, Sprite dial, Sprite handle, Sprite shadow)
            {
                Front = front;
                Dial = dial;
                Handle = handle;
                Shadow = shadow;
            }
        }

        /// <summary>How many units of the screen a metre of the box is.</summary>
        public const float PerMetre = 2350f;
        /// <summary>How large the picture of the box's front is, on the screen.</summary>
        public static readonly Vector2 FrontSize = new Vector2(1000f, 860f);
        /// <summary>How wide the dial, the picture of its handle and that of the handle's shadow are, on the screen.</summary>
        public const float DialSize = 470f, HandleSize = 268f, ShadowSize = HandleSize * 1.25f;
        /// <summary>How far under the middle of the dial the pins are, and how far apart, on the screen.</summary>
        public const float PinsUnder = 304f, PinGap = 34f;

        // The front of the box fades into the dark as it nears the edge of its picture, over this far.
        private const int Fades = 130;
        private const float KickSeconds = 0.18f;
        private const float PinSeconds = 0.12f;
        // The handle's arms stand off the dial: how far their shadow falls from them. The other is that of its hub, which begins at the dial.
        private static readonly (Vector2 off, float dark)[] Shadows = { (new Vector2(10f, -12f), 0.34f), (new Vector2(21f, -25f), 0.5f) };

        private readonly RectTransform[] _turning;
        private readonly Image _glint;
        private readonly Image[] _pins;
        private readonly int _dialSize;
        private float _kick;

        /// <summary>The dial's turn on screen, degrees (clockwise is negative), for tests.</summary>
        public float DialAngle { get; private set; }
        /// <summary>How many pins are out (numbers set), for tests.</summary>
        public int BoltsHome { get; private set; }

        /// <summary>Builds the picture under <paramref name="stage"/>.</summary>
        public SafeLockView(RectTransform stage, int dialSize, int combinationLength, Pictures pictures = default)
        {
            _dialSize = Mathf.Max(1, dialSize);

            Image veil = UiKit.MakeImage(stage, "Veil", new Color(0f, 0f, 0f, 0.74f));
            UiKit.Stretch(veil.rectTransform);
            Image vignette = UiKit.MakeImage(stage, "Vignette", new Color(0f, 0f, 0f, 0.85f));
            vignette.sprite = UiShapes.EdgeGlowSprite(0.35f);
            UiKit.Stretch(vignette.rectTransform);

            RectTransform box = Holder(stage, "Box");
            UiKit.Anchor(box, new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), FrontSize, new Vector2(0.5f, 0.5f));
            RectTransform fades = Holder(box, "Fades");
            UiKit.Stretch(fades);
            fades.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(Fades, Fades);
            Picture(fades, "Front", pictures.Front, FrontSize.x, FrontSize.y);

            // The dial and its handle turn; the light on them does not, and the handle's shadow falls the same way however it is turned.
            RectTransform dial = Turning(box, "Dial", Vector2.zero);
            Picture(dial, "Face", pictures.Dial, DialSize, DialSize);
            Picture(box, "FaceLight", SafeLockArt.FaceLight, DialSize, DialSize);
            _turning = new RectTransform[Shadows.Length + 2];
            for (int i = 0; i < Shadows.Length; i++)
            {
                _turning[i] = Turning(box, "HandleShadow", Shadows[i].off);
                Picture(_turning[i], "Shadow", pictures.Shadow, ShadowSize, ShadowSize).color = new Color(0f, 0f, 0f, Shadows[i].dark);
            }
            RectTransform handle = Turning(box, "Handle", Vector2.zero);
            Picture(handle, "HandleBody", pictures.Handle, HandleSize, HandleSize);
            Picture(box, "HubLight", SafeLockArt.HubLight, SafeLockArt.HubSize, SafeLockArt.HubSize);
            _turning[Shadows.Length] = dial;
            _turning[Shadows.Length + 1] = handle;

            // A glint at the pointer shows that the dial has caught.
            _glint = Picture(box, "Glint", SafeLockArt.SoftDisc, 110f, 110f, new Vector2(0f, DialSize * 0.5f + 14f));
            _glint.color = new Color(1f, 0.85f, 0.45f, 0f);

            _pins = new Image[Mathf.Max(1, combinationLength)];
            for (int i = 0; i < _pins.Length; i++)
                _pins[i] = Picture(box, "Pin" + i, SafeLockArt.Pin, SafeLockArt.PinSize, SafeLockArt.PinSize, new Vector2((i - (_pins.Length - 1) * 0.5f) * PinGap, -PinsUnder));
            Draw(0f, 0, 0f);
        }

        /// <summary>
        /// Shows the dial at <paramref name="position"/> (numbers, fractions allowed) with
        /// <paramref name="numbersSet"/> pins out, and fades the last <see cref="Kick"/>.
        /// </summary>
        public void Draw(float position, int numbersSet, float deltaTime)
        {
            _kick = Mathf.Max(0f, _kick - deltaTime / KickSeconds);
            // Numbers rise counter-clockwise, so turning the dial clockwise brings higher ones to the mark.
            DialAngle = -position * 360f / _dialSize;
            float jolt = _kick > 0f ? Mathf.Sin(_kick * Mathf.PI * 3f) * 1.4f * _kick : 0f;
            Quaternion turn = Quaternion.Euler(0f, 0f, DialAngle + jolt);
            foreach (RectTransform part in _turning) part.localRotation = turn;
            Color glow = _glint.color;
            glow.a = _kick * 0.7f;
            _glint.color = glow;

            BoltsHome = Mathf.Clamp(numbersSet, 0, _pins.Length);
            for (int i = 0; i < _pins.Length; i++)
            {
                // A pin pushes out of its socket as its number is set, and drops back on a wrong one.
                float target = i < BoltsHome ? 1f : 0f;
                Color c = _pins[i].color;
                c.a = deltaTime <= 0f ? target : Mathf.MoveTowards(c.a, target, deltaTime / PinSeconds);
                _pins[i].color = c;
                _pins[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, c.a);
            }
        }

        /// <summary>The dial catches on a number: a short jolt and a glint at the pointer.</summary>
        public void Kick() => _kick = 1f;

        private static RectTransform Holder(RectTransform parent, string name)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        private static RectTransform Turning(RectTransform parent, string name, Vector2 at)
        {
            RectTransform rt = Holder(parent, name);
            UiKit.Anchor(rt, new Vector2(0.5f, 0.5f), at, Vector2.zero, new Vector2(0.5f, 0.5f));
            return rt;
        }

        private static Image Picture(RectTransform parent, string name, Sprite sprite, float width, float height, Vector2 position = default)
        {
            Image img = UiKit.MakeImage(parent, name, sprite != null ? Color.white : new Color(0.05f, 0.04f, 0.03f, 1f));
            img.sprite = sprite;
            UiKit.Anchor(img.rectTransform, new Vector2(0.5f, 0.5f), position, new Vector2(width, height), new Vector2(0.5f, 0.5f));
            return img;
        }
    }
}
