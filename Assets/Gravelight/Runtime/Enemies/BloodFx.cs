using System.Collections.Generic;
using Gravelight.Combat;
using Gravelight.Core;
using Gravelight.Game;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Enemies
{
    /// <summary>
    /// Blood where a hit lands: a burst of droplets thrown out of the wound (the hit's own point, so
    /// a head hit bleeds at the head), falling to leave spots on the floor that dry up. The colour
    /// is the enemy's <see cref="Config.BanditConfig.BloodColor"/> (bone dust for a skeleton, which flies in
    /// crumbs). Bigger hits throw more. Pooled shapes, no physics. Starts itself with the game. Main thread only.
    /// <example><code>
    /// BloodFx.Instance.Burst(point, awayFromBody, new Color(0.42f, 0.02f, 0.02f), damage: 24f);
    /// </code></example>
    /// </summary>
    public sealed class BloodFx : MonoBehaviour
    {
        private const int Droplets = 192;
        private const int Spots = 64;
        private const float Gravity = 9.8f;
        private const float DropletLife = 0.9f;
        private const float SpotLife = 14f;
        // How thick a drop is, metres, and one of the fine spray that goes with each; the faster it flies the longer it is drawn out, up to so many times.
        private const float DropFrom = 0.007f, DropTo = 0.017f, SprayFrom = 0.003f, SprayTo = 0.007f, DrawnOut = 0.65f, Longest = 4f;
        // How wide the splash of a drop is, for its thickness; how long that takes, seconds; how long it dries up at the end.
        private const float SplashFrom = 5f, SplashTo = 11f, SplashSeconds = 0.07f, DrySeconds = 4f;
        // Splashes lie over each other, each a hair higher than the last, metres.
        private const float SpotLow = 0.004f, SpotApart = 0.00005f;
        private const float WetShine = 0.88f, DryShine = 0.12f, HalfCovered = 0.5f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int ShineId = Shader.PropertyToID("_Smoothness");
        private static readonly int CutId = Shader.PropertyToID("_AlphaCutoff");

        private sealed class Droplet
        {
            public Transform T;
            public Renderer R;
            public MeshFilter Shown;
            public Vector3 Velocity, Tumble;
            public float Age = DropletLife, Size, Floor;
            public Color Color;
            public bool Dry, Spray;
        }

        private sealed class Spot
        {
            public Transform T;
            public Renderer R;
            public MeshFilter Shown;
            public float Age = SpotLife, Size;
            public Color Color;
            public bool Dry;
        }

        private readonly List<Droplet> _droplets = new List<Droplet>();
        private readonly List<Spot> _spots = new List<Spot>();
        private MaterialPropertyBlock _block;
        private Mesh _drop, _crumb;   // each a metre across, for a drop and a crumb of any size
        private FxLibrary _fx;
        private int _nextDroplet, _nextSpot;

        /// <summary>The one instance, or null before the first scene loads.</summary>
        public static BloodFx Instance { get; private set; }
        /// <summary>How many bursts have been thrown since start (for tests and evidence).</summary>
        public int Bursts { get; private set; }
        /// <summary>Where the last burst came from.</summary>
        public Vector3 LastPoint { get; private set; }
        /// <summary>The colour of the last burst.</summary>
        public Color LastColor { get; private set; }

        /// <summary>Droplets in the air now.</summary>
        public int Flying
        {
            get
            {
                int n = 0;
                foreach (Droplet d in _droplets) if (d.Age < DropletLife) n++;
                return n;
            }
        }

        /// <summary>How many droplets a hit of <paramref name="damage"/> throws: 5 for a scratch, up to 18.</summary>
        public static int CountFor(float damage) => Mathf.Clamp(4 + Mathf.RoundToInt(damage / 3f), 5, 18);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject(nameof(BloodFx));
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<BloodFx>();
        }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _crumb = Crumb();
            _drop = Drop();
            _fx = FxLibrary.Instance != null && FxLibrary.Instance.Splats != null ? FxLibrary.Instance : null;
            for (int i = 0; i < Droplets; i++)
            {
                Renderer r = Shape("Droplet");
                _droplets.Add(new Droplet { T = r.transform, R = r, Shown = r.GetComponent<MeshFilter>() });
            }
            for (int i = 0; i < Spots; i++)
            {
                Renderer r = Shape("Spot");
                if (_fx != null) r.sharedMaterial = _fx.Splats;
                _spots.Add(new Spot { T = r.transform, R = r, Shown = r.GetComponent<MeshFilter>() });
            }
        }

        private Renderer Shape(string name)
        {
            Renderer r = RuntimeLit.Shape(PrimitiveType.Sphere, transform, Vector3.one, Color.white);
            r.name = name;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.enabled = false;
            return r;
        }

        // A drop as its flight draws it out: a round head in front (+Z), a neck, and what trails after it, all a little crooked.
        private static Mesh Drop()
        {
            const int around = 8;
            float[] along = { 0.5f, 0.46f, 0.37f, 0.25f, 0.12f, 0f, -0.12f, -0.23f, -0.32f, -0.42f, -0.5f };
            float[] thick = { 0f, 0.22f, 0.41f, 0.5f, 0.43f, 0.27f, 0.15f, 0.13f, 0.2f, 0.14f, 0f };
            var points = new List<Vector3>();
            var corners = new List<int>();
            for (int ring = 0; ring < along.Length; ring++)
            {
                float z = along[ring], behind = 0.25f - z;
                var middle = new Vector3(Mathf.Sin(behind * 5.5f) * 0.09f, Mathf.Sin(behind * 4f + 0.6f) * 0.07f - 0.04f, z);
                for (int i = 0; i < around; i++)
                {
                    float turn = i * Mathf.PI * 2f / around;
                    points.Add(middle + new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f) * thick[ring]);
                    if (ring == 0) continue;
                    int a = (ring - 1) * around + i, b = (ring - 1) * around + (i + 1) % around, c = a + around, d = b + around;
                    corners.AddRange(new[] { a, c, b, b, c, d });   // faces outwards
                }
            }
            var mesh = new Mesh { name = "Drop", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        // A crumb of bone or earth: an uneven little stone with flat sides.
        private static Mesh Crumb()
        {
            Vector3[] tips =
            {
                new Vector3(0.5f, 0.05f, 0.1f), new Vector3(-0.45f, -0.1f, 0.05f), new Vector3(0.1f, 0.34f, -0.12f),
                new Vector3(-0.08f, -0.3f, 0.02f), new Vector3(0.02f, 0.06f, 0.5f), new Vector3(0.1f, -0.04f, -0.42f),
            };
            int[] sides = { 0, 2, 4, 4, 2, 1, 1, 2, 5, 5, 2, 0, 4, 3, 0, 1, 3, 4, 5, 3, 1, 0, 3, 5 };
            var points = new Vector3[sides.Length];
            var corners = new int[sides.Length];
            for (int i = 0; i < sides.Length; i++)
            {
                points[i] = tips[sides[i]];   // each side has corners of its own, so its edges are sharp
                corners[i] = i;
            }
            for (int t = 0; t < sides.Length; t += 3)
                if (Vector3.Dot(Vector3.Cross(points[t + 1] - points[t], points[t + 2] - points[t]), points[t] + points[t + 1] + points[t + 2]) < 0f)
                    (corners[t + 1], corners[t + 2]) = (corners[t + 2], corners[t + 1]);   // faces outwards
            var mesh = new Mesh { name = "Crumb", hideFlags = HideFlags.DontSave, vertices = points, triangles = corners };
            mesh.RecalculateNormals();
            return mesh;
        }

        private void OnEnable()
        {
            BanditAI.Struck += HandleStruck;
            BanditAI.Hurt += HandleHurt;
        }

        private void OnDisable()
        {
            BanditAI.Struck -= HandleStruck;
            BanditAI.Hurt -= HandleHurt;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Destroy(_crumb);
            Destroy(_drop);
        }

        private void HandleStruck(BanditAI enemy, Hit hit, DamageResult result)
        {
            if (result.HealthDamage <= 0f) return;
            Vector3 chest = enemy.transform.position + Vector3.up * enemy.HitHeight * 0.65f;
            Vector3 point = hit.Point ?? chest;
            // Out of the wound: away from the body's middle at that height, a little back at the attacker.
            Vector3 axis = new Vector3(enemy.transform.position.x, point.y, enemy.transform.position.z);
            Vector3 away = point - axis;
            Vector3 toAttacker = hit.SourcePosition - point;
            toAttacker.y = 0f;
            if (away.sqrMagnitude < 0.0004f) away = toAttacker;
            Vector3 dir = away.normalized + toAttacker.normalized * 0.35f;
            Burst(point, dir, enemy.BloodColor, result.HealthDamage, enemy.BleedsDust);
        }

        private void HandleHurt(BanditAI enemy, float damage, DamageKind kind)
        {
            if (kind == DamageKind.Poison) return;   // poison works inside
            Vector3 chest = enemy.transform.position + Vector3.up * enemy.HitHeight * 0.65f;
            Burst(chest, Vector3.up, enemy.BloodColor, damage, enemy.BleedsDust);
        }

        /// <summary>Throws droplets of <paramref name="color"/> from <paramref name="point"/> roughly along <paramref name="direction"/>.</summary>
        /// <param name="dry">Crumbs, and not drops.</param>
        public void Burst(Vector3 point, Vector3 direction, Color color, float damage, bool dry = false)
        {
            if (color.a <= 0f) return;
            Bursts++;
            LastPoint = point;
            LastColor = color;
            Vector3 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.up;
            float floor = FloorUnder(point);
            int n = CountFor(damage);
            for (int i = 0; i < n * 2; i++)
            {
                // One of the fine spray with every drop. It flies wider, and is too little to leave a splash.
                bool spray = i >= n;
                Droplet d = _droplets[_nextDroplet];
                _nextDroplet = (_nextDroplet + 1) % _droplets.Count;
                d.Age = 0f;
                d.Floor = floor;
                d.Color = color;
                d.Dry = dry;
                d.Spray = spray;
                d.Size = spray ? Random.Range(SprayFrom, SprayTo) : Random.Range(DropFrom, DropTo);
                d.Velocity = (dir + Random.insideUnitSphere * (spray ? 1f : 0.75f)).normalized * Random.Range(1.2f, 3.6f) + Vector3.up * Random.Range(0.4f, 1.6f);
                d.Tumble = Random.insideUnitSphere * 900f;
                d.T.position = point + Random.insideUnitSphere * 0.04f;
                d.Shown.sharedMesh = dry ? _crumb : _drop;
                Tint(d.R, color, dry);
                Fly(d, 0f, 1f);
                d.R.enabled = true;
            }
        }

        // A drop is drawn out along its flight; a crumb turns over and over.
        private static void Fly(Droplet d, float dt, float left)
        {
            if (d.Dry)
            {
                d.T.Rotate(d.Tumble * dt, Space.Self);
                d.T.localScale = Vector3.one * (d.Size * 1.5f * left);
                return;
            }
            float speed = d.Velocity.magnitude, thick = d.Size * left;
            if (speed > 0.01f) d.T.rotation = Quaternion.LookRotation(d.Velocity) * Quaternion.Euler(0f, 0f, d.Tumble.z);   // no two bend the same way
            d.T.localScale = new Vector3(thick, thick, thick * Mathf.Min(1f + speed * DrawnOut, Longest));
        }

        private static readonly RaycastHit[] Along = new RaycastHit[24];

        /// <summary>
        /// The height of the ground under <paramref name="point"/>: the highest thing below it that is
        /// not a body (an enemy, the player, anything that moves), so blood from a head hit falls past
        /// the enemy it came out of instead of settling on top of it.
        /// </summary>
        public static float FloorUnder(Vector3 point) =>
            Solid(point + Vector3.up * 0.1f, Vector3.down, 6f, out RaycastHit floor) ? floor.point.y : point.y - 1.2f;

        /// <summary>The first thing within <paramref name="reach"/> metres along <paramref name="way"/> that is not a body: a wall, a floor, furniture.</summary>
        public static bool Solid(Vector3 from, Vector3 way, float reach, out RaycastHit first)
        {
            first = default;
            float nearest = float.MaxValue;
            int n = Physics.RaycastNonAlloc(from, way, Along, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (Along[i].distance >= nearest || IsBody(Along[i].collider)) continue;
                nearest = Along[i].distance;
                first = Along[i];
            }
            return nearest < float.MaxValue;
        }

        /// <summary>True for what moves about: an enemy, the player, anything loose. It is no floor and no wall.</summary>
        public static bool IsBody(Collider c) =>
            c is CharacterController || c.attachedRigidbody != null || c.GetComponentInParent<BanditAI>() != null || c.GetComponentInParent<Player.FighterController>() != null;

        private void Tint(Renderer r, Color color, bool dry, float cut = HalfCovered)
        {
            _block.SetColor(BaseColorId, color);
            _block.SetColor(ColorId, color);
            _block.SetFloat(ShineId, dry ? DryShine : WetShine);
            _block.SetFloat(CutId, cut);
            r.SetPropertyBlock(_block);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            foreach (Droplet d in _droplets)
            {
                if (d.Age >= DropletLife) continue;
                d.Age += dt;
                d.Velocity += Vector3.down * Gravity * dt;
                Vector3 p = d.T.position + d.Velocity * dt;
                if (p.y <= d.Floor + 0.01f)
                {
                    // Landed: a spot on the floor.
                    if (!d.Spray) Land(new Vector3(p.x, d.Floor, p.z), d);
                    d.Age = DropletLife;
                }
                if (d.Age >= DropletLife)
                {
                    d.R.enabled = false;
                    continue;
                }
                d.T.position = p;
                // Thins out at the end.
                Fly(d, dt, 1f - Mathf.Clamp01((d.Age - DropletLife * 0.7f) / (DropletLife * 0.3f)));
            }
            foreach (Spot s in _spots)
            {
                if (s.Age >= SpotLife) continue;
                s.Age += dt;
                if (s.Age >= SpotLife)
                {
                    s.R.enabled = false;
                    continue;
                }
                float left = Mathf.Clamp01((SpotLife - s.Age) / DrySeconds);
                if (_fx == null) s.T.localScale = new Vector3(s.Size * left, 0.004f, s.Size * left);
                else
                {
                    s.T.localScale = Vector3.one * (s.Size * Mathf.Lerp(0.4f, 1f, s.Age / SplashSeconds));
                    // It dries up from its edges: less and less of its picture is covered enough to show.
                    if (left < 1f) Tint(s.R, s.Color, s.Dry, Mathf.Lerp(1f, HalfCovered, left));
                }
            }
        }

        private void Land(Vector3 at, Droplet drop)
        {
            Spot s = _spots[_nextSpot];
            s.Age = 0f;
            s.Dry = drop.Dry;
            s.Color = drop.Color * 0.8f + new Color(0f, 0f, 0f, drop.Color.a * 0.2f);
            s.Size = drop.Size * Random.Range(SplashFrom, SplashTo);
            s.T.position = at + Vector3.up * (SpotLow + SpotApart * _nextSpot);
            if (_fx != null)
            {
                s.Shown.sharedMesh = FlatPicture.OnSheet(Random.Range(0, _fx.SplatColumns), drop.Dry ? 1 : 0, _fx.SplatColumns, 2);
                // What splashes out goes on the way the drop came.
                Vector3 on = Vector3.ProjectOnPlane(drop.Velocity, Vector3.up);
                s.T.rotation = Quaternion.LookRotation(on.sqrMagnitude > 0.0001f ? on : Vector3.forward) * Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f);
                s.T.localScale = Vector3.one * (s.Size * 0.4f);
            }
            else s.T.localScale = new Vector3(s.Size, 0.004f, s.Size);
            Tint(s.R, s.Color, s.Dry);
            s.R.enabled = true;
            _nextSpot = (_nextSpot + 1) % _spots.Count;
        }
    }
}
