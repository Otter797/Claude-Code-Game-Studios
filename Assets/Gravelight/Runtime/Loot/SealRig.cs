using System;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Game;
using UnityEngine;
using UnityEngine.Rendering;
using LightLayers = UnityEngine.Rendering.HighDefinition.RenderingLayerMask;
using Random = UnityEngine.Random;

namespace Gravelight.Loot
{
    /// <summary>
    /// The alchemist's table as one sees it: a seal that glows on its wood, an iron dish in the middle of that in which the stuffs are mixed, and
    /// five jars that stand in a bow before it. Round the dish there are three circles in the seal: in each of them the sign of what was poured
    /// lights up. It knows no rules: <see cref="SequenceGame"/> tells it what is poured and what comes of it. All of it is put on the table when a
    /// raid begins, see <see cref="Fit"/>. What is said here of places on it is in the frame of who stands before it, with 0 on the wood in the
    /// middle of the seal: X to their right, Y up, Z away from them.
    /// </summary>
    public sealed class SealRig : MonoBehaviour
    {
        /// <summary>How many jars there are, from the left, and how many stuffs go into a mixture.</summary>
        public const int Jars = 5, Places = 3;
        /// <summary>A jar: how high it is, how high the fist is that holds it, and half its thickness there, metres.</summary>
        public const float JarHigh = 0.1228f, Waist = 0.054f, Thick = 0.0277f;
        /// <summary>How high the floor of the dish is over its foot, and how far out its edge is, metres.</summary>
        public const float DishFloor = 0.0102f, DishWide = 0.0707f;
        /// <summary>The picture of the seal: how far it reaches to each side of its middle, metres; and, as shares of that, how far out the three circles for the signs are and how large.</summary>
        public const float PictureHalf = 0.288f, PlaceFar = 0.66f, PlaceWide = 0.14f;
        /// <summary>The signs' picture: how many are beside each other in it and how many over each other, and how much larger than a sign its field is.</summary>
        public const int SignColumns = 4, SignRows = 2;
        public const float SignField = 1.25f;

        // The jars stand so far from the middle, metres, and so far from each other, degrees; and half the width of a jar's foot, metres.
        private const float BowFar = 0.325f, BowStep = 29f, FootWide = 0.0355f;
        // To find the table's edge: how far it is looked for, in what steps, how wide a gap between two boards may be, and how much lower than the rest wood is that still belongs to the top, metres.
        private const float EdgeMost = 0.9f, EdgeStep = 0.005f, Gap = 0.025f, Uneven = 0.006f;
        // How far apart the three heaps in the dish are from its middle, and how far over the dish's floor the lip of a jar is when it pours, metres.
        private const float HeapFar = 0.019f, LipOver = 0.052f, LipWide = 0.033f;
        // Half the width of a sign, metres; the seal lies so far over the highest board, and shines that much over what is burnt into the wood.
        private const float SignWide = 0.027f, Over = 0.0012f, Shines = 0.0007f, DishEdge = 0.045f;
        // How brightly the lines glow while nobody is at it, how much that swells and sinks and how fast, radians a second; and how much more just after something was poured.
        private const float AtRest = 0.8f, Breathes = 0.16f, BreathBeat = 1.1f, Drinks = 1.1f;
        // The signs: how fast they light up and go out, for each second; how brightly the sign on a jar gleams.
        private const float Lights = 7f, JarGleams = 1.5f, SignGlows = 1.5f;
        // The seal's own light: candela, how high over the dish, and how far it reaches, metres.
        private const float LightCandela = 0.34f, LightHigh = 0.17f, LightRange = 1.8f, LightSeen = 16f;
        // What is left of that on the gold: candela, and from when to when it comes up, seconds after the seal broke.
        private const float ShineCandela = 0.34f, ShinesFrom = 0.45f, ShinesTo = 1.3f;
        // It breaks: how brightly it flares, after how long, seconds, and how fast that dies away, for each second; the flame out of the dish: how high, metres, how wide, as a share of its picture, and how long it burns, seconds.
        private const float Flares = 5f, FlareTakes = 0.09f, FlareDies = 2.3f, FlameHigh = 0.4f, FlameWide = 0.6f, FlameFor = 0.75f, FlareCandela = 26f;
        // The fume of a wrong mixture: how many puffs, and how much brighter than its colour.
        private const int Fumes = 14;
        private const float FumeBright = 2.3f;
        // The gold of the puzzle box, which this is, is a dark one, for a candle right beside it. Here that is farther off.
        private static readonly Color Gold = new Color(0.76f, 0.61f, 0.2f);
        private static readonly int GlowId = Shader.PropertyToID("_EmissiveColor"), ColorId = Shader.PropertyToID("_UnlitColor"), GoldId = Shader.PropertyToID("_BaseColor");

