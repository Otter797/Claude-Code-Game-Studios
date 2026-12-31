using Gravelight.Config;
using Gravelight.Game;
using UnityEngine;
using LightLayers = UnityEngine.Rendering.HighDefinition.RenderingLayerMask;

namespace Gravelight.Loot
{
    /// <summary>
    /// The cursed relic as one sees it: a skull of dark metal that stands on its chin on an altar, and what glows in its sockets. It leans,
    /// writhes and rises as it is told, and falls back to its place when it is let go. It knows no rules: <see cref="RelicGame"/> has them. Put
    /// on when a raid begins, see <see cref="Fit"/>. All places are told in its <see cref="Frame"/>: from the middle of its foot on the altar,
    /// X to the right of who stands before it, Y up, Z away from them, metres.
    /// </summary>
    public sealed class RelicRig : MonoBehaviour
    {
        /// <summary>About the middle of its head, from where its skin is measured.</summary>
        public static readonly Vector3 Middle = new Vector3(0f, 0.185f, 0f);
        /// <summary>The highest place of it.</summary>
        public static readonly Vector3 Crown = new Vector3(0f, 0.3f, 0.02f);
        /// <summary>How far it is lifted until it is yielded, metres.</summary>
        public const float Rises = 0.13f;
        /// <summary>The flask of holy water that is poured over it: from the fist to its lip, and half its thickness where the fist is, metres. Its maker keeps to them.</summary>
        public const float FlaskLong = 0.083f, FlaskThick = 0.037f;

        // A little before each of its sockets, for this model.
        private static readonly Vector3[] Sockets = { new Vector3(-0.042f, 0.19f, -0.079f), new Vector3(0.042f, 0.19f, -0.079f) };
        // It leans over the edge of its jaw: where the middle of that is, and half as wide as it is; and the hands lift it so much more then, metres.
        private static readonly Vector3 Chin = new Vector3(0f, 0f, -0.02f);
        private const float JawWide = 0.05f, LeanLifts = 0.04f;
        // When it leans as far as it goes, its face has turned so far as well, degrees. Lifted so high, metres, it turns about its middle; and when it is highest it has come so much nearer.
        private const float Turns = 16f, FreeFrom = 0.05f, Nearer = 0.05f;
        // The glow in a socket: how wide, metres, how bright (1 = white), and the light it throws, candela, how far before the face, and how far that reaches, metres.
        private const float GlowWide = 0.056f, GlowBright = 2.6f, LightCandela = 1.1f, LightBefore = 0.09f, LightRange = 2.2f, LightSeen = 16f;
        // Nobody is at it: how brightly it glows, how much that swells and sinks, and how fast, radians a second. And how fast a glow gets to what it is to be, for each second.
        private const float AtRest = 0.34f, Breathes = 0.55f, BreathBeat = 1.1f, Fades = 7f;
        // Its smoke, metres and seconds: how wide a puff gets, how long it stays, how much it hides, how many come off it in a second when it writhes, and how much brighter than its colour it is, for the picture of it is dark.
        private const float PuffWide = 0.26f, PuffStays = 0.9f, PuffCover = 0.42f, PuffsPerSecond = 11f, PuffBright = 6f;
        // Let go, it falls, and then rocks: how far, degrees, how fast, radians a second, how soon that dies down, and for how long, seconds.
        private const float Gravity = 9.81f, FallsAtLeast = 0.09f, Rocks = 7f, RockBeat = 26f, RockDies = 7.5f, RocksFor = 0.7f;
        // Its skin is measured in so many directions round it and up it, from so far out, metres.
        private const int Round = 48, High = 25;
        private const float FromOutside = 0.4f, Nothing = 0.03f;

        private readonly float[,] _skin = new float[High, Round];
        private readonly Flipbook[] _glows = new Flipbook[Sockets.Length];
        private LootConfig _config;
        private Transform _relic;
        private Pose _home, _from;
        private Light _light;
        private float _goal, _level, _smokes, _fell, _fallsFor;
        private bool _falls, _over;

        /// <summary>Someone is at work on it.</summary>
        public bool Worked { get; internal set; }
        /// <summary>How brightly its sockets glow now: 0 = they are black.</summary>
        public float Level => _level;
        /// <summary>Its place on the altar, see the class.</summary>
        public Transform Frame { get; private set; }
        /// <summary>The same place on the relic itself: it goes where that goes.</summary>
        public Transform Held { get; private set; }
        /// <summary>The candle that stands before it, or null.</summary>
        internal Transform Candle { get; private set; }

