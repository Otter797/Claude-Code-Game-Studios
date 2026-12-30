using System;
using System.Collections.Generic;
using Gravelight.Game;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Gravelight.Loot
{
    /// <summary>
    /// A slow match that burns away from one end: what is burnt of it is gone, and at the end that is left an ember glows, throws
    /// sparks and smokes. The second picture coordinates of its mesh say how far along it each point is, 0 = the end that is lit.
    /// </summary>
    internal sealed class SlowMatch : MonoBehaviour
    {
        private static readonly Color Ember = new Color(1f, 0.4f, 0.1f), Hot = new Color(1f, 0.78f, 0.46f);
        // How wide the ember's glow and its heart are, metres, and how much brighter than white.
        private const float GlowWide = 0.045f, GlowStrength = 1.5f, HeartWide = 0.011f, HeartStrength = 9f;
        // What it throws on the wood round it. Its light hangs a little way out from it.
        private const float Candela = 1.1f, Range = 0.9f;
        private static readonly Vector3 LightOff = new Vector3(0f, 0.03f, 0.065f);
        // Sparks: how many, how wide, how bright, how fast, metres a second, and how long each lives, seconds.
        private const int Sparks = 9;
        private const float SparkWide = 0.0085f, SparkStrength = 5f, SparkFast = 0.6f, SparkLives = 0.36f, Falls = 2.6f;
        // The thread of smoke over it: how wide its picture is, how far up its middle, metres, and how much it hides; and the puff when it goes out.
        private const float SmokeWide = 0.22f, SmokeUp = 0.1f, SmokeCover = 0.2f, PuffWide = 0.3f, PuffSeconds = 1.5f, PuffCover = 0.42f;

        private Mesh _own;
        private Vector3[] _whole, _points;
        private float[] _along;
        private readonly List<(float along, Vector3 middle)> _line = new List<(float, Vector3)>();
        private Transform _end;
        private Light _light;
        private Flipbook _glow, _heart;
        private readonly Transform[] _sparks = new Transform[Sparks];
        private readonly Vector3[] _flies = new Vector3[Sparks];
        private readonly float[] _left = new float[Sparks];

        /// <summary>Where it is burning, or would, in the world.</summary>
        internal Vector3 End => _end.position;
        /// <summary>How much of it is burnt, 0..1.</summary>
        internal float Burnt { get; private set; }
        /// <summary>How hard it burns: 1 = as it does by itself.</summary>
        internal float Fierce { get; set; } = 1f;
        /// <summary>Whether it burns.</summary>
        internal bool Lit => _end.gameObject.activeSelf;

        /// <summary>Makes a match of a part whose mesh is one.</summary>
        internal static SlowMatch Of(GameObject part)
        {
            var match = part.AddComponent<SlowMatch>();
            match.Take(part.GetComponent<MeshFilter>());
            return match;
        }

        private void Take(MeshFilter shown)
        {
            _own = Object.Instantiate(shown.sharedMesh);
            _own.MarkDynamic();
            shown.sharedMesh = _own;
            _whole = _own.vertices;
            _points = (Vector3[])_whole.Clone();
            _along = Array.ConvertAll(_own.uv2, p => p.x);
            // Its middle line: the points that are as far along it lie about it in a ring.
            var rings = new SortedDictionary<float, (Vector3 sum, int count)>();
            for (int i = 0; i < _whole.Length; i++)
            {
                rings.TryGetValue(_along[i], out (Vector3 sum, int count) ring);
                rings[_along[i]] = (ring.sum + _whole[i], ring.count + 1);
            }
            foreach (KeyValuePair<float, (Vector3 sum, int count)> ring in rings) _line.Add((ring.Key, ring.Value.sum / ring.Value.count));

            _end = new GameObject("Burning").transform;
            _end.SetParent(transform, false);
            _glow = SpellGlow.Spot(_end, Ember, GlowWide, GlowStrength);
            _heart = SpellGlow.Spot(_end, Hot, HeartWide, HeartStrength);
            _light = SpellGlow.Carry(_end, new Color(1f, 0.55f, 0.24f), Candela, Range);
            _light.transform.localPosition = LightOff;
            _light.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>().shapeRadius = 0.01f;
            for (int i = 0; i < Sparks; i++)
            {
                _sparks[i] = new GameObject("Spark").transform;
                _sparks[i].SetParent(_end, false);
                SpellGlow.Spot(_sparks[i], Hot, SparkWide, SparkStrength);
                _left[i] = Random.value * SparkLives;
            }
            if (FxLibrary.Instance is FxLibrary fx && fx != null && fx.Smoke != null)
            {
                Flipbook smoke = Flipbook.Make(_end, fx.Smoke, fx.SmokeColumns, fx.SmokeRows, SmokeWide, fx.SmokeFramesPerSecond, true);
                smoke.transform.localPosition = Vector3.up * SmokeUp;
                smoke.SetTint(new Color(SmokePuff.Grey.r, SmokePuff.Grey.g, SmokePuff.Grey.b, SmokeCover));
            }
            _end.gameObject.SetActive(false);
            Burn(0f);
        }

        /// <summary>Lights it.</summary>
        internal void Kindle()
        {
            Fierce = 1f;
            _end.gameObject.SetActive(true);
        }

        /// <summary>Puts it out: a puff of smoke, and what is left of it lies there.</summary>
        internal void PutOut()
        {
            if (!Lit) return;
            _end.gameObject.SetActive(false);
            SmokePuff.Blow(End + Vector3.up * 0.03f, Vector3.up * 0.16f, PuffWide, PuffSeconds, PuffCover);
        }

        /// <summary>So much of it is burnt, 0..1.</summary>
        internal void Burn(float share)
        {
            Burnt = Mathf.Clamp01(share);
            Vector3 end = Middle(Burnt);
            for (int i = 0; i < _whole.Length; i++) _points[i] = _along[i] < Burnt ? end : _whole[i];
            _own.SetVertices(_points);
            _own.RecalculateBounds();
            _end.localPosition = end;
        }

        private Vector3 Middle(float along)
        {
            for (int i = 1; i < _line.Count; i++)
                if (_line[i].along >= along) return Vector3.Lerp(_line[i - 1].middle, _line[i].middle, Mathf.InverseLerp(_line[i - 1].along, _line[i].along, along));
            return _line[_line.Count - 1].middle;
        }

        private void Update()
        {
            if (!Lit) return;
            float dt = Time.deltaTime, beat = 0.75f + 0.5f * Mathf.PerlinNoise(Time.time * 9f, 0.4f);
            _light.intensity = Candela * beat * Fierce;
            SpellGlow.Kindle(_glow, Ember, GlowStrength * beat * Fierce);
            SpellGlow.Kindle(_heart, Hot, HeartStrength * beat);
            for (int i = 0; i < Sparks; i++)
            {
                _left[i] -= dt * Mathf.Max(1f, Fierce);
                if (_left[i] <= 0f)
                {
                    _left[i] = SparkLives * Random.Range(0.4f, 1.3f);
                    _sparks[i].localPosition = Vector3.zero;
                    Vector3 way = Random.onUnitSphere;
                    _flies[i] = new Vector3(way.x, Mathf.Abs(way.y) + 0.5f, Mathf.Abs(way.z)) * (SparkFast * Random.Range(0.3f, 1f) * Mathf.Sqrt(Fierce));
                    continue;
                }
                _flies[i] += Vector3.down * (Falls * dt);
                _sparks[i].localPosition += _flies[i] * dt;
            }
        }

        private void OnDestroy()
        {
            if (_own != null) Destroy(_own);
        }
    }
}
