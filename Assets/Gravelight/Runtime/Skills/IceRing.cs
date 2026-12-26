using System.Collections.Generic;
using Gravelight.Enemies;
using Gravelight.Game;
using UnityEngine;

namespace Gravelight.Skills
{
    /// <summary>
    /// What a frost nova leaves for a moment: ice breaks out of the floor from the wizard outwards, stands, and sinks away
    /// again, over a floor white with frost and under a cold mist. None of it comes up behind a wall. It is only something
    /// to see; <see cref="FrostNovaSpell"/> does the harm.
    /// <example><code>
    /// if (!IceRing.Rise(wizard.transform.position, 3.5f, frostColor)) DrawPlainBurst();
    /// </code></example>
    /// </summary>
    public sealed class IceRing : MonoBehaviour
    {
        // No ice nearer to the wizard than this, metres; how fast the cold goes outwards, metres a second; how long a cluster takes up and down, seconds.
        private const float Nearest = 1.15f, Outwards = 15f, Up = 0.13f, Down = 0.45f;
        // The clusters near the wizard are smaller than those at the rim, and all lean outwards, degrees.
        private const float Smallest = 0.45f, LeanFrom = 4f, LeanTo = 24f;
        // How far a spot may be above or below the wizard's floor, metres.
        private const float Step = 0.6f;
        // What lies no higher than this on the floor (a carpet) the frost covers too, and so much air is under it, metres.
        private const float Carpet = 0.05f, OverFloor = 0.012f;
        private const float GoldenTurn = 137.508f;
        // The mist: how many puffs, how wide, metres, and how thick.
        private const int Puffs = 11;
        private const float PuffSize = 1.7f, PuffCover = 0.32f;
        // The light of it, candela, and how high it hangs, metres. It lasts as long as the ice, which is hardly seen in the dark without it.
        private const float Gleam = 260f, GleamHigh = 0.9f;

        private struct Cluster
        {
            public Transform Model;
            public Vector3 Foot;
            public float Starts, High;
        }

        private readonly List<Cluster> _clusters = new List<Cluster>();
        private Transform _frost;
        private float _age, _seconds, _radius, _carpet;

        /// <summary>Raises the ice round <paramref name="floor"/>, out to <paramref name="radius"/> metres. False when the project has none.</summary>
        public static bool Rise(Vector3 floor, float radius, Color color)
        {
            FxLibrary fx = FxLibrary.Instance;
            if (fx == null || fx.Ice == null || fx.Ice.Length == 0) return false;
            var ring = new GameObject("IceRing").AddComponent<IceRing>();
            ring.transform.position = floor;
            ring._seconds = fx.IceSeconds;
            ring._radius = radius;
            for (int i = 0; i < fx.IceCount; i++)
            {
                // Evenly spread, like the seeds of a sunflower, but for a little chance.
                float share = (i + 0.5f) / fx.IceCount, off = Mathf.Sqrt(Mathf.Lerp(Nearest * Nearest, radius * radius, share));
                Vector3 outward = Quaternion.Euler(0f, i * GoldenTurn + Random.Range(-9f, 9f), 0f) * Vector3.forward;
                ring.Plant(fx, fx.Ice[i % fx.Ice.Length], floor + outward * (off + Random.Range(-0.12f, 0.12f)), outward, off);
            }
            ring.Lay(fx.Frost);
            ring.Mist(fx, color);
            SpellGlow.Gleam(floor + Vector3.up * GleamHigh, color, Gleam, ring._seconds);
            ring.Show();
            return true;
        }

        private void Plant(FxLibrary fx, GameObject ice, Vector3 at, Vector3 outward, float off)
        {
            if (ice == null || Walled(transform.position, at)) return;
            float ground = BloodFx.FloorUnder(at + Vector3.up * Step);
            float up = ground - transform.position.y;
            if (Mathf.Abs(up) > Step) return;
            if (up < Carpet) _carpet = Mathf.Max(_carpet, up);
            float high = fx.IceHeight * Mathf.Lerp(Smallest, 1f, Mathf.InverseLerp(Nearest, _radius, off)) * Random.Range(0.75f, 1.1f);
            Transform model = Instantiate(ice, transform).transform;
            Bounds b = ModelFit.LocalBounds(transform, model.gameObject);
            if (b.max.y > 0f) model.localScale *= high / b.max.y;
            model.rotation = Quaternion.LookRotation(outward) * Quaternion.Euler(Random.Range(LeanFrom, LeanTo), 0f, 0f) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            _clusters.Add(new Cluster { Model = model, Foot = new Vector3(at.x, ground, at.z), Starts = off / Outwards, High = high });
        }

        // A wall between the wizard and a spot on the floor. People are not in the way of it.
        private static bool Walled(Vector3 from, Vector3 to)
        {
            Vector3 up = Vector3.up * 1.1f, way = to - from;   // over tables and chests
            return BloodFx.Solid(from + up, way.normalized, way.magnitude, out _);
        }

        // The frost: one round picture flat on the floor.
        private void Lay(Material frost)
        {
            if (frost == null) return;
            var go = new GameObject("Frost");
            _frost = go.transform;
            _frost.SetParent(transform, false);
            _frost.localPosition = Vector3.up * (_carpet + OverFloor);
            _frost.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            go.AddComponent<MeshFilter>().sharedMesh = FlatPicture.Whole;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = frost;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Mist(FxLibrary fx, Color color)
        {
            if (fx.Smoke == null) return;
            float frames = fx.SmokeColumns * fx.SmokeRows;
            for (int i = 0; i < Puffs; i++)
            {
                Vector3 outward = Quaternion.Euler(0f, (i + Random.value * 0.6f) * 360f / Puffs, 0f) * Vector3.forward;
                Vector3 at = transform.position + outward * Mathf.Lerp(Nearest + 0.4f, _radius, Random.value);
                if (Walled(transform.position, at)) continue;
                var holder = new GameObject("Mist").transform;
                holder.SetParent(transform, false);
                holder.position = at + Vector3.up * 0.35f;
                Flipbook puff = Flipbook.Make(holder, fx.Smoke, fx.SmokeColumns, fx.SmokeRows, PuffSize * Random.Range(0.8f, 1.3f), frames / (_seconds * Random.Range(0.75f, 0.98f)), false,
                    roll: Random.Range(0f, 360f));
                puff.SetTint(new Color(color.r * 0.5f, color.g * 0.5f, color.b * 0.5f, PuffCover));
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _seconds) Destroy(gameObject);
            else Show();
        }

        private void Show()
        {
            float last = _radius / Outwards;
            foreach (Cluster c in _clusters)
            {
                float rise = Mathf.Clamp01((_age - c.Starts) / Up), sink = Mathf.Clamp01((_age - (_seconds - Down - last + c.Starts)) / Down);
                // It shoots up a little too far and settles; it goes down slowly at first.
                float stands = Mathf.Sin(rise * Mathf.PI * 0.62f) / Mathf.Sin(Mathf.PI * 0.62f) * (1f - sink * sink);
                c.Model.position = c.Foot + Vector3.down * (c.High * 1.1f * (1f - stands));
                c.Model.gameObject.SetActive(rise > 0f && sink < 1f);
            }
            if (_frost == null) return;
            float spread = Mathf.Clamp01(_age / last), melt = Mathf.Clamp01((_age - (_seconds - Down)) / Down);
            _frost.localScale = Vector3.one * (_radius * 2.1f * Mathf.Lerp(0.3f, 1f, spread));
            FlatPicture.Fade(_frost.GetComponent<Renderer>(), Mathf.Min(1f, spread * 1.5f) * (1f - melt));
        }
    }
}
