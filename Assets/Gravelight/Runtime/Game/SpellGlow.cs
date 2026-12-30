using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.Game
{
    /// <summary>
    /// Light with nothing solid in it, for spells: a ball of it in flight and the tail behind it, a flash where one ends, a
    /// stroke of lightning. Each lights what is near it. They are drawn with the effects library's soft glow; without one
    /// nothing is drawn and the call answers false, so that the caller can draw a plain shape. Main thread only.
    /// <example><code>
    /// if (!SpellGlow.Ball(bolt.transform, new Color(0.7f, 0.3f, 0.9f), 0.36f)) DrawPlainBall();
    /// SpellGlow.Flash(point, color, 0.8f, 0.2f);
    /// SpellGlow.Lightning(hand, chest, color, 0.25f);
    /// </code></example>
    /// </summary>
    public static class SpellGlow
    {
        // The glow round a ball and the white-hot heart of it: how wide, as a share of the ball, and how much brighter than white.
        private const float HaloSize = 3.2f, HaloStrength = 2.4f, HeartSize = 1.25f, HeartStrength = 4.5f;
        // How long the light lingers behind it, seconds; how wide the tail begins, as a share of the ball; how far it fades at its head once the ball is gone, metres.
        private const float TailSeconds = 0.16f, TailWide = 1.1f, TailStrength = 3f, TailHead = 0.35f;
        // A flash is drawn that far before what was struck, as a share of its width, so that a wall which slants away does not cut it off in a line.
        private const float FlashStrength = 5f, FlashBefore = 0.5f;
        // Lightning: how far aside it goes, as a share of its length; how wide its hot thread and the glow round it are, metres; how often it jumps, seconds.
        private const float Crook = 0.085f, Thread = 0.05f, ThreadStrength = 16f, Haze = 0.34f, HazeStrength = 1f, Jump = 0.05f;
        // It begins that thin, as a share of its width further on: it comes out of a staff right before the eyes.
        private const float Root = 0.2f, StrikeSize = 0.5f;
        private const int Forks = 4;
        // The light each throws on what is near it. The game's torches are 720 candela, its candles 70. It comes from a source that
        // wide, metres, and hangs so far out from what was struck: from a point on a wall it would burn the wall white.
        private const float BallCandela = 70f, FlashCandela = 110f, LightningCandela = 150f, Reach = 9f, SourceRadius = 0.3f, FlashOff = 0.6f;
        // Further off than this their light is left out.
        private const float SeenFrom = 40f;

        private static readonly int EmissiveId = Shader.PropertyToID("_EmissiveColor");

        /// <summary>Makes <paramref name="holder"/> a ball of light, <paramref name="size"/> metres across, that draws a tail behind it as it moves.</summary>
        /// <param name="candela">How strongly it lights what is near it.</param>
        public static bool Ball(Transform holder, Color color, float size, float candela = BallCandela)
        {
            FxLibrary fx = FxLibrary.Instance;
            if (fx == null || fx.Glow == null) return false;
            Picture(holder, fx, "Glow", size * HaloSize, color, HaloStrength);
            Picture(holder, fx, "Heart", size * HeartSize, Color.Lerp(color, Color.white, 0.6f), HeartStrength);
            Carry(holder, color, candela);
            var tail = new GameObject("GlowTail").AddComponent<Tail>();
            tail.Follow(holder, fx, color, size * TailWide);
            return true;
        }

        /// <summary>A light of so many <paramref name="candela"/> that goes with <paramref name="holder"/>.</summary>
        public static Light Carry(Transform holder, Color color, float candela, float reach = Reach)
        {
            Light light = FireHolder.Shine("Light", holder, Vector3.zero, 0f, reach, color, FireHolder.Everything, SeenFrom);
            light.intensity = candela;
            light.GetComponent<HDAdditionalLightData>().shapeRadius = SourceRadius;
            return light;
        }

        /// <summary>A burst of light at a point that swells to <paramref name="size"/> metres across and is gone after <paramref name="seconds"/>.</summary>
        /// <param name="outward">Out from what was struck there: its light hangs a little that way.</param>
        public static bool Flash(Vector3 at, Color color, float size, float seconds, Vector3 outward = default)
        {
            FxLibrary fx = FxLibrary.Instance;
            if (fx == null || fx.Glow == null) return false;
            var go = new GameObject("GlowFlash");
            go.transform.position = at;
            Flipbook picture = Picture(go.transform, fx, "Glow", size, color, FlashStrength);
            picture.Fill(size * FlashBefore, Gravelight.Enemies.BloodFx.FloorUnder(at + outward * 0.05f));
            Light light = Carry(go.transform, color, FlashCandela);
            light.transform.localPosition = outward * FlashOff;
            go.AddComponent<Fading>().Begin(picture, light, color, size, seconds);
            return true;
        }

        /// <summary>Light alone, with nothing to see where it comes from, that is gone after <paramref name="seconds"/>.</summary>
        public static void Gleam(Vector3 at, Color color, float candela, float seconds, float reach = Reach)
        {
            var go = new GameObject("Gleam");
            go.transform.position = at;
            go.AddComponent<Fading>().Begin(null, Carry(go.transform, color, candela, reach), color, 0f, seconds);
        }

        /// <summary>A forked stroke of lightning between two points that jumps about for <paramref name="seconds"/>, with a flash where it strikes.</summary>
        /// <param name="root">What it comes out of, when that can move (the staff in a hand): its beginning stays on it.</param>
        public static bool Lightning(Vector3 from, Vector3 to, Color color, float seconds, Transform root = null)
        {
            FxLibrary fx = FxLibrary.Instance;
            if (fx == null || fx.Glow == null) return false;
            new GameObject("Lightning").AddComponent<Stroke>().Begin(from, to, fx, color, seconds, root);
            Flash(to, color, StrikeSize, seconds, (from - to).normalized);
            return true;
        }

        /// <summary>A crooked way from one point to another: each half of it is pushed aside, then each half of those by less, and so on.</summary>
        /// <param name="aside">How far the first push may go, metres.</param>
        public static List<Vector3> Crooked(Vector3 from, Vector3 to, float aside)
        {
            const int Halvings = 5;
            var path = new List<Vector3> { from, to };
            for (int halving = 0; halving < Halvings; halving++, aside *= 0.56f)
                for (int i = path.Count - 1; i > 0; i--)
                    path.Insert(i, (path[i] + path[i - 1]) * 0.5f + Vector3.ProjectOnPlane(Random.insideUnitSphere, to - from) * aside);
            return path;
        }

        /// <summary>A spot of light that lights nothing itself, <paramref name="size"/> metres across and so much brighter than white: an ember, a spark. Null without an effects library.</summary>
        internal static Flipbook Spot(Transform holder, Color color, float size, float strength)
        {
            FxLibrary fx = FxLibrary.Instance;
            return fx == null || fx.Glow == null ? null : Picture(holder, fx, "Spot", size, color, strength);
        }

        private static Flipbook Picture(Transform holder, FxLibrary fx, string name, float size, Color color, float strength)
        {
            Flipbook glow = Flipbook.Make(holder, fx.Glow, 1, 1, size, 0f, true);
            glow.name = name;
            Kindle(glow, color, strength);
            return glow;
        }

        /// <summary>Makes a glow brighter or dimmer.</summary>
        internal static void Kindle(Flipbook glow, Color color, float strength)
        {
            if (glow == null) return;
            var light = new MaterialPropertyBlock();
            light.SetVector(EmissiveId, color.linear * strength);   // a block does not convert the colour of a light
            glow.GetComponent<Renderer>().SetPropertyBlock(light);
        }

        // What a ball of light leaves behind it. It outlives the ball by as long as the light lingers.
        private sealed class Tail : MonoBehaviour
        {
            private const float Step = 0.03f;   // no more of its way is kept than this, metres

            private readonly List<Vector3> _way = new List<Vector3>(), _head = new List<Vector3>(), _rest = new List<Vector3>();
            private readonly List<float> _when = new List<float>();
            private Transform _ball;
            private GlowRibbon _ribbon;
            private float _wide;

            public void Follow(Transform ball, FxLibrary fx, Color color, float wide)
            {
                _ball = ball;
                _wide = wide;
                _ribbon = new GlowRibbon(gameObject, fx.Glow);
                _ribbon.Shine(color, TailStrength);
                _way.Add(ball.position);
                _when.Add(Time.time);
            }

            private void LateUpdate()
            {
                if (_ball != null)
                {
                    // The newest point goes with the ball; the one before it stays where the ball was.
                    if (_way.Count < 2 || (_way[0] - _way[1]).sqrMagnitude > Step * Step)
                    {
                        _way.Insert(0, _ball.position);
                        _when.Insert(0, Time.time);
                    }
                    else
                    {
                        _way[0] = _ball.position;
                        _when[0] = Time.time;
                    }
                }
                while (_way.Count > 0 && Time.time - _when[_way.Count - 1] > TailSeconds)
                {
                    _way.RemoveAt(_way.Count - 1);
                    _when.RemoveAt(_when.Count - 1);
                }
                if (_way.Count == 0 && _ball == null)
                {
                    Destroy(gameObject);
                    return;
                }
                _ribbon.Clear();
                if (_ball != null) _ribbon.Add(_way, _wide, _wide * 0.15f, 1f, 0f);
                else
                {
                    TakeHead();
                    _ribbon.Add(_head, _wide * 0.5f, _wide, 0f, 1f);
                    _ribbon.Add(_rest, _wide, _wide * 0.15f, 1f, 0f);
                }
                _ribbon.Draw();
            }

            // With no ball before it the tail would end in a straight edge: its first piece is drawn by itself, fading.
            private void TakeHead()
            {
                _head.Clear();
                _rest.Clear();
                float all = 0f, taken = 0f;
                for (int i = 1; i < _way.Count; i++) all += (_way[i] - _way[i - 1]).magnitude;
                float head = Mathf.Min(TailHead, all * 0.4f);
                if (head <= 0f) return;
                _head.Add(_way[0]);
                for (int i = 1; i < _way.Count; i++)
                {
                    float step = (_way[i] - _way[i - 1]).magnitude;
                    if (taken + step < head)
                    {
                        taken += step;
                        _head.Add(_way[i]);
                        continue;
                    }
                    Vector3 cut = Vector3.Lerp(_way[i - 1], _way[i], (head - taken) / step);
                    _head.Add(cut);
                    _rest.Add(cut);
                    for (int n = i; n < _way.Count; n++) _rest.Add(_way[n]);
                    return;
                }
            }

            private void OnDestroy() => _ribbon?.Release();
        }

        private sealed class Fading : MonoBehaviour
        {
            private Flipbook _picture;
            private Light _light;
            private Color _color;
            private float _size, _seconds, _age, _candela;

            public void Begin(Flipbook picture, Light light, Color color, float size, float seconds)
            {
                _picture = picture;
                _light = light;
                _color = color;
                _size = size;
                _seconds = Mathf.Max(0.02f, seconds);
                _candela = light.intensity;
                Show();
            }

            private void Update()
            {
                _age += Time.deltaTime;
                if (_age >= _seconds) Destroy(gameObject);
                else Show();
            }

            private void Show()
            {
                float t = _age / _seconds, left = (1f - t) * (1f - t);
                _light.intensity = _candela * left;
                if (_picture == null) return;
                _picture.transform.localScale = Vector3.one * (_size * Mathf.Lerp(0.55f, 1f, Mathf.Sqrt(t)));
                Kindle(_picture, _color, FlashStrength * left);
            }
        }

        private sealed class Stroke : MonoBehaviour
        {
            private readonly List<GlowRibbon> _ribbons = new List<GlowRibbon>();
            private Transform _root;
            private Vector3 _from, _to, _onRoot;
            private Color _color;
            private Light _light;
            private Random.State _way;   // the throws that made the way it now takes
            private float _seconds, _age, _next;

            public void Begin(Vector3 from, Vector3 to, FxLibrary fx, Color color, float seconds, Transform root)
            {
                _from = from;
                _to = to;
                _root = root;
                if (root != null) _onRoot = root.InverseTransformPoint(from);
                _color = color;
                _seconds = Mathf.Max(0.02f, seconds);
                foreach (string part in new[] { "Haze", "Thread" })
                {
                    var go = new GameObject(part);
                    go.transform.SetParent(transform, false);
                    _ribbons.Add(new GlowRibbon(go, fx.Glow));
                }
                var middle = new GameObject("Middle").transform;
                middle.SetParent(transform, false);
                middle.position = Vector3.Lerp(from, to, 0.6f);
                _light = Carry(middle, color, LightningCandela);
                Show();
            }

            private void LateUpdate()
            {
                _age += Time.deltaTime;
                if (_age >= _seconds)
                {
                    Destroy(gameObject);
                    return;
                }
                Show();
            }

            // Takes a new way when it is time to jump. Until then it is made by the same throws again, from where its root has gone.
            private void Show()
            {
                if (_root != null) _from = _root.TransformPoint(_onRoot);
                Random.State others = Random.state;
                bool jumps = _age >= _next;
                if (jumps) (_next, _way) = (_age + Jump, others);
                else Random.state = _way;
                Lay();
                if (!jumps) Random.state = others;
            }

            // It dims towards its end.
            private void Lay()
            {
                float left = 1f - 0.65f * _age / _seconds, length = (_to - _from).magnitude;
                foreach (GlowRibbon r in _ribbons) r.Clear();
                List<Vector3> way = Crooked(_from, _to, length * Crook);
                // The glow round it comes up over its first piece: begun at full strength it would end in a straight edge at the staff.
                int full = way.Count / 8;
                float wide = Mathf.Lerp(Haze * Root, Haze, full / (way.Count - 1f));
                _ribbons[0].Add(way.GetRange(0, full + 1), Haze * Root, wide, 0f, 1f);
                _ribbons[0].Add(way.GetRange(full, way.Count - full), wide, Haze, 1f, 1f);
                _ribbons[1].Add(way, Thread * Root, Thread, 1f, 1f);
                for (int i = 0; i < Forks; i++)
                {
                    int at = Random.Range(way.Count / 6, way.Count * 5 / 6);
                    Vector3 on = (_to - _from).normalized + Vector3.ProjectOnPlane(Random.onUnitSphere, _to - _from).normalized * Random.Range(0.45f, 1.1f);
                    float far = length * Random.Range(0.1f, 0.26f);
                    List<Vector3> fork = Crooked(way[at], way[at] + on.normalized * far, far * Crook * 1.4f);
                    _ribbons[0].Add(fork, Haze * 0.6f, 0f, 0.7f, 0f);
                    _ribbons[1].Add(fork, Thread * 0.7f, 0f, 0.9f, 0.2f);
                }
                _ribbons[0].Shine(_color, HazeStrength * left);
                _ribbons[1].Shine(Color.Lerp(_color, Color.white, 0.45f), ThreadStrength * left);
                _light.intensity = LightningCandela * left;
                foreach (GlowRibbon r in _ribbons) r.Draw();
            }

            private void OnDestroy()
            {
                foreach (GlowRibbon r in _ribbons) r.Release();
            }
        }
    }
}
