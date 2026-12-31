using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Game;
using UnityEngine;
using UnityEngine.Rendering;
using LightLayers = UnityEngine.Rendering.HighDefinition.RenderingLayerMask;

namespace Gravelight.Loot
{
    /// <summary>
    /// The ward on the doors of a vault as one sees it: a figure burnt into their wood that glows from within, the light it throws, and the
    /// doors themselves, which swing open once it is broken. It knows no rules: <see cref="RuneVaultGame"/> tells it what happens to it.
    /// Put on when a raid begins, see <see cref="Fit"/>. Its parts and the places on it are those of <see cref="WardFigure"/>.
    /// </summary>
    public sealed class WardRig : MonoBehaviour
    {
        /// <summary>What the names of its marks on the doors begin with.</summary>
        public const string MarkName = "WardMark";

        private static readonly int GlowId = Shader.PropertyToID("_EmissiveColor");
        // How finely the doors are measured, and how large the pieces are that the figure is laid on them in, metres.
        private const float Fine = 0.004f, Piece = 0.008f;
        // Things thinner than two of these, like the rings of the handles, stand before the figure; it is laid so far over the wood, metres.
        private const int ThinCells = 2;
        private const float OverWood = 0.0015f;
        // Its pictures go so far beyond its lines, metres. A ring ends where a hole in the doors is so many cells off, at the frame about it.
        private const float Beyond = 0.014f;
        private const int FrameCells = 6;
        // What stands out near a rune is looked for so far from its middle, metres.
        private const float AboutRune = 0.05f;
        // Nobody is at it: how brightly it glows, how much that swells and sinks, and how fast, radians a second.
        private const float AtRest = 0.42f, Breathes = 0.3f, BreathBeat = 1.1f;
        // How fast a part brightens, a second, and how fast it fades, for each second: one that is whole, and one that is broken.
        private const float Brightens = 16f, Fades = 4.2f, GoesOut = 5.5f;
        // How brightly a ring breaks and all of it flares; and how much it wavers.
        private const float Breaks = 1.8f, Flares = 2.4f, Wavers = 0.14f, WaverBeat = 5f;
        // How much whiter a part gets as it shines brighter than it does when it is lit.
        private const float WhiteFrom = 0.8f, White = 0.22f;
        // Its light: how far before the wood it is when all of it glows alike, and when one rune outshines the rest, metres; how far that
        // reaches, and from how far off it is seen. A ring is worth so many runes in it.
        private const float LightWide = 0.42f, LightNear = 0.15f, LightRange = 3.5f, LightSeen = 22f, RingWorth = 2f, Faintest = 0.004f;
        // The hand that is held against it has a light to itself, for the other one would burn it out: so far behind the wood, metres.
        private const float HandLightBehind = 0.12f;
        // The flash that throws the player back: how wide, metres, its light, candela, and how long it lasts, seconds.
        private const float FlashWide = 1.5f, FlashCandela = 110f, FlashStays = 0.42f;
        // Smoke from what breaks: how many puffs, how wide, metres, how long each stays, seconds, and how much it hides.
        private const int Puffs = 9;
        private const float PuffWide = 0.17f, PuffStays = 1.3f, PuffCover = 0.24f;
        // How long the doors take to swing open, seconds.
        private const float OpenTakes = 2.3f;

        private static sbyte[] _partOf;   // of each piece the part that it shows, or -1: the same for every vault

        private readonly List<(Renderer mark, int part)> _marks = new List<(Renderer, int)>();
        private readonly List<Mesh> _made = new List<Mesh>();
        private readonly float[] _level = new float[WardFigure.Parts], _goal = new float[WardFigure.Parts];
        private readonly bool[] _out = new bool[WardFigure.Parts];
        private LootConfig _config;
        private TouchField _front;
        private Transform[] _leaves;
        private Quaternion[] _shut, _open;
        private Light _light, _onHand;
        private MaterialPropertyBlock _shows;
        private float _swung;
        private bool _swings;