        // What it is like that runs out of each jar.
        private static readonly GrainPour.Kind[] Grains =
        {
            new GrainPour.Kind { Large = 0.0013f, Long = 1f, Flat = 1f, PerSecond = 480f }, new GrainPour.Kind { Large = 0.0021f, Long = 1f, Flat = 1.3f, PerSecond = 220f },
            new GrainPour.Kind { Large = 0.0021f, Long = 3.2f, Flat = 1f, PerSecond = 300f }, new GrainPour.Kind { Large = 0.0011f, Long = 1f, Flat = 1f, PerSecond = 520f },
            new GrainPour.Kind { Large = 0.0029f, Long = 1f, Flat = 7f, PerSecond = 230f },
        };

        private readonly Transform[] _jars = new Transform[Jars];
        private readonly Renderer[] _glazes = new Renderer[Jars], _stuffs = new Renderer[Jars];
        private readonly Vector3[] _homes = new Vector3[Jars];
        private readonly Quaternion[] _faces = new Quaternion[Jars];
        private readonly float[] _means = new float[Jars], _level = new float[Places];
        private readonly MeshRenderer[] _signs = new MeshRenderer[Places];
        private readonly Mesh[] _signShapes = new Mesh[Jars];
        private readonly Transform[] _heaps = new Transform[Places];
        private readonly int[] _taken = { -1, -1, -1 };
        private readonly List<Mesh> _made = new List<Mesh>();
        private LootConfig _config;
        private Transform _frame, _dish;
        private GameObject _gold;
        private MeshRenderer _lines;
        private Color _glow, _color;
        private Light _light;
        private GrainPour _grains;
        private Flipbook _flame;
        private MaterialPropertyBlock _shows;
        private float _lit = AtRest, _pulse, _since, _floor;
        private bool _spoilt;

        /// <summary>Someone is at work on it.</summary>
        public bool Worked { get; internal set; }
        /// <summary>The seal has burnt out: only its lines are left, black in the wood.</summary>
        public bool Broken { get; private set; }
        /// <summary>There is gold in the dish.</summary>
        public bool HasGold => _gold != null && _gold.activeSelf;
        /// <summary>The middle of the seal on the wood, turned like who stands before it.</summary>
        public Transform Frame => _frame;
        /// <summary>The dish, standing on its foot.</summary>
        public Transform Dish => _dish;
        /// <summary>A candle that stands about there, or null.</summary>
        public Transform Candle { get; private set; }
        /// <summary>How brightly the lines of the seal glow: about 1 while someone is at it.</summary>
        public float Lit => _lines.enabled ? _lit : 0f;
        /// <summary>How many grains are falling into the dish now.</summary>
        public int Falling => _grains.Falling;
        /// <summary>A jar, standing on its foot or in a hand.</summary>
        public Transform JarOf(int jar) => _jars[jar];
        /// <summary>Where the foot of a jar belongs: in its frame.</summary>
        public Vector3 HomeOf(int jar) => _homes[jar];
        /// <summary>The stuff whose sign is lit in one of the three circles, or -1. The first is the near one on the left, the second the far one.</summary>
        public int SignIn(int place) => _taken[place];
        /// <summary>The heap in the dish that was poured there as the first, the second or the third. Null when nothing was.</summary>
        public Transform HeapOf(int place) => _heaps[place];
        /// <summary>The middle of one of the three circles: in its frame.</summary>
        public static Vector3 PlaceOf(int place) => Quaternion.AngleAxis(120f * (place - 1), Vector3.up) * Vector3.forward * (PlaceFar * PictureHalf);

