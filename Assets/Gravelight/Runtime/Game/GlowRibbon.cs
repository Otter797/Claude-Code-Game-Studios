using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Game
{
    /// <summary>
    /// Lines of light in the air, turned to the eye and soft at their edges: the tail of a spell, a stroke of lightning.
    /// Its owner gives it the lines and calls <see cref="Draw"/> each frame, after the camera has moved. Main thread only.
    /// <example><code>
    /// var ribbon = new GlowRibbon(gameObject, FxLibrary.Instance.Glow);
    /// ribbon.Clear();
    /// ribbon.Add(path, 0.1f, 0f, 1f, 0f);   // from 10 cm wide and bright to nothing
    /// ribbon.Draw();
    /// </code></example>
    /// </summary>
    public sealed class GlowRibbon
    {
        private static readonly int EmissiveId = Shader.PropertyToID("_EmissiveColor");
        // Close to the eye a line is no wider than this share of how far off it is, so that it never fills the view.
        private const float WidestSeen = 0.16f;
        private static Camera _camera;

        private readonly List<Vector3> _path = new List<Vector3>();
        private readonly List<Vector2> _look = new List<Vector2>();   // how wide it is at each point, and how bright
        private readonly List<int> _ends = new List<int>();           // where on the path each line ends
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Vector2> _picture = new List<Vector2>();
        private readonly List<int> _corners = new List<int>();
        private readonly MaterialPropertyBlock _light = new MaterialPropertyBlock();
        private readonly Mesh _mesh;
        private readonly MeshRenderer _renderer;

        /// <summary>Draws on <paramref name="on"/>, an object of its own with nothing above it, with the soft round glow <paramref name="glow"/>.</summary>
        public GlowRibbon(GameObject on, Material glow)
        {
            on.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);   // its lines are given in the world's space
            _mesh = new Mesh { name = "GlowRibbon", hideFlags = HideFlags.DontSave };
            _mesh.MarkDynamic();
            on.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = on.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = glow;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
        }

        /// <summary>Its colour, and how much brighter than white the middle of its lines is.</summary>
        public void Shine(Color color, float strength)
        {
            _light.SetVector(EmissiveId, color.linear * strength);   // a block does not convert the colour of a light
            _renderer.SetPropertyBlock(_light);
        }

        /// <summary>Takes all its lines away.</summary>
        public void Clear()
        {
            _path.Clear();
            _look.Clear();
            _ends.Clear();
        }

        /// <summary>Adds a line along <paramref name="path"/> that goes evenly from one width (metres) and brightness (0..1) to the others.</summary>
        public void Add(IReadOnlyList<Vector3> path, float wideFrom, float wideTo, float brightFrom, float brightTo)
        {
            if (path.Count < 2) return;
            for (int i = 0; i < path.Count; i++)
            {
                float t = i / (path.Count - 1f);
                _path.Add(path[i]);
                _look.Add(new Vector2(Mathf.Lerp(wideFrom, wideTo, t), Mathf.Lerp(brightFrom, brightTo, t)));
            }
            _ends.Add(_path.Count);
        }

        /// <summary>Lays its lines out for the eye as it now is.</summary>
        public void Draw()
        {
            if (_camera == null) _camera = Camera.main;
            Vector3 eye = _camera != null ? _camera.transform.position : Vector3.zero;
            _points.Clear();
            _picture.Clear();
            _corners.Clear();
            int first = 0;
            foreach (int end in _ends)
            {
                for (int i = first; i < end; i++)
                {
                    Vector3 along = _path[Mathf.Min(i + 1, end - 1)] - _path[Mathf.Max(i - 1, first)];
                    Vector3 sight = _path[i] - eye;
                    Vector3 side = Vector3.Cross(along, sight).normalized * (Mathf.Min(_look[i].x, sight.magnitude * WidestSeen) * 0.5f);
                    // Across the line it shows the round glow from rim to rim, through its middle where it is bright, near its rim where it is faint.
                    float across = 1f - 0.5f * Mathf.Clamp01(_look[i].y);
                    _points.Add(_path[i] - side);
                    _points.Add(_path[i] + side);
                    _picture.Add(new Vector2(across, 0f));
                    _picture.Add(new Vector2(across, 1f));
                    if (i == first) continue;
                    int n = _points.Count;
                    _corners.Add(n - 4);
                    _corners.Add(n - 2);
                    _corners.Add(n - 1);
                    _corners.Add(n - 4);
                    _corners.Add(n - 1);
                    _corners.Add(n - 3);
                }
                first = end;
            }
            _mesh.Clear();
            _mesh.SetVertices(_points);
            _mesh.SetUVs(0, _picture);
            _mesh.SetTriangles(_corners, 0);
            _mesh.RecalculateBounds();
        }

        /// <summary>Frees its mesh. Its owner calls this when it is destroyed.</summary>
        public void Release()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Object.Destroy(_mesh);
            else Object.DestroyImmediate(_mesh);
        }
    }
}