        /// <summary>The candle that stands before the vault, or null.</summary>
        public Transform Candle { get; private set; }
        /// <summary>Someone is at work on it.</summary>
        public bool Worked { get; internal set; }
        /// <summary>The doors are open.</summary>
        public bool Open { get; private set; }
        /// <summary>How far out most of the wood is, from the vault's own middle, metres.</summary>
        public float Wood { get; private set; }
        /// <summary>How far out that is which stands out furthest where the runes are, from the vault's own middle, metres.</summary>
        public float Outmost { get; private set; }

        /// <summary>How brightly a part glows now: 0 = it is a black mark in the wood, 1 = lit.</summary>
        public float Level(int part) => _level[part];

        /// <summary>A part is broken: it does not glow any more.</summary>
        public bool IsOut(int part) => _out[part];

        /// <summary>Puts the ward on a vault's doors. Null when it has no doors, or the game no picture of a ward.</summary>
        /// <param name="visual">What the doors are under; their front is +Z.</param>
        public static WardRig Fit(Transform visual, LootConfig config, Transform candle)
        {
            if (visual.TryGetComponent(out WardRig before)) return before;
            var leaves = new List<Transform>(LootInteractable.Leaves(visual));
            if (config.WardMark == null || leaves.Count == 0) return null;
            var rig = visual.gameObject.AddComponent<WardRig>();
            (rig._config, rig.Candle, rig._leaves) = (config, candle, leaves.ToArray());
            rig._shut = System.Array.ConvertAll(rig._leaves, l => l.localRotation);
            rig.Measure();
            rig.Mark();
            LootInteractable.SwingLeaves(visual);   // where they are when they are open is found by opening them
            rig._open = System.Array.ConvertAll(rig._leaves, l => l.localRotation);
            rig.Swing(0f);
            rig._light = FireHolder.Shine("WardLight", visual, Vector3.zero, 0f, LightRange, config.WardColor, FireHolder.Everything, LightSeen);
            rig._onHand = FireHolder.Shine("WardLightOnHand", visual, Vector3.zero, 0f, LightRange, config.WardColor, LightLayers.RenderingLayer4, LightSeen);
            for (int part = 0; part < WardFigure.Parts; part++) rig._level[part] = AtRest;
            rig.Show();
            return rig;
        }

        /// <summary>A place on it, in the world: to the right of its middle, up from there, and out from the vault's own middle, metres.</summary>
        public Vector3 World(Vector3 place) => _front.World(new Vector3(-place.x, place.y, place.z));   // who stands before it has +X on the left

        /// <summary>Where one touches the wood there, see <see cref="World"/>.</summary>
        public Vector3 On(Vector2 at) => new Vector3(at.x, at.y, _front.Out(new Vector2(-at.x, at.y)) + OverWood);

        // ------------------------------------------------------------------ the figure on the doors

        private readonly List<int> _leafOf = new List<int>();   // of each shape that was measured, which leaf it is of

        private void Measure()
        {
            const float Reach = WardFigure.Reach;
            var shapes = new List<MeshFilter>();
            for (int leaf = 0; leaf < _leaves.Length; leaf++)
                foreach (MeshFilter shape in _leaves[leaf].GetComponentsInChildren<MeshFilter>())
                {
                    if (shape.sharedMesh == null) continue;
                    shapes.Add(shape);
                    _leafOf.Add(leaf);
                }
            var frame = new Pose(transform.TransformPoint(Vector3.up * _config.WardHeight), transform.rotation);
            _front = TouchField.Measure(frame, shapes, new Rect(-Reach, -Reach, 2f * Reach, 2f * Reach));
        }