        /// <summary>Readies the relic for a raid. Null when the map has none, or only a block for one.</summary>
        /// <param name="visual">What the altar and the relic are under; their front is +Z.</param>
        /// <param name="relic">The relic under that.</param>
        public static RelicRig Fit(Transform visual, Transform relic, LootConfig config, Transform candle)
        {
            if (visual.TryGetComponent(out RelicRig before)) return before;
            if (relic == null || config.RelicIdolModel == null) return null;
            var rig = visual.gameObject.AddComponent<RelicRig>();
            (rig._config, rig._relic, rig.Candle) = (config, relic, candle);
            Bounds box = ModelFit.LocalBounds(visual, relic.gameObject);
            rig.Frame = Under("RelicFrame", visual, new Vector3(box.center.x, box.min.y, box.center.z));
            rig.Frame.localRotation = Quaternion.Euler(0f, 180f, 0f);
            rig.Held = Under("RelicHeld", rig.Frame, Vector3.zero);
            rig._home = new Pose(rig.Frame.InverseTransformPoint(relic.position), Quaternion.Inverse(rig.Frame.rotation) * relic.rotation);
            for (int i = 0; i < Sockets.Length; i++) rig._glows[i] = SpellGlow.Spot(Under("Socket", rig.Held, Sockets[i]), config.RelicGlow, GlowWide, GlowBright);
            Vector3 face = (Sockets[0] + Sockets[1]) * 0.5f + Vector3.back * LightBefore;
            rig._light = FireHolder.Shine("RelicLight", rig.Held, face, 0f, LightRange, config.RelicGlow, FireHolder.Everything | LightLayers.RenderingLayer4, LightSeen);   // the hands on it too
            rig.Measure();
            rig.Show(0f);
            return rig;
        }

        private static Transform Under(string name, Transform parent, Vector3 at)
        {
            Transform made = new GameObject(name).transform;
            made.SetParent(parent, false);
            made.localPosition = at;
            return made;
        }

        private void Measure()
        {
            using var metal = new ModelSurface(_relic.gameObject);
            Vector3 middle = Frame.TransformPoint(Middle);
            for (int h = 0; h < High; h++)
                for (int r = 0; r < Round; r++)
                {
                    Vector3 way = Frame.rotation * Quaternion.Euler(90f - 180f * h / (High - 1f), 360f * r / Round, 0f) * Vector3.forward;
                    _skin[h, r] = metal.Meets(middle + way * FromOutside, -way, FromOutside, out RaycastHit hit) ? FromOutside - hit.distance : Nothing;
                }
        }

        /// <summary>How far its skin is from its <see cref="Middle"/> that way.</summary>
        internal float Skin(Vector3 way)
        {
            float round = Mathf.Repeat(Mathf.Atan2(way.x, way.z) / (2f * Mathf.PI), 1f) * Round, high = (Mathf.Asin(Mathf.Clamp(way.normalized.y, -1f, 1f)) / Mathf.PI + 0.5f) * (High - 1);
            int r = (int)round % Round, next = (r + 1) % Round, h = Mathf.Min((int)high, High - 2);
            float across = round - (int)round, up = high - h;
            return Mathf.Lerp(Mathf.Lerp(_skin[h, r], _skin[h, next], across), Mathf.Lerp(_skin[h + 1, r], _skin[h + 1, next], across), up);
        }

        /// <summary>About how far a place is from its skin, less than 0 inside it: in the frame of <see cref="Held"/>.</summary>
        internal float Off(Vector3 place) => (place - Middle).magnitude - Skin(place - Middle);

        // ------------------------------------------------------------------ what happens to it

        /// <summary>How it stands when the curse has leaned it so far, from -1 (to the left) to 1, and it is lifted so high, metres.</summary>
        /// <param name="grip">1 when hands have it, 0 when it rocks by itself.</param>
        internal Pose Leaned(float mark, float lifted, float grip = 1f)
        {
            float lean = -mark * _config.RelicLeans, free = Mathf.Clamp01(lifted / FreeFrom);
            Quaternion turned = Quaternion.AngleAxis(mark * Turns, Vector3.down) * Quaternion.AngleAxis(lean, Vector3.forward);
            Vector3 about = Vector3.Lerp(Chin, Middle, free);
            float onEdge = ((1f - free) * JawWide + LeanLifts * grip) * Mathf.Abs(Mathf.Sin(lean * Mathf.Deg2Rad));
            return new Pose(about + new Vector3(0f, lifted + onEdge, -Nearer * lifted / Rises) - turned * about, turned);
        }

