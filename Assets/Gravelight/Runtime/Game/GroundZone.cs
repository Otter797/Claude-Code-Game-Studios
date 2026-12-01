using System.Collections.Generic;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>What a ground effect does.</summary>
    public enum ZoneKind
    {
        /// <summary>Blocks sight through and out of it (Smoke Bomb).</summary>
        Smoke,
        /// <summary>Slows enemies standing in it (Caltrops).</summary>
        Caltrops,
    }

    /// <summary>
    /// A timed area effect on the floor: a smoke cloud or a caltrops patch, drawn with placeholder
    /// shapes. Enemies ask the static queries each frame; the active list is main-thread only.
    /// <example><code>
    /// GroundZone.Spawn(ZoneKind.Smoke, point, 3.5f, 7f, 1f, Color.grey);
    /// bool hidden = GroundZone.BlocksSight(eye, targetEye);
    /// </code></example>
    /// </summary>
    public sealed class GroundZone : MonoBehaviour
    {
        private const float SmokeCentreHeight = 1.2f;
        private static readonly List<GroundZone> Active = new List<GroundZone>();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private ZoneKind _kind;
        [SerializeField] private float _radius;
        [SerializeField] private float _remaining;
        [SerializeField] private float _slow = 1f;
        private float _duration;
        private Transform _visual;

        /// <summary>What it does.</summary>
        public ZoneKind Kind => _kind;
        /// <summary>Radius, metres.</summary>
        public float Radius => _radius;
        /// <summary>Seconds left.</summary>
        public float Remaining => _remaining;
        /// <summary>Zones currently in effect.</summary>
        public static IReadOnlyList<GroundZone> All => Active;

        /// <summary>Creates a zone on the floor at <paramref name="position"/>.</summary>
        public static GroundZone Spawn(ZoneKind kind, Vector3 position, float radius, float duration, float slow, Color color)
        {
            var go = new GameObject(kind == ZoneKind.Smoke ? "SmokeCloud" : "Caltrops");
            go.transform.position = position;
            var zone = go.AddComponent<GroundZone>();
            zone._kind = kind;
            zone._radius = radius;
            zone._remaining = duration;
            zone._duration = duration;
            zone._slow = Mathf.Clamp01(slow);
            zone.BuildVisual(color);
            return zone;
        }

        /// <summary>True when a smoke cloud lies on the line between the two points.</summary>
        public static bool BlocksSight(Vector3 from, Vector3 to)
        {
            for (int i = 0; i < Active.Count; i++)
            {
                GroundZone z = Active[i];
                if (z._kind != ZoneKind.Smoke) continue;
                Vector3 c = z.transform.position + Vector3.up * SmokeCentreHeight;
                if (ZoneMath.SegmentHitsSphere(from.x, from.y, from.z, to.x, to.y, to.z, c.x, c.y, c.z, z._radius)) return true;
            }
            return false;
        }

        /// <summary>Speed multiplier for an enemy at <paramref name="position"/> (1 outside every caltrops patch).</summary>
        public static float SpeedFactorAt(Vector3 position)
        {
            float factor = 1f;
            for (int i = 0; i < Active.Count; i++)
            {
                GroundZone z = Active[i];
                if (z._kind != ZoneKind.Caltrops) continue;
                Vector3 c = z.transform.position;
                if (ZoneMath.InCircle(position.x, position.z, c.x, c.z, z._radius)) factor = Mathf.Min(factor, z._slow);
            }
            return factor;
        }

        private void OnEnable() => Active.Add(this);

        private void OnDisable() => Active.Remove(this);

        private void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }
            // Smoke thins out over its last second.
            if (_kind == ZoneKind.Smoke && _visual != null && _remaining < 1f)
                _visual.localScale = Vector3.one * Mathf.Max(0.05f, _remaining);
        }

        private void BuildVisual(Color color)
        {
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            var rng = new System.Random(GetInstanceID());

            if (_kind == ZoneKind.Smoke)
            {
                // A cluster of overlapping puffs filling the cloud.
                for (int i = 0; i < 14; i++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float d = (float)rng.NextDouble() * _radius * 0.7f;
                    float size = _radius * (0.55f + (float)rng.NextDouble() * 0.45f);
                    var pos = new Vector3(Mathf.Cos(a) * d, SmokeCentreHeight + ((float)rng.NextDouble() - 0.4f) * 1.2f, Mathf.Sin(a) * d);
                    Puff(PrimitiveType.Sphere, pos, Vector3.one * size, block);
                }
            }
            else
            {
                // Scattered spikes.
                for (int i = 0; i < 24; i++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float d = Mathf.Sqrt((float)rng.NextDouble()) * _radius;
                    var pos = new Vector3(Mathf.Cos(a) * d, 0.04f, Mathf.Sin(a) * d);
                    Transform spike = Puff(PrimitiveType.Cube, pos, new Vector3(0.12f, 0.08f, 0.12f), block);
                    spike.localRotation = Quaternion.Euler(45f, (float)rng.NextDouble() * 360f, 45f);
                }
            }
        }

        private Transform Puff(PrimitiveType type, Vector3 localPos, Vector3 scale, MaterialPropertyBlock block)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_visual, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.SetPropertyBlock(block);
            return go.transform;
        }
    }
}