        private void Mark()
        {
            const float Reach = WardFigure.Reach;
            int cells = Mathf.RoundToInt(2f * Reach / Fine), pieces = cells / Mathf.RoundToInt(Piece / Fine), each = cells / pieces;
            float[] raw = new float[cells * cells], wood = new float[cells * cells];   // how far out it is, and whether there is any
            for (int y = 0; y < cells; y++)
                for (int x = 0; x < cells; x++)
                {
                    var at = new Vector2(-Reach + (x + 0.5f) * Fine, -Reach + (y + 0.5f) * Fine);
                    (raw[y * cells + x], wood[y * cells + x]) = (_front.Out(at), _front.Whose(at) >= 0 ? 1f : 0f);
                }
            var sorted = (float[])raw.Clone();
            System.Array.Sort(sorted);
            Wood = sorted[sorted.Length / 2];
            Outmost = Wood;
            for (int rune = 0; rune < WardFigure.Runes; rune++)
                for (float a = 0f; a < 2f * Mathf.PI; a += 0.26f) Outmost = Mathf.Max(Outmost, On(WardFigure.RuneAt(rune) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * AboutRune).z);
            // Without what is thin; and then so much wider that a piece which lies half on a ledge is laid over the ledge, not through it.
            float[] laid = Spread(Spread(raw, cells, ThinCells, false), cells, ThinCells + each, true), about = Spread(wood, cells, FrameCells, false);

            _partOf ??= Parts(pieces);
            var drawn = new Dictionary<int, Sheet>();
            for (int y = 0; y < pieces; y++)
                for (int x = 0; x < pieces; x++)
                {
                    int part = _partOf[y * pieces + x];
                    if (part < 0 || HasHole(part < WardFigure.FirstRune ? about : wood, cells, x * each, y * each, each)) continue;
                    var middle = new Vector2(-Reach + (x + 0.5f) * Piece, -Reach + (y + 0.5f) * Piece);
                    int leaf = _leafOf[_front.Whose(middle)];
                    if (!drawn.TryGetValue(part * _leaves.Length + leaf, out Sheet sheet)) drawn[part * _leaves.Length + leaf] = sheet = new Sheet();
                    int a = Corner(sheet, x, y), b = Corner(sheet, x + 1, y), c = Corner(sheet, x, y + 1), d = Corner(sheet, x + 1, y + 1);
                    sheet.Corners.AddRange(new[] { a, b, c, b, d, c });
                }
            foreach (KeyValuePair<int, Sheet> one in drawn) Lay(one.Value, one.Key / _leaves.Length, _leaves[one.Key % _leaves.Length]);

            int Corner(Sheet sheet, int x, int y)
            {
                int own = y * (pieces + 1) + x;
                if (sheet.Known.TryGetValue(own, out int known)) return known;
                float out_ = float.NegativeInfinity;
                for (int dy = -1; dy <= 0; dy++)
                    for (int dx = -1; dx <= 0; dx++)
                        out_ = Mathf.Max(out_, laid[Mathf.Clamp(y * each + dy, 0, cells - 1) * cells + Mathf.Clamp(x * each + dx, 0, cells - 1)]);
                var at = new Vector3(-Reach + x * Piece, -Reach + y * Piece, out_ + OverWood);
                sheet.Points.Add(at);
                sheet.Picture.Add(new Vector2(0.5f - at.x, 0.5f + at.y));
                return sheet.Known[own] = sheet.Points.Count - 1;
            }
        }

        // What of the figure is drawn on one leaf.
        private sealed class Sheet
        {
            internal readonly List<Vector3> Points = new List<Vector3>();
            internal readonly List<Vector2> Picture = new List<Vector2>();
            internal readonly List<int> Corners = new List<int>();
            internal readonly Dictionary<int, int> Known = new Dictionary<int, int>();
        }

        private static sbyte[] Parts(int pieces)
        {
            var parts = new sbyte[pieces * pieces];
            for (int y = 0; y < pieces; y++)
                for (int x = 0; x < pieces; x++)
                {
                    int part = WardFigure.Nearest(new Vector2(WardFigure.Reach - (x + 0.5f) * Piece, -WardFigure.Reach + (y + 0.5f) * Piece), out float away);
                    parts[y * pieces + x] = (sbyte)(away < Beyond + Piece * 0.71f ? part : -1);
                }
            return parts;
        }