        /// <summary>It is there now, in its frame: hands have it.</summary>
        internal void Put(Pose place)
        {
            Held.SetLocalPositionAndRotation(place.position, place.rotation);
            _relic.SetPositionAndRotation(Held.TransformPoint(_home.position), Held.rotation * _home.rotation);
        }

        /// <summary>How brightly it is to glow while someone is at work on it.</summary>
        internal void Glow(float level) => _goal = level;

        /// <summary>It flares up, and from there comes back to what it is to be.</summary>
        internal void Flare(float level) => _level = Mathf.Max(_level, level);

        /// <summary>Its smoke comes off it for so long, by a share of how it does when it writhes.</summary>
        internal void Smoke(float dt, float share)
        {
            for (_smokes += dt * PuffsPerSecond * share; _smokes >= 1f; _smokes -= 1f)
            {
                Vector3 way = Random.onUnitSphere;
                way = new Vector3(way.x, Mathf.Abs(way.y) * 0.8f, Mathf.Abs(way.z) * 0.7f).normalized;   // not into the eyes of who holds it
                Puff(Middle + way * (Skin(way) - 0.01f), way * 0.12f + Vector3.up * 0.2f, 1f);
            }
        }

        private void Puff(Vector3 at, Vector3 drift, float large) =>
            SmokePuff.Blow(Held.TransformPoint(at), Frame.TransformDirection(drift), PuffWide * large, PuffStays * large, PuffCover, _config.RelicSmoke * PuffBright);

        /// <summary>The curse lets go of it: it goes dark, with a last breath.</summary>
        internal void Yield()
        {
            (_goal, _over) = (0f, true);
            foreach (Vector3 socket in Sockets) Puff(socket, new Vector3(socket.x * 2f, 0.1f, -0.16f), 1.25f);
            Puff(Crown, Vector3.up * 0.3f, 1.6f);
        }

        /// <summary>It was taken, and is gone.</summary>
        public void Settle()
        {
            (Worked, _over, _falls) = (false, true, false);
            Held.gameObject.SetActive(false);
        }

        /// <summary>Nobody has it any more: it falls back to its place, if it is not there.</summary>
        internal void Rest()
        {
            Worked = false;
            _from = new Pose(Held.localPosition, Held.localRotation);
            _falls = _from.position.sqrMagnitude > 1e-8f || Quaternion.Angle(_from.rotation, Quaternion.identity) > 0.01f;
            (_fell, _fallsFor) = (0f, Mathf.Max(FallsAtLeast, Mathf.Sqrt(2f * Mathf.Max(0f, _from.position.y) / Gravity)));
        }

        private void LateUpdate()
        {
            if (_falls) Fall(Time.deltaTime);
            Show(Time.deltaTime);
        }

        private void Fall(float dt)
        {
            _fell += dt;
            float share = _fell / _fallsFor, rocks = _fell - _fallsFor;
            if (share < 1f) Put(new Pose(_from.position * (1f - share * share), Quaternion.Slerp(_from.rotation, Quaternion.identity, share)));
            else if (rocks < RocksFor) Put(Leaned(Rocks / _config.RelicLeans * Mathf.Exp(-RockDies * rocks) * Mathf.Sin(RockBeat * rocks), 0f, 0f));
            else
            {
                Put(new Pose(Vector3.zero, Quaternion.identity));
                _falls = false;
            }
        }

        private void Show(float dt)
        {
            float goal = Worked || _over ? _goal : AtRest * (1f + Breathes * Mathf.Sin(Time.time * BreathBeat));
            _level = Mathf.Lerp(goal, _level, Mathf.Exp(-Fades * dt));
            bool seen = _level > 0.01f;
            foreach (Flipbook glow in _glows)
            {
                if (glow == null) continue;
                if (glow.gameObject.activeSelf != seen) glow.gameObject.SetActive(seen);
                SpellGlow.Kindle(glow, _config.RelicGlow, GlowBright * _level);
            }
            _light.enabled = seen;
            _light.intensity = LightCandela * _level;
        }
    }
}
