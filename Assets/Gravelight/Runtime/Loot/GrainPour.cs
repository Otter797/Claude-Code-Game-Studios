using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Loot
{
    /// <summary>
    /// What falls from a jar that is tipped: grains, beads or flakes, each of which falls as things do until it is down. All of them are one
    /// mesh that is drawn anew each frame. Main thread only.
    /// <example><code>
    /// pour.Begin(salt, new GrainPour.Kind { Large = 0.0012f, Long = 1f, Flat = 1f, PerSecond = 420f });
    /// pour.Leave(lip, across: transform.forward * 0.01f, goes: Vector3.left * 0.2f, down: dish.y);   // each frame for as long as it runs
    /// </code></example>
    /// </summary>
    internal sealed class GrainPour : MonoBehaviour
    {
        /// <summary>What it is that falls.</summary>
        internal struct Kind
        {
            /// <summary>Half as large as a grain is, metres; how much longer it is than that, and how much flatter; and how many leave the jar in a second.</summary>
            internal float Large, Long, Flat, PerSecond;
        }

        private struct Grain
        {
            internal Vector3 At, Goes;
            internal Quaternion Turned;
            internal float Large;
        }

        private const int Most = 260;
        private const float Gravity = 9.81f;
        // An eight-sided thing: its corners, which are also the ways it faces there, so that it looks round.
        private static readonly Vector3[] Corners = { Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.back, Vector3.down };
        private static readonly int[] Sides = { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4, 5, 1, 2, 5, 2, 3, 5, 3, 4, 5, 4, 1 };

        private readonly List<Grain> _grains = new List<Grain>();
        private readonly List<Vector3> _points = new List<Vector3>(), _facing = new List<Vector3>();
        private readonly List<int> _sides = new List<int>();
        private Mesh _mesh;
        private MeshRenderer _shown;
        private Kind _kind;
        private Vector3 _lip, _across, _goes;
        private float _down, _due;
        private bool _runs;

        /// <summary>How many are in the air.</summary>
        internal int Falling => _grains.Count;

        /// <summary>Puts one under <paramref name="holder"/>; what falls is lit like <paramref name="lit"/> says.</summary>
        internal static GrainPour Under(Transform holder, uint lit)
        {
            var pour = new GameObject("GrainPour").AddComponent<GrainPour>();
            pour.transform.SetParent(holder, false);
            pour._mesh = new Mesh { name = "GrainPour" };
            pour._mesh.MarkDynamic();
            pour.gameObject.AddComponent<MeshFilter>().sharedMesh = pour._mesh;
            pour._shown = pour.gameObject.AddComponent<MeshRenderer>();
            pour._shown.renderingLayerMask = lit;
            pour._shown.shadowCastingMode = ShadowCastingMode.Off;
            pour._shown.enabled = false;
            return pour;
        }

        /// <summary>From now on it is this that falls.</summary>
        internal void Begin(Material stuff, Kind kind)
        {
            _shown.sharedMaterial = stuff;
            (_kind, _due) = (kind, 0f);
        }

        /// <summary>It runs over the lip there, in the world. Asked for each frame.</summary>
        /// <param name="across">Half of how broad it runs.</param>
        /// <param name="goes">How fast it leaves, metres a second.</param>
        /// <param name="down">How high the place is where it lands.</param>
        internal void Leave(Vector3 lip, Vector3 across, Vector3 goes, float down) => (_lip, _across, _goes, _down, _runs) = (lip, across, goes, down, true);

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            for (int i = _grains.Count - 1; i >= 0; i--)
            {
                Grain grain = _grains[i];
                if (Fall(ref grain, dt)) _grains[i] = grain;
                else _grains.RemoveAt(i);
            }
            if (_runs)
            {
                _due += _kind.PerSecond * dt;
                for (; _due >= 1f && _grains.Count < Most; _due -= 1f)
                {
                    var grain = new Grain
                    {
                        At = _lip + _across * Random.Range(-1f, 1f) + Random.insideUnitSphere * 0.0015f, Goes = _goes * Random.Range(0.6f, 1.3f) + Random.insideUnitSphere * 0.05f,
                        Turned = Random.rotationUniform, Large = _kind.Large * Random.Range(0.6f, 1.3f),
                    };
                    if (Fall(ref grain, dt * Random.value)) _grains.Add(grain);   // they do not all leave at the same moment
                }
            }
            (_runs, _due) = (false, Mathf.Min(_due, 1f));
            Draw();
        }

        private bool Fall(ref Grain grain, float dt)
        {
            grain.At += grain.Goes * dt + Vector3.down * (0.5f * Gravity * dt * dt);
            grain.Goes += Vector3.down * (Gravity * dt);
            return grain.At.y > _down;
        }

        private void Draw()
        {
            _shown.enabled = _grains.Count > 0;
            if (_grains.Count == 0) return;
            _points.Clear();
            _facing.Clear();
            _sides.Clear();
            Matrix4x4 here = transform.worldToLocalMatrix;
            foreach (Grain grain in _grains)
            {
                int first = _points.Count;
                Quaternion turned = _kind.Long > 1f ? Quaternion.FromToRotation(Vector3.up, grain.Goes) : grain.Turned;   // what runs is drawn out the way it falls
                var large = new Vector3(grain.Large, grain.Large * _kind.Long / _kind.Flat, grain.Large);
                foreach (Vector3 corner in Corners)
                {
                    _points.Add(here.MultiplyPoint3x4(grain.At + turned * Vector3.Scale(corner, large)));
                    _facing.Add(here.MultiplyVector(turned * corner).normalized);
                }
                foreach (int side in Sides) _sides.Add(first + side);
            }
            _mesh.Clear();
            _mesh.SetVertices(_points);
            _mesh.SetNormals(_facing);
            _mesh.SetTriangles(_sides, 0);
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