        private static bool HasHole(float[] wood, int cells, int x, int y, int each)
        {
            for (int dy = 0; dy < each; dy++)
                for (int dx = 0; dx < each; dx++)
                    if (wood[(y + dy) * cells + x + dx] <= 0f) return true;
            return false;
        }

        // For each cell the furthest out, or the deepest, of those so many cells about it.
        private static float[] Spread(float[] from, int wide, int far, bool most)
        {
            float Better(float a, float b) => most ? Mathf.Max(a, b) : Mathf.Min(a, b);
            var across = new float[from.Length];
            for (int y = 0; y < wide; y++)
                for (int x = 0; x < wide; x++)
                {
                    float best = from[y * wide + x];
                    for (int i = Mathf.Max(0, x - far); i <= Mathf.Min(wide - 1, x + far); i++) best = Better(best, from[y * wide + i]);
                    across[y * wide + x] = best;
                }
            var both = new float[from.Length];
            for (int y = 0; y < wide; y++)
                for (int x = 0; x < wide; x++)
                {
                    float best = across[y * wide + x];
                    for (int i = Mathf.Max(0, y - far); i <= Mathf.Min(wide - 1, y + far); i++) best = Better(best, across[i * wide + x]);
                    both[y * wide + x] = best;
                }
            return both;
        }

        // It hangs on its leaf, and swings with it.
        private void Lay(Sheet sheet, int part, Transform leaf)
        {
            var mesh = new Mesh { name = MarkName };
            mesh.SetVertices(sheet.Points);
            mesh.SetUVs(0, sheet.Picture);
            var facing = new Vector3[sheet.Points.Count];
            var tangent = new Vector4[facing.Length];
            for (int i = 0; i < facing.Length; i++) (facing[i], tangent[i]) = (Vector3.forward, new Vector4(-1f, 0f, 0f, -1f));   // its picture runs to the right of who sees it
            mesh.SetNormals(facing);
            mesh.SetTangents(tangent);
            mesh.SetTriangles(sheet.Corners, 0);
            _made.Add(mesh);
            var mark = new GameObject($"{MarkName}_{part}");
            mark.transform.SetParent(leaf, false);
            mark.transform.SetPositionAndRotation(_front.Frame.position, _front.Frame.rotation);
            Vector3 large = leaf.lossyScale;
            mark.transform.localScale = new Vector3(1f / large.x, 1f / large.y, 1f / large.z);
            mark.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shown = mark.AddComponent<MeshRenderer>();
            shown.sharedMaterial = _config.WardMark;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.lightProbeUsage = LightProbeUsage.Off;
            shown.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _marks.Add((shown, part));
        }

        // ------------------------------------------------------------------ what happens to it

        /// <summary>How brightly a part is to glow while someone is at work on it.</summary>
        internal void Glow(int part, float level) => _goal[part] = level;

        /// <summary>A part lights up at once, and fades from there to what <see cref="Glow"/> says.</summary>
        internal void Strike(int part, float level) => _level[part] = Mathf.Max(_level[part], level);

        /// <summary>A ring breaks: it flares once more and goes out. The black mark of it stays in the wood.</summary>
        internal void Break(int ring)
        {
            (_out[ring], _level[ring]) = (true, Breaks);
            float turn = Random.value;
            for (int i = 0; i < Puffs; i++) Smoke(WardFigure.RimAt(ring, turn + (i + 0.5f * Random.value) / Puffs));
        }

        /// <summary>All that is left of it goes out.</summary>
        internal void BurnOut()
        {
            for (int part = 0; part < WardFigure.Parts; part++)
            {
                if (_out[part]) continue;
                (_out[part], _level[part]) = (true, Breaks);
                if (part >= WardFigure.FirstRune) Smoke(WardFigure.RuneAt(part - WardFigure.FirstRune));
            }
        }

        private void Smoke(Vector2 at)
        {
            Vector3 place = World(On(at) + Vector3.forward * 0.02f);
            SmokePuff.Blow(place, Vector3.up * Random.Range(0.12f, 0.3f) + transform.forward * Random.Range(0.05f, 0.16f), PuffWide * Random.Range(0.7f, 1.3f), PuffStays * Random.Range(0.6f, 1f), PuffCover * Random.Range(0.6f, 1f));
        }

