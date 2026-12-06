using Gravelight.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Loot
{
    /// <summary>
    /// The safe's combination lock, drawn full screen (display only): a riveted steel door, a
    /// numbered dial that turns under a fixed brass pointer, and one brass pin per number of the
    /// combination that pushes out of its socket as each is set. The pictures are painted by <see cref="SafeLockArt"/>.
    /// <example><code>
    /// var picture = new SafeLockView(view.UseStage(), model.DialSize, model.Length);
    /// picture.Draw(model.Position, model.Step, Time.deltaTime);
    /// </code></example>
    /// </summary>
    public sealed class SafeLockView
    {
        private static readonly Color Ivory = new Color(0.9f, 0.88f, 0.8f);

        private const float DoorSize = SafeLockArt.DoorSize;
        private const float DialRadius = SafeLockArt.DialRadius;
        private const float KickSeconds = 0.18f;
        private const float PinSeconds = 0.12f;
        // The pin sockets: a short row beside the maker's plate, from the door's centre.
        private const float PinGap = 34f, PinRowStart = 196f, PinRowHeight = 84f - DoorSize * 0.5f;

        private readonly RectTransform _knob;
        private readonly RectTransform _dial;
        private readonly Image _indexGlow;
        private readonly Image[] _bolts;
        private readonly int _dialSize;
        private float _kick;

        /// <summary>The dial's turn on screen, degrees (clockwise is negative), for tests.</summary>
        public float DialAngle { get; private set; }
        /// <summary>How many pins are out (numbers set), for tests.</summary>
        public int BoltsHome { get; private set; }

        /// <summary>Builds the picture under <paramref name="stage"/>.</summary>
        public SafeLockView(RectTransform stage, int dialSize, int combinationLength)
        {
            _dialSize = Mathf.Max(2, dialSize);

            // The room falls away: a dark veil, darker at the edges.
            Image veil = UiKit.MakeImage(stage, "Veil", new Color(0f, 0f, 0f, 0.74f));
            UiKit.Stretch(veil.rectTransform);
            Image vignette = UiKit.MakeImage(stage, "Vignette", new Color(0f, 0f, 0f, 0.85f));
            vignette.sprite = UiShapes.EdgeGlowSprite(0.35f);
            UiKit.Stretch(vignette.rectTransform);

            var door = new GameObject("SafeDoor", typeof(RectTransform)).GetComponent<RectTransform>();
            door.SetParent(stage, false);
            UiKit.Anchor(door, new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(DoorSize, DoorSize), new Vector2(0.5f, 0.5f));
            int count = Mathf.Max(1, combinationLength);
            Picture(door, "Plate", SafeLockArt.Door(SlotRects(count)), DoorSize, DoorSize);
            BuildMakersPlate(door);

            // The fixed ring the dial sits in, and the shadow it throws on the door.
            float bezel = (DialRadius + SafeLockArt.BezelWidth) * 2f;
            Picture(door, "BezelShadow", SafeLockArt.SoftDisc, bezel + 70f, bezel + 70f, new Vector2(6f, -9f)).color = new Color(0f, 0f, 0f, 0.7f);
            Picture(door, "Bezel", SafeLockArt.Bezel, bezel, bezel);

            // The dial: its face and numbers turn; the light on it does not.
            _dial = Turning(door, "Dial");
            Picture(_dial, "Face", SafeLockArt.Face(_dialSize, LabelEvery), DialRadius * 2f, DialRadius * 2f);
            BuildNumbers(_dial);
            Picture(door, "FaceLight", SafeLockArt.FaceLight, DialRadius * 2f, DialRadius * 2f);

            float knob = SafeLockArt.KnobRadius * 2f;
            Picture(door, "KnobShadow", SafeLockArt.SoftDisc, knob + 90f, knob + 90f, new Vector2(9f, -13f)).color = new Color(0f, 0f, 0f, 0.75f);
            _knob = Turning(door, "Knob");
            Picture(_knob, "KnobBody", SafeLockArt.Knob, knob, knob);
            Picture(door, "KnobLight", SafeLockArt.KnobLight, knob, knob);

            // The pointer at twelve o'clock, with a glint that shows the dial has caught.
            _indexGlow = Picture(door, "IndexGlow", SafeLockArt.SoftDisc, 110f, 110f, new Vector2(0f, DialRadius + 14f));
            _indexGlow.color = new Color(1f, 0.85f, 0.45f, 0f);
            Picture(door, "PointerShadow", SafeLockArt.Pointer, 36f, 46f, new Vector2(3f, DialRadius + 15f)).color = new Color(0f, 0f, 0f, 0.5f);
            Picture(door, "Pointer", SafeLockArt.Pointer, 36f, 46f, new Vector2(0f, DialRadius + 19f));

            _bolts = BuildBolts(door, count);
            Draw(0f, 0, 0f);
        }

        /// <summary>
        /// Shows the dial at <paramref name="position"/> (numbers, fractions allowed) with
        /// <paramref name="numbersSet"/> bolts home, and fades the last <see cref="Kick"/>.
        /// </summary>
        public void Draw(float position, int numbersSet, float deltaTime)
        {
            _kick = Mathf.Max(0f, _kick - deltaTime / KickSeconds);
            // Numbers rise counter-clockwise, so turning the dial clockwise brings higher ones to the mark.
            DialAngle = -position * 360f / _dialSize;
            float jolt = _kick > 0f ? Mathf.Sin(_kick * Mathf.PI * 3f) * 1.4f * _kick : 0f;
            _dial.localRotation = _knob.localRotation = Quaternion.Euler(0f, 0f, DialAngle + jolt);
            Color glow = _indexGlow.color;
            glow.a = _kick * 0.7f;
            _indexGlow.color = glow;

            BoltsHome = Mathf.Clamp(numbersSet, 0, _bolts.Length);
            for (int i = 0; i < _bolts.Length; i++)
            {
                // A pin pushes out of its socket as its number is set, and drops back on a wrong one.
                float target = i < BoltsHome ? 1f : 0f;
                Color c = _bolts[i].color;
                c.a = deltaTime <= 0f ? target : Mathf.MoveTowards(c.a, target, deltaTime / PinSeconds);
                _bolts[i].color = c;
                _bolts[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, c.a);
            }
        }

        /// <summary>The dial catches on a number: a short jolt and a glint at the index mark.</summary>
        public void Kick() => _kick = 1f;

        private int LabelEvery => _dialSize % 5 == 0 ? 5 : Mathf.Max(1, _dialSize / 8);

        private static void BuildMakersPlate(RectTransform door)
        {
            Image plate = Picture(door, "MakersPlate", SafeLockArt.Plate, 300f, 40f, new Vector2(0f, 84f - DoorSize * 0.5f));
            Text maker = UiKit.MakeText(plate.rectTransform, "Maker", 16, TextAnchor.MiddleCenter, new Color(0.16f, 0.11f, 0.04f));
            UiKit.Stretch(maker.rectTransform);
            maker.text = "HOLLIS & SON  •  LOCKSMITHS";
            // Engraved: no outline, and a thin lit edge below each letter.
            maker.GetComponent<Outline>().enabled = false;
            Shadow lip = maker.gameObject.AddComponent<Shadow>();
            lip.effectColor = new Color(1f, 0.93f, 0.7f, 0.45f);
            lip.effectDistance = new Vector2(0.8f, -0.8f);
        }

        private void BuildNumbers(RectTransform dial)
        {
            for (int n = 0; n < _dialSize; n += LabelEvery)
            {
                float angle = n * 360f / _dialSize;   // counter-clockwise from the top
                Text label = UiKit.MakeText(dial, "Number" + n, 30, TextAnchor.MiddleCenter, Ivory);
                UiKit.Anchor(label.rectTransform, new Vector2(0.5f, 0.5f), Direction(angle) * (DialRadius - 62f), new Vector2(60f, 40f), new Vector2(0.5f, 0.5f));
                label.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                label.fontStyle = FontStyle.Bold;
                label.text = n.ToString();
                label.GetComponent<Outline>().enabled = false;   // painted enamel, not outlined
            }
        }

        // Where pin i sits, from the door's centre.
        private static Vector2 PinAt(int i) => new Vector2(PinRowStart + i * PinGap, PinRowHeight);

        // Pin sockets in door pixels from the bottom left, for the door painter.
        private static Vector2[] SlotRects(int count)
        {
            var at = new Vector2[count];
            for (int i = 0; i < count; i++) at[i] = PinAt(i) + Vector2.one * (DoorSize * 0.5f);
            return at;
        }

        private static Image[] BuildBolts(RectTransform door, int count)
        {
            var pins = new Image[count];
            for (int i = 0; i < count; i++)
            {
                float size = SafeLockArt.SocketRadius * 2f + 2f;
                pins[i] = Picture(door, "Pin" + i, SafeLockArt.Pin, size, size, PinAt(i));
            }
            return pins;
        }

        private static RectTransform Turning(RectTransform parent, string name)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            UiKit.Anchor(rt, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            return rt;
        }

        private static Image Picture(RectTransform parent, string name, Sprite sprite, float width, float height, Vector2 position = default)
        {
            Image img = UiKit.MakeImage(parent, name, Color.white);
            img.sprite = sprite;
            img.raycastTarget = false;
            UiKit.Anchor(img.rectTransform, new Vector2(0.5f, 0.5f), position, new Vector2(width, height), new Vector2(0.5f, 0.5f));
            return img;
        }

        // Unit vector at an angle counter-clockwise from straight up.
        private static Vector2 Direction(float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector2(-Mathf.Sin(r), Mathf.Cos(r));
        }
    }
}
