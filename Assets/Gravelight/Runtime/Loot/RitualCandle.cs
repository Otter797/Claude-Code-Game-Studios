using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// A ritual candle that burns, in a hand or on a skull. Its flame can leap up; or it turns cold, eats up the candle and goes out, and a low
    /// stump is left. The candle stands upright, its foot below its own 0. Main thread only.
    /// <example><code>
    /// RitualCandle candle = RitualCandle.Light(eyes.Take(config.RitualCandleModel));
    /// candle.Leap(fire);      // or: candle.Die(cold);
    /// </code></example>
    /// </summary>
    internal sealed class RitualCandle : MonoBehaviour
    {
        private static readonly int GlowId = Shader.PropertyToID("_EmissiveColor");
        // How tall its flame is, metres; how far below the end of the wick that has its foot; and how bright it is (1 = white).
        private const float FlameTall = 0.05f, UnderWick = 0.0085f, FlameBright = 3.4f;
        // Where it stands, only a glow of its own lights its wax, or it would be burnt white: candela, and how far that reaches, metres.
        private const float WaxCandela = 0.035f, WaxReach = 0.4f, SeenFrom = 20f;
        // Once it has leapt up: how much taller and brighter it is, how much of the colour its flame takes on, how long that takes, seconds, and the light that it gives by itself from then on, candela, how far over the wick that comes from, and how far it reaches, metres.
        private const float Leaps = 1.75f, Brighter = 1.35f, Tinged = 0.22f, LeapTakes = 0.3f, OwnCandela = 3.2f, OwnOver = 0.12f, OwnReach = 3.5f;
        // A cold one: how long it takes to eat up the candle, seconds, how much of its height is left then, and how much wider that has run.
        private const float DieTakes = 0.8f, Stump = 0.14f, Spread = 1.45f;
        // From when on in that time the flame shrinks, and the smoke once it is out: how wide, metres, how long it stays, seconds, and how much it hides.
        private const float Shrinks = 0.72f, SmokeWide = 0.13f, SmokeStays = 1.7f, SmokeCover = 0.3f;

        private Transform _wax;
        private Renderer _waxShown;
        private Flipbook _flame;
        private Light _own, _glow;
        private MaterialPropertyBlock _shows;
        private Color _color = Color.white;
        private float _foot, _top, _since;
        private bool _leaps, _dies;

        /// <summary>How far its foot is below its own 0, metres.</summary>
        internal float Foot => _foot;
        /// <summary>How high the stump is that is left of it once it has gone out, metres.</summary>
        internal float StumpHigh => (_top + _foot - UnderWick) * Stump;
        /// <summary>It has gone out.</summary>
        internal bool IsOut { get; private set; }
        /// <summary>How bright its flame is: 1 = as a candle's, 0 = out.</summary>
        internal float Bright { get; private set; } = 1f;
        /// <summary>The middle of its flame, in the world.</summary>
        internal Vector3 Flame => transform.TransformPoint(Vector3.up * (WickAt(1f) + FlameTall * 0.5f));

        /// <summary>Lights a candle.</summary>
        internal static RitualCandle Light(Transform candle)
        {
            var lit = candle.gameObject.AddComponent<RitualCandle>();
            Bounds all = ModelFit.LocalBounds(candle, candle.gameObject);
            (lit._foot, lit._top) = (-all.min.y, all.max.y);
            lit._waxShown = candle.GetComponentInChildren<Renderer>();
            lit._wax = lit._waxShown.transform;
            lit._flame = FlamePicture.Light(candle, Vector3.up * lit.WickAt(1f), FlamePicture.Kind.Candle, FlameTall);
            return lit;
        }

        // How high the flame stands when so much of the candle's height is left.
        private float WickAt(float left) => -_foot + (_top + _foot) * left - UnderWick;

        /// <summary>It stands somewhere from now on: what the room is lit by leaves it out, as with any candle.</summary>
        internal void Stand()
        {
            FireHolder.Hold(gameObject, FireHolder.Kind.SmallFire, transform, Vector3.zero, null);
            _glow = FireHolder.Shine("HolderGlow", transform, Vector3.up * WickAt(1f), 0f, WaxReach, Color.white, FireHolder.Everything & ~FireHolder.RoomLight(FireHolder.Kind.SmallFire), SeenFrom);
            _glow.intensity = WaxCandela;
        }

        /// <summary>Its flame leaps up in that colour, and burns on by itself.</summary>
        internal void Leap(Color color) => (_leaps, _color, _since) = (true, color, 0f);

        /// <summary>Its flame turns to that colour, eats up the candle and goes out.</summary>
        internal void Die(Color color) => (_dies, _color, _since) = (true, color, 0f);

        private void Update()
        {
            if (!_leaps && !_dies || IsOut) return;
            _since += Time.deltaTime;
            if (_leaps) Leaping(Mathf.Clamp01(_since / LeapTakes));
            else Dying(Mathf.Clamp01(_since / DieTakes));
        }

        private void Leaping(float t)
        {
            float up = Mathf.Sin(t * Mathf.PI * 0.75f) / Mathf.Sin(Mathf.PI * 0.75f);   // a little too far at first
            Bright = Mathf.Lerp(1f, Brighter, up);
            Burn(Mathf.Lerp(1f, Leaps, up), Color.Lerp(Color.white, _color, t * Tinged), Bright);
            if (_own != null) return;
            _own = FireHolder.Shine("Light", transform, Vector3.up * (WickAt(1f) + OwnOver), 0f, OwnReach, _color, FireHolder.RoomLight(FireHolder.Kind.SmallFire), SeenFrom);
            _own.intensity = OwnCandela;
            _own.gameObject.AddComponent<TorchFlicker>().Configure(OwnCandela, 0.1f, 6f, 1.3f, crackles: false);
        }

        private void Dying(float t)
        {
            float left = Mathf.Lerp(1f, Stump, Mathf.SmoothStep(0f, 1f, t)), goes = Mathf.Clamp01((t - Shrinks) / (1f - Shrinks));
            float wide = Mathf.Lerp(1f, Spread, Mathf.SmoothStep(0f, 1f, t));
            _wax.localScale = new Vector3(wide, left, wide);
            _wax.localPosition = Vector3.down * (_foot * (1f - left));
            if (_flame != null) _flame.transform.localPosition = Vector3.up * WickAt(left);
            Bright = 1f - goes;
            if (_glow != null) (_glow.transform.localPosition, _glow.intensity, _glow.color) = (Vector3.up * WickAt(left), WaxCandela * Bright, Color.Lerp(Color.white, _color, t * 5f));
            Burn((1f + 0.35f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / Shrinks))) * (1f - goes), Color.Lerp(Color.white, _color, t * 5f), Bright);
            _shows ??= new MaterialPropertyBlock();
            _shows.SetColor(GlowId, Color.black);
            if (t >= 1f || goes > 0.5f) _waxShown.SetPropertyBlock(_shows);   // only its own flame made the wax shine through
            if (t < 1f) return;
            IsOut = true;
            if (_flame != null) Destroy(_flame.gameObject);
            SmokePuff.Blow(transform.TransformPoint(Vector3.up * (WickAt(left) + 0.03f)), Vector3.up * 0.16f, SmokeWide, SmokeStays, SmokeCover);
        }

        private void Burn(float tall, Color color, float bright)
        {
            if (_flame == null) return;
            _flame.transform.localScale = Vector3.one * (FlamePicture.SizeOf(FlameTall) * Mathf.Max(0.001f, tall));
            SpellGlow.Kindle(_flame, color, FlameBright * bright);
        }
    }
}