        /// <summary>It flares up against who touched it wrongly.</summary>
        internal void Flare()
        {
            for (int part = 0; part < WardFigure.Parts; part++)
                if (!_out[part]) _level[part] = Flares;
            Vector3 middle = World(new Vector3(0f, 0f, Outmost + 0.1f));
            SpellGlow.Flash(middle, _config.WardColor, FlashWide, FlashStays, transform.forward);
            SpellGlow.Gleam(middle + transform.forward * 0.3f, _config.WardColor, FlashCandela, FlashStays);
        }

        /// <summary>The doors begin to swing open.</summary>
        internal void SwingOpen() => _swings = true;

        /// <summary>It is broken and the doors are open, and have been for a while.</summary>
        public void Settle()
        {
            Worked = false;
            for (int part = 0; part < WardFigure.Parts; part++)
            {
                _level[part] = _out[part] ? _level[part] : 0f;
                _out[part] = true;
            }
            _swings = false;
            Swing(1f);
            Show();
        }

        /// <summary>Nobody is at work on it any more: it is whole again, and glows as it did.</summary>
        internal void Rest()
        {
            Worked = false;
            for (int part = 0; part < WardFigure.Parts; part++) _out[part] = false;
        }

        private void Swing(float share)
        {
            Open = share >= 1f;
            for (int leaf = 0; leaf < _leaves.Length; leaf++) _leaves[leaf].localRotation = Quaternion.Slerp(_shut[leaf], _open[leaf], share);
        }

        private void Update()
        {
            float dt = Time.deltaTime, beat = Time.time * BreathBeat;
            for (int part = 0; part < WardFigure.Parts; part++)
            {
                float goal = _out[part] ? 0f : Worked ? _goal[part] : AtRest * (1f + Breathes * Mathf.Sin(beat - part * 0.55f));
                _level[part] = goal > _level[part] ? Mathf.MoveTowards(_level[part], goal, Brightens * dt) : Mathf.Lerp(goal, _level[part], Mathf.Exp(-(_out[part] ? GoesOut : Fades) * dt));
            }
            if (_swings && !Open)
            {
                _swung += dt / OpenTakes;
                Swing(Mathf.SmoothStep(0f, 1f, _swung));
            }
            Show();
        }

        // The glow of each part, and the light of all of them: it is where they are brightest.
        private void Show()
        {
            _shows ??= new MaterialPropertyBlock();
            Color own = _config.WardColor;
            foreach ((Renderer mark, int part) in _marks)
            {
                float level = _level[part] * (1f + Wavers * 2f * (Mathf.PerlinNoise(Time.time * WaverBeat, part * 7.3f) - 0.5f));
                _shows.SetColor(GlowId, Color.Lerp(own, Color.white, Mathf.Clamp01(level - WhiteFrom) * White) * (_config.WardGlow * level));
                mark.SetPropertyBlock(_shows);
            }
            float all = 0f, weights = 1e-4f, most = 0f;
            Vector2 at = Vector2.zero;
            for (int part = 0; part < WardFigure.Parts; part++)
            {
                bool ring = part < WardFigure.FirstRune;
                float level = _level[part], weight = level * level;
                all += ring ? level * RingWorth : level;
                weights += weight;
                if (ring) continue;
                at += WardFigure.RuneAt(part - WardFigure.FirstRune) * weight;
                most = Mathf.Max(most, weight);
            }
            at /= weights;
            _light.enabled = _onHand.enabled = all > Faintest;
            _light.intensity = _onHand.intensity = _config.WardCandela * all;
            _light.transform.position = World(new Vector3(at.x, at.y, Wood + Mathf.Lerp(LightWide, LightNear, most / weights)));
            _onHand.transform.position = World(new Vector3(at.x, at.y, Wood - HandLightBehind));
            if (Open && all <= Faintest) enabled = false;   // nothing happens to it any more
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in _made) Destroy(mesh);
        }
    }
}