        /// <summary>Lays the seal on the table under <paramref name="visual"/> and sets what belongs to it on that. Returns null when there is no such table, or not all of what it takes.</summary>
        public static SealRig Fit(Transform visual, LootConfig config, Transform candle)
        {
            if (visual.TryGetComponent(out SealRig before)) return before;
            Transform table = visual.Find(LootBuilder.TableName), card = visual.Find("Sigil");
            GameObject[] jars = config.SealJarModels;
            if (table == null || card == null || jars == null || jars.Length != Jars || Array.Exists(jars, j => j == null)) return null;
            if (config.SealDishModel == null || config.SealSigil == null || config.SealBurnt == null || config.SealSigns == null) return null;
            var rig = visual.gameObject.AddComponent<SealRig>();
            (rig._config, rig.Candle, rig._shows) = (config, candle, new MaterialPropertyBlock());
            rig._frame = new GameObject("SealFrame").transform;
            rig._frame.SetParent(visual, false);
            rig._frame.SetPositionAndRotation(card.position, Quaternion.LookRotation(-visual.forward, Vector3.up));   // who breaks it stands before its front
            card.gameObject.SetActive(false);   // the map's own, plain one
            uint lit = table.GetComponentInChildren<Renderer>().renderingLayerMask;
            using (var wood = new ModelSurface(table.gameObject)) rig.SetOut(wood, lit);
            rig.Show(0f);
            return rig;
        }

