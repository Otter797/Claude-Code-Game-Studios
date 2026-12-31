using System;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Game;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Gravelight.Loot
{
    /// <summary>
    /// The ritual skulls as one sees them: four of them in a row on their table, what glows in their sockets, and the candles that were set on
    /// their crowns. It knows no rules: <see cref="SkullRiddleGame"/> tells it what happens to them. Put on when a raid begins, see
    /// <see cref="Fit"/>: a map has them where the table's maker laid them. The first skull is on the left of who stands before them.
    /// </summary>
    public sealed class SkullsRig : MonoBehaviour
    {
        /// <summary>How many there are.</summary>
        public const int Skulls = 4;

        private static readonly int GlowId = Shader.PropertyToID("_EmissiveColor"), ColorId = Shader.PropertyToID("_BaseColor");
        // On the model's skull, in the units of its own shape: a little inside each of its sockets, and its teeth.
        private static readonly Vector3[] Sockets = { new Vector3(0.52f, 1.1f, 1.8f), new Vector3(-0.4f, 1.45f, 1.8f) };
        private static readonly Vector3 Mouth = new Vector3(0.15f, 0.6f, 2.5f);
        // How much of the way each turns to who stands before them, and how far it is off from that, degrees: nobody laid them with a ruler.
        private const float Turns = 0.75f;
        private static readonly float[] Askew = { 5f, -4f, 3f, -6f };
        // They lie so deep in the dust of the table, and a candle's foot so deep in its own wax, metres.
        private const float Dust = 0.0015f, InWax = 0.003f;
        // What they say is written so far below the table's edge, metres.
        private const float WordsUnder = 0.02f;
        // The glow in a socket: how wide, metres, how bright (1 = white), and the light it throws, candela, how far before the face, and how far that reaches, metres.
        private const float GlowWide = 0.052f, GlowBright = 2.6f, LightCandela = 0.85f, LightBefore = 0.075f, LightRange = 1.8f, LightSeen = 16f;
        // Nobody is at it: how brightly they glow, how much that swells and sinks, and how fast, radians a second.
        private const float AtRest = 0.16f, Breathes = 0.6f, BreathBeat = 0.9f;
        // How fast a glow gets to what it is to be, for each second.
        private const float Fades = 3.4f;
        // One that speaks trembles: how far, degrees, how fast, radians a second, and for how long, seconds; and its breath is seen: how wide, metres, for how long, seconds, and how much it hides.
        private const float Trembles = 1.1f, TrembleBeat = 95f, TrembleTakes = 0.4f, BreathWide = 0.16f, BreathStays = 1.1f, BreathCover = 0.1f;
        // The curse: how brightly they flash, the light of it, candela, and how long it lasts, seconds.
        private const float CurseLevel = 1.9f, CurseCandela = 26f, CurseStays = 0.5f;
        // The right one: how brightly it burns within, and the others with it.
        private const float FireLevel = 1.5f, WithIt = 0.55f;

        private sealed class Seat
        {
            internal Transform At, Skull;
            internal Quaternion Lies;
            internal Vector3 Crown;   // under the seat
            internal RitualCandle On;   // the last candle that was set on it
            internal float Stumps;   // how high those are that are left on it, metres
            internal readonly Flipbook[] Glows = new Flipbook[Sockets.Length];
            internal Light Light;
            internal float Level, Goal, Trembles;
            internal bool Burns;
        }

        private readonly Seat[] _seats = new Seat[Skulls];
        private LootConfig _config;
        private MaterialPropertyBlock _shows;
        private float _top, _edge;
        private bool _over;

        /// <summary>Someone is at work on them.</summary>
        public bool Worked { get; internal set; }
        /// <summary>The true flame burns in this one, or -1.</summary>
        public int Burning => Array.FindIndex(_seats, s => s.Burns);
        /// <summary>How many candles stand on them, burning or not.</summary>
        public int Candles { get; private set; }

        /// <summary>How brightly a skull's sockets glow now: 0 = they are black.</summary>
        public float Level(int skull) => _seats[skull].Level;
        /// <summary>The highest place of a skull, in the world.</summary>
        public Vector3 CrownOf(int skull) => _seats[skull].At.TransformPoint(_seats[skull].Crown);
        /// <summary>Where what a skull says is written: under it, at the edge of the table, in the world.</summary>
        public Vector3 UnderOf(int skull) => transform.TransformPoint(new Vector3(_seats[skull].At.localPosition.x, _top - WordsUnder, _edge));
        /// <summary>How far to the right of the table's middle a skull is, for who stands before it, metres.</summary>
        public float AcrossOf(int skull) => -_seats[skull].At.localPosition.x;
        /// <summary>How high their table is, metres.</summary>
        public float Top => _top;

        /// <summary>Lays out the skulls for a raid. Null when there are not four of them, or the game has no candle to set on them.</summary>
        /// <param name="visual">What the table and the skulls are under; their front is +Z.</param>
        public static SkullsRig Fit(Transform visual, LootConfig config)
        {
            if (visual.TryGetComponent(out SkullsRig before)) return before;
            string table = string.IsNullOrEmpty(config.ShrineTableParts) ? "Table" : config.ShrineTableParts.Split(',')[0];
            var skulls = new List<Transform>();
            GameObject under = null;
            foreach (MeshFilter part in visual.GetComponentsInChildren<MeshFilter>())
            {
                if (part.sharedMesh == null) continue;
                if (part.name.StartsWith("Skull", StringComparison.OrdinalIgnoreCase)) skulls.Add(part.transform);
                else if (part.name.IndexOf(table, StringComparison.OrdinalIgnoreCase) >= 0) under = part.gameObject;
            }
            if (config.RitualCandleModel == null || under == null || skulls.Count != Skulls) return null;
            var rig = visual.gameObject.AddComponent<SkullsRig>();
            rig._config = config;
            skulls.Sort((a, b) => visual.InverseTransformPoint(b.position).x.CompareTo(visual.InverseTransformPoint(a.position).x));
            using (var wood = new ModelSurface(under))
                for (int i = 0; i < Skulls; i++) rig._seats[i] = rig.Sit(skulls[i], i, wood);
            rig.Show(0f);
            return rig;
        }

        private Seat Sit(Transform skull, int number, ModelSurface table)
        {
            Vector2 row = _config.SkullsRow;
            var foot = new Vector3((0.5f - number / (Skulls - 1f)) * row.x, 0f, row.y);   // who stands before them has +X on the left
            if (table.Meets(transform.TransformPoint(foot + Vector3.up * 3f), Vector3.down, 3f, out RaycastHit hit)) foot.y = transform.InverseTransformPoint(hit.point).y;
            _top = foot.y;
            var front = new Vector3(foot.x, _top - WordsUnder, foot.z + 2f);
            _edge = table.Meets(transform.TransformPoint(front), -transform.forward, 2f, out hit) ? transform.InverseTransformPoint(hit.point).z : foot.z;

            var seat = new Seat { At = new GameObject("SkullSeat_" + number).transform, Skull = skull };
            seat.At.SetParent(transform, false);
            seat.At.localPosition = foot;
            float turn = Mathf.Atan2(-foot.x, _config.SkullsEyes.z - foot.z) * Mathf.Rad2Deg * Turns + Askew[number];
            Quaternion upright = Quaternion.Inverse(transform.rotation) * skull.rotation;   // as the table's maker laid it: its face to the front
            skull.SetParent(seat.At, true);
            skull.rotation = transform.rotation * Quaternion.Euler(0f, turn, 0f) * upright;
            var old = new MaterialPropertyBlock();
            old.SetColor(ColorId, _config.SkullsBone);
            skull.GetComponent<Renderer>().SetPropertyBlock(old);

            Bounds box = default;
            Vector3 crown = Vector3.down * 100f;
            Vector3[] points = skull.GetComponent<MeshFilter>().sharedMesh.vertices;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 at = seat.At.InverseTransformPoint(skull.TransformPoint(points[i]));
                if (i == 0) box = new Bounds(at, Vector3.zero);
                else box.Encapsulate(at);
                if (at.y > crown.y) crown = at;
            }
            var way = new Vector3(-box.center.x, -box.min.y - Dust, -box.center.z);
            skull.localPosition += way;
            (seat.Lies, seat.Crown) = (skull.localRotation, crown + way);

            Vector3 middle = Vector3.zero;
            for (int i = 0; i < Sockets.Length; i++)
            {
                Vector3 socket = skull.TransformPoint(Sockets[i]);
                middle += socket / Sockets.Length;
                var holder = new GameObject("Socket").transform;
                holder.SetParent(seat.At, false);
                holder.position = socket;
                seat.Glows[i] = SpellGlow.Spot(holder, _config.SkullsColor, GlowWide, GlowBright);
            }
            Vector3 face = seat.At.InverseTransformPoint(middle) + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * LightBefore;
            seat.Light = FireHolder.Shine("SkullLight", seat.At, face, 0f, LightRange, _config.SkullsColor, FireHolder.Everything, LightSeen);
            return seat;
        }

        // ------------------------------------------------------------------ what happens to them

        /// <summary>How brightly a skull is to glow while someone is at work on them.</summary>
        internal void Glow(int skull, float level) => _seats[skull].Goal = level;

        /// <summary>It whispers: its sockets light up, it trembles, and its breath is seen.</summary>
        internal void Speak(int skull, float level)
        {
            Seat seat = _seats[skull];
            (seat.Level, seat.Trembles) = (Mathf.Max(seat.Level, level), TrembleTakes);
            Vector3 mouth = seat.Skull.TransformPoint(Mouth), ahead = (seat.Light.transform.position - seat.Skull.TransformPoint((Sockets[0] + Sockets[1]) * 0.5f)).normalized;
            SmokePuff.Blow(mouth, ahead * 0.22f + Vector3.up * 0.03f, BreathWide, BreathStays, BreathCover, Color.Lerp(SmokePuff.Grey, _config.SkullsColor * 1.4f, 0.5f));
        }

        /// <summary>A candle was set on a skull: it stands there from now on.</summary>
        internal void Stand(RitualCandle candle, int skull, CloseUp hands)
        {
            hands.Leave(candle.transform, _seats[skull].At);
            candle.transform.SetPositionAndRotation(FootOn(skull) + transform.up * candle.Foot, Quaternion.LookRotation(transform.forward, transform.up));
            candle.Stand();
            _seats[skull].On = candle;
            Candles++;
        }

        /// <summary>Where the foot of a candle stands on a skull, in the world: on its crown, or on what is left there of the one before.</summary>
        internal Vector3 FootOn(int skull) => CrownOf(skull) + transform.up * (_seats[skull].Stumps - InWax);

        /// <summary>It was the right one: the true flame burns in it, and glimmers in the others.</summary>
        internal void Burn(int skull)
        {
            for (int i = 0; i < Skulls; i++)
            {
                _seats[i].Burns = i == skull;
                _seats[i].Goal = i == skull ? FireLevel : WithIt;
            }
            _seats[skull].Level = CurseLevel;
            SpellGlow.Gleam(CrownOf(skull) + transform.up * 0.2f + transform.forward * 0.1f, _config.SkullsFire, CurseCandela, CurseStays * 1.6f);
        }

        /// <summary>It was the wrong one: all of them flash up.</summary>
        internal void Curse(int skull)
        {
            foreach (Seat seat in _seats) (seat.Level, seat.Trembles) = (CurseLevel, TrembleTakes);
            if (_seats[skull].On != null) _seats[skull].Stumps += _seats[skull].On.StumpHigh - InWax;
            Vector3 at = CrownOf(skull) + transform.forward * 0.16f;
            SpellGlow.Gleam(at, _config.SkullsColor, CurseCandela, CurseStays);
            for (int i = 0; i < Skulls; i++)
                SmokePuff.Blow(_seats[i].Skull.TransformPoint(Mouth), transform.forward * Random.Range(0.3f, 0.6f) + transform.up * Random.Range(0.02f, 0.14f), BreathWide * 2.2f, BreathStays * 1.3f, BreathCover * 2f, Color.Lerp(SmokePuff.Grey, _config.SkullsColor * 1.4f, 0.6f));
        }

        /// <summary>It is over, and has been for a while: the flame burns on in the one that had it.</summary>
        public void Settle()
        {
            Worked = false;
            foreach (Seat seat in _seats)
            {
                seat.Goal = seat.Burns ? FireLevel : 0f;
                if (!seat.Burns) seat.Level = 0f;
            }
            _over = true;
        }

        /// <summary>Nobody is at work on them any more.</summary>
        internal void Rest() => Worked = false;

        private void LateUpdate() => Show(Time.deltaTime);

        private void Show(float dt)
        {
            _shows ??= new MaterialPropertyBlock();
            bool fire = Burning >= 0;
            for (int i = 0; i < Skulls; i++)
            {
                Seat seat = _seats[i];
                float goal = Worked || _over ? seat.Goal : AtRest * (1f + Breathes * Mathf.Sin(Time.time * BreathBeat + i * 1.9f));
                if (seat.Burns) goal *= 0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 5f, i);
                seat.Level = Mathf.Lerp(goal, seat.Level, Mathf.Exp(-Fades * dt));
                seat.Trembles = Mathf.MoveTowards(seat.Trembles, 0f, dt);
                float shaken = Trembles * (seat.Trembles / TrembleTakes);
                seat.Skull.localRotation = Quaternion.Euler(shaken * Mathf.Sin(Time.time * TrembleBeat), 0f, shaken * Mathf.Sin(Time.time * TrembleBeat * 0.83f + 1f)) * seat.Lies;

                Color color = fire ? _config.SkullsFire : _config.SkullsColor;
                bool seen = seat.Level > 0.01f;
                foreach (Flipbook glow in seat.Glows)
                {
                    if (glow == null) continue;
                    if (glow.gameObject.activeSelf != seen) glow.gameObject.SetActive(seen);
                    _shows.SetVector(GlowId, color.linear * (GlowBright * seat.Level));
                    glow.GetComponent<Renderer>().SetPropertyBlock(_shows);
                }
                seat.Light.enabled = seen;
                seat.Light.color = color;
                seat.Light.intensity = LightCandela * seat.Level;
            }
        }
    }
}