        private void SetOut(ModelSurface wood, uint lit)
        {
            // How high the wood is there; and under a thing that stands there: as high as the highest board that it touches.
            float High(Vector3 at) => wood.Meets(_frame.TransformPoint(at + Vector3.up * 0.4f), -_frame.up, 1f, out RaycastHit hit) ? _frame.InverseTransformPoint(hit.point).y : float.NegativeInfinity;
            float On(Vector3 at, float wide)
            {
                float highest = High(at);
                for (int ring = 1; ring < 4; ring++)
                    for (int k = 0; k < 12; k++) highest = Mathf.Max(highest, High(at + Quaternion.AngleAxis(30f * k, Vector3.up) * Vector3.forward * (wide * ring / 3f)));
                return float.IsNegativeInfinity(highest) ? 0f : highest;
            }
            _frame.position += _frame.up * On(Vector3.zero, PictureHalf * 0.94f);
            // The jars stand near the edge, so that one leans over the seal and not over half a table.
            float edge = EdgeMost;
            for (int k = -1; k <= 1; k++)
            {
                float reaches = 0f;
                for (float far = 0f; far < EdgeMost && far < reaches + Gap; far += EdgeStep)
                    if (High(new Vector3(k * BowFar * 0.5f, 0f, -far)) > -Uneven) reaches = far;
                edge = Mathf.Min(edge, reaches);
            }
            _frame.position -= _frame.forward * (edge - _config.SealFromEdge - FootWide - BowFar);
            _frame.position += _frame.up * On(Vector3.zero, PictureHalf * 0.94f);
            _lines = Lay("SealBurnt", Ring(DishEdge, PictureHalf), Vector3.up * Over, _config.SealBurnt);
            _lines = Lay("SealLines", _lines.GetComponent<MeshFilter>().sharedMesh, Vector3.up * (Over + Shines), _config.SealSigil);
            (_glow, _color) = (_config.SealSigil.GetColor(GlowId), _config.SealSigil.GetColor(ColorId));
            for (int i = 0; i < Jars; i++) _signShapes[i] = Sign(i);
            for (int k = 0; k < Places; k++)
            {
                _signs[k] = Lay("SealSign" + (k + 1), _signShapes[0], PlaceOf(k) + Vector3.up * (Over + 2f * Shines), _config.SealSigns);
                _signs[k].enabled = false;
            }

            _dish = PutOn(_config.SealDishModel, lit);
            _dish.localPosition = Vector3.up * On(Vector3.zero, 0.033f);
            _floor = _dish.localPosition.y + DishFloor;
            for (int i = 0; i < Jars; i++)
            {
                _jars[i] = PutOn(_config.SealJarModels[i], lit);
                (_glazes[i], _stuffs[i]) = (_jars[i].Find("Jar").GetComponent<Renderer>(), _jars[i].Find("Stuff").GetComponent<Renderer>());
                _jars[i].Find("Heap").gameObject.SetActive(false);
                Vector3 home = Quaternion.AngleAxis(BowStep * (i - (Jars - 1) * 0.5f), Vector3.down) * Vector3.back * BowFar;
                home.y = On(home, FootWide);
                _homes[i] = home;
                Vector3 seen = home - _config.SealEyes;
                _faces[i] = Quaternion.LookRotation(new Vector3(seen.x, 0f, seen.z));   // its sign to who stands before it
                Stand(i);
            }
            if (_config.PuzzleGoldModel != null)
            {
                _gold = PutOn(_config.PuzzleGoldModel, lit).gameObject;
                _gold.transform.localPosition = Vector3.up * (_floor - ModelFit.LocalBounds(_gold.transform, _gold).min.y + 0.0006f);
                _shows.SetColor(GoldId, Gold);
                foreach (Renderer r in _gold.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(_shows);
                _shows.Clear();
                _gold.SetActive(false);
            }
            _grains = GrainPour.Under(_frame, lit);
            _light = FireHolder.Shine("SealLight", _frame, Vector3.up * LightHigh, 0f, LightRange, _config.SealLight, FireHolder.Everything | LightLayers.RenderingLayer4, LightSeen);   // on the hand over it too
        }

        private Transform PutOn(GameObject model, uint lit)
        {
            Transform thing = Instantiate(model, _frame, false).transform;
            thing.name = model.name;
            foreach (Renderer r in thing.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask = lit;
            return thing;
        }

        private MeshRenderer Lay(string called, Mesh sheet, Vector3 at, Material of)
        {
            var go = new GameObject(called);
            go.transform.SetParent(_frame, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = sheet;
            var shown = go.AddComponent<MeshRenderer>();
            shown.sharedMaterial = of;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.lightProbeUsage = LightProbeUsage.Off;
            shown.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return shown;
        }

        // A flat ring that shows the picture of the seal; the hole in it is under the dish.
        private Mesh Ring(float inner, float outer)
        {
            const int around = 64;
            outer /= Mathf.Cos(Mathf.PI / around);   // no line of the picture is cut off between two corners
            var points = new List<Vector3>();
            var corners = new List<int>();
            for (int i = 0; i <= around; i++)
            {
                Vector3 way = Quaternion.AngleAxis(360f * i / around, Vector3.up) * Vector3.forward;
                points.Add(way * inner);
                points.Add(way * outer);
                if (i > 0) corners.AddRange(new[] { 2 * i - 2, 2 * i - 1, 2 * i + 1, 2 * i - 2, 2 * i + 1, 2 * i });
            }
            return Flat("SealSheet", points, p => new Vector2(p.x, p.z) / (2f * PictureHalf) + Vector2.one * 0.5f, corners);
        }

        private Mesh Sign(int stuff)
        {
            float half = SignWide * SignField;
            var points = new List<Vector3> { new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half), new Vector3(half, 0f, half), new Vector3(half, 0f, -half) };
            var field = new Vector2(stuff % SignColumns, stuff / SignColumns);
            return Flat("SealSign", points, p => (field + new Vector2(p.x, p.z) / (2f * half) + Vector2.one * 0.5f) / new Vector2(SignColumns, SignRows), new List<int> { 0, 1, 2, 0, 2, 3 });
        }

        private Mesh Flat(string called, List<Vector3> points, Func<Vector3, Vector2> picture, List<int> corners)
        {
            var mesh = new Mesh { name = called };
            mesh.SetVertices(points);
            mesh.SetUVs(0, points.ConvertAll(p => picture(p)));
            mesh.SetNormals(points.ConvertAll(_ => Vector3.up));
            mesh.SetTriangles(corners, 0);
            _made.Add(mesh);
            return mesh;
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in _made) Destroy(mesh);
        }

        // ------------------------------------------------------------------ the jars

        /// <summary>A jar stands where it belongs.</summary>
        internal void Stand(int jar) => _jars[jar].SetLocalPositionAndRotation(_homes[jar], _faces[jar]);

        /// <summary>A jar is in a hand.</summary>
        /// <param name="fist">Where the fist is round it, in its frame.</param>
        /// <param name="tipped">How far it is tipped over to the left, degrees.</param>
        internal void Hold(int jar, Vector3 fist, float tipped)
        {
            Quaternion turned = Tipped(tipped);
            _jars[jar].SetLocalPositionAndRotation(fist - turned * (Vector3.up * Waist), turned * _faces[jar]);
        }

        internal static Quaternion Tipped(float degrees) => Quaternion.AngleAxis(degrees, Vector3.forward);

        // Where it runs out of a jar that is tipped so far: from the fist that holds it to the lowest place of its lip.
        private static Vector3 Lip(float tipped)
        {
            Vector3 up = Tipped(tipped) * Vector3.up, down = Vector3.ProjectOnPlane(Vector3.down, up);
            return up * (JarHigh - Waist) + (down.sqrMagnitude > 1e-6f ? down.normalized * LipWide : Vector3.zero);
        }

        // Where a stuff lies in the dish that is poured as the first, the second or the third: beside each other, like their signs in the seal.
        private Vector3 HeapAt(int place) => PlaceOf(place).normalized * HeapFar + Vector3.up * _floor;

        /// <summary>Where the fist is that pours a jar out over the dish, tipped so far: in its frame.</summary>
        internal Vector3 Pouring(int place, float tipped) => HeapAt(place) + Vector3.up * LipOver - Lip(tipped);

        /// <summary>It runs out of a jar into the dish, for as long as this is asked for.</summary>
        internal void Run(int jar, int place, Vector3 fist, float tipped)
        {
            Vector3 lip = fist + Lip(tipped), up = Tipped(tipped) * Vector3.up;
            _grains.Begin(_stuffs[jar].sharedMaterial, Grains[jar]);
            _grains.Leave(_frame.TransformPoint(lip), _frame.forward * 0.009f, _frame.TransformVector(new Vector3(up.x, 0f, up.z) * 0.12f), _frame.TransformPoint(HeapAt(place) + Vector3.up * 0.006f).y);
        }

        /// <summary>So much of a stuff lies in the dish by now, 0 to 1.</summary>
        internal void Heap(int jar, int place, float share)
        {
            if (_heaps[place] == null)
            {
                _heaps[place] = Instantiate(_jars[jar].Find("Heap"), _frame, false);
                _heaps[place].name = "Heap" + (place + 1);
                _heaps[place].SetLocalPositionAndRotation(HeapAt(place) + Vector3.up * (0.0012f * place), Quaternion.AngleAxis(137f * place + 40f, Vector3.up));
                _heaps[place].gameObject.SetActive(true);
            }
            float wide = Mathf.Lerp(0.35f, 1f, Mathf.Sqrt(share));
            _heaps[place].localScale = new Vector3(wide, Mathf.Max(0.02f, share), wide);
        }

        /// <summary>How much the sign on a jar gleams: the one that a click would take.</summary>
        internal void Mean(int jar, float share)
        {
            if (Mathf.Approximately(_means[jar], share)) return;
            _means[jar] = share;
            _glazes[jar].GetPropertyBlock(_shows);
            _shows.SetColor(GlowId, _config.SealColors[jar] * (JarGleams * share));
            _glazes[jar].SetPropertyBlock(_shows);
        }

        // ------------------------------------------------------------------ the seal

        /// <summary>The seal takes in what was poured: its sign lights up in the next of the three circles.</summary>
        internal void Take(int jar, int place)
        {
            (_taken[place], _pulse) = (jar, 1f);
            _signs[place].GetComponent<MeshFilter>().sharedMesh = _signShapes[jar];
            SpellGlow.Gleam(_frame.TransformPoint(PlaceOf(place) + Vector3.up * 0.09f), _config.SealColors[jar], 1.6f, 0.7f, LightRange);
        }

        /// <summary>It was the right mixture: it catches fire, the seal flares up and burns out, and there is gold in the dish.</summary>
        internal void Break()
        {
            (Broken, _since) = (true, 0f);
            Vector3 dish = _frame.TransformPoint(Vector3.up * (_floor + 0.02f));
            SpellGlow.Gleam(dish + _frame.up * 0.2f, _config.SealFire, FlareCandela, 0.9f);
            _flame = FlamePicture.Light(_frame, Vector3.up * _floor, FlamePicture.Kind.Torch, FlameHigh);
            for (int i = 0; i < 4; i++) SmokePuff.Blow(dish + Random.insideUnitSphere * 0.03f, Vector3.up * Random.Range(0.35f, 0.6f) + Random.insideUnitSphere * 0.08f, 0.3f, Random.Range(1.1f, 1.8f), 0.14f);
            Burn(0f);
        }

        /// <summary>It was a wrong one: it boils over in a green fume, and the signs go out.</summary>
        internal void Spoil()
        {
            (_spoilt, _since) = (true, 0f);
            Vector3 dish = _frame.TransformPoint(Vector3.up * (_floor + 0.02f)), eyes = _frame.TransformPoint(_config.SealEyes);
            SpellGlow.Gleam(dish + _frame.up * 0.12f, _config.SealFume, 9f, 0.9f);
            Color fume = Color.Lerp(SmokePuff.Grey, _config.SealFume * FumeBright, 0.8f);
            for (int i = 0; i < Fumes; i++)
            {
                Vector3 way = Vector3.Lerp(_frame.up, (eyes - dish).normalized, Random.Range(0.1f, 0.8f)) * Random.Range(0.3f, 0.95f) + Random.insideUnitSphere * 0.16f;
                SmokePuff.Blow(dish + Random.insideUnitSphere * 0.025f, way, Random.Range(0.22f, 0.45f), Random.Range(1.2f, 2f), 0.5f, fume);
            }
            for (int k = 0; k < Places; k++) _taken[k] = -1;
            Empty();
        }

        /// <summary>There is nothing in the dish any more.</summary>
        internal void Empty()
        {
            for (int k = 0; k < Places; k++)
            {
                if (_heaps[k] != null) Destroy(_heaps[k].gameObject);
                _heaps[k] = null;
            }
        }

        /// <summary>Nobody is at work on it any more. What was in the dish is lost, and the jars stand where they belong.</summary>
        internal void Rest()
        {
            Worked = false;
            Empty();
            for (int i = 0; i < Jars; i++)
            {
                Stand(i);
                Mean(i, 0f);
            }
            for (int k = 0; k < Places; k++) _taken[k] = -1;
        }

        /// <summary>The seal is broken, and has been for a while.</summary>
        internal void Settle()
        {
            Rest();
            (Broken, _since) = (true, 100f);
            if (_gold != null) _gold.SetActive(false);   // it is in their pack now
            Show(0f);
        }

        private void LateUpdate() => Show(Time.deltaTime);

        // The mixture burns for a moment. Under the flame it turns to gold.
        private void Burn(float dt)
        {
            if (_flame == null) return;
            float share = _since / FlameFor;
            if (share >= 1f)
            {
                Destroy(_flame.gameObject);
                _flame = null;
                return;
            }
            float tall = Mathf.Clamp01(share / 0.12f) * Mathf.Pow(1f - share, 0.6f);
            _flame.transform.localScale = new Vector3(FlameWide * (0.5f + 0.5f * tall), tall, 1f);
            if (share < 0.2f || HasGold) return;
            Empty();
            if (_gold != null) _gold.SetActive(Worked);
        }

        private void Show(float dt)
        {
            _since += dt;
            _pulse = Mathf.MoveTowards(_pulse, 0f, dt * 1.6f);
            float beat = Mathf.Sin(Time.time * BreathBeat), level;
            float cools = 0f;
            if (Broken)
            {
                level = _since < FlareTakes ? Mathf.Lerp(1f, Flares, _since / FlareTakes) : Flares * Mathf.Exp(-(_since - FlareTakes) * FlareDies);
                cools = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.45f, _since));
                Burn(dt);
            }
            else
            {
                level = (Worked ? 1f : AtRest) + Breathes * beat + Drinks * _pulse * _pulse;
                if (_spoilt)
                {
                    level *= Mathf.Lerp(0.15f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1.3f, _since))) * (0.8f + 0.4f * Mathf.PerlinNoise(_since * 22f, 3f));
                    _spoilt = _since < 1.4f;
                }
            }
            _lit = level;
            Shine(_lines, Color.Lerp(_glow, _config.SealFire.linear * _glow.maxColorComponent, cools), Color.Lerp(_color, _config.SealFire, cools), level);
            for (int k = 0; k < Places; k++)
            {
                float goal = _taken[k] >= 0 ? 1f + 0.12f * Mathf.Sin(Time.time * 2.3f + k * 2f) : 0f;
                _level[k] = dt > 0f ? Mathf.Lerp(goal, _level[k], Mathf.Exp(-Lights * dt)) : _level[k];
                if (_taken[k] < 0 && _level[k] < 0.02f) _level[k] = 0f;
                Color own = _taken[k] >= 0 ? _config.SealColors[_taken[k]] : _config.SealFume;
                Shine(_signs[k], Color.Lerp(own, _config.SealFire, cools).linear * SignGlows, own, _level[k] * (Broken ? level : 1f + 0.8f * _pulse * _pulse));
            }
            float shines = HasGold ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ShinesFrom, ShinesTo, _since)) : 0f;
            _light.color = Color.Lerp(Color.Lerp(_config.SealLight, _config.SealFire, cools), _config.SealShine, shines);
            _light.intensity = Mathf.Lerp(LightCandela * level, ShineCandela, shines);
            _light.enabled = _light.intensity > 0.004f;
        }

        private void Shine(MeshRenderer shown, Color glow, Color color, float level)
        {
            shown.enabled = level > 0.012f;
            if (!shown.enabled) return;
            _shows.Clear();
            _shows.SetColor(GlowId, glow * level);
            _shows.SetColor(ColorId, color * Mathf.Min(level, 1f));
            shown.SetPropertyBlock(_shows);
        }
    }
}
