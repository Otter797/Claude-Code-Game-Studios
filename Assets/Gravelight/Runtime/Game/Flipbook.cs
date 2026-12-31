using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// A picture that faces the camera and plays the frames of a flipbook sheet (frames run left to
    /// right, top row first). Used for smoke puffs, the fireball and its burst. Main thread only.
    /// <example><code>
    /// Flipbook.Make(transform, library.Smoke, 8, 8, 2.5f, 14f, loop: true);
    /// </code></example>
    /// </summary>
    public sealed class Flipbook : MonoBehaviour
    {
        private static readonly int UnlitColorId = Shader.PropertyToID("_UnlitColor");
        // A picture that fills a space is cut in this many strips, one above the other, so that it can bend where it meets the floor.
        private const int Bends = 24;
        // How far over the floor it lies, and the least it keeps from the eye, metres.
        private const float OverFloor = 0.02f, FromEye = 0.4f;
        private static Camera _camera;

        private Vector2[] _uv;
        private Vector3[] _points;
        private Mesh _mesh;
        private Renderer _renderer;
        private MaterialPropertyBlock _block;
        private int _columns = 1;
        private int _rows = 1;
        private float _fps;
        private bool _loop;
        private float _frame;
        private float _roll;
        private int _shown = -1;
        private int _strips = 1;
        private float _foot, _deep, _floor;

        /// <summary>The frame now showing (0 = first).</summary>
        public int Frame => Mathf.Min((int)_frame, FrameCount - 1);
        /// <summary>Frames on the sheet.</summary>
        public int FrameCount => _columns * _rows;
        /// <summary>How far it leans over from how it was made, about the point that it stands on: to the left as one sees it, degrees.</summary>
        public float Lean { get; set; }
        /// <summary>The sheet's material.</summary>
        public Material Material => _renderer != null ? _renderer.sharedMaterial : null;

        /// <summary>
        /// Makes a flipbook picture under <paramref name="parent"/>, <paramref name="size"/> metres wide.
        /// A picture that does not loop removes itself after its last frame.
        /// </summary>
        /// <param name="startFrame">Frame to start on (spreads out puffs that share a sheet).</param>
        /// <param name="roll">Turn about the view direction, degrees.</param>
        /// <param name="foot">How far up the picture the point is that it stands and turns on, 0..1: a half = its middle, 0 = its lower edge.</param>
        public static Flipbook Make(Transform parent, Material material, int columns, int rows, float size, float framesPerSecond,
            bool loop, float startFrame = 0f, float roll = 0f, float foot = 0.5f)
        {
            var go = new GameObject("Flipbook");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;
            var f = go.AddComponent<Flipbook>();
            f._columns = Mathf.Max(1, columns);
            f._rows = Mathf.Max(1, rows);
            f._fps = framesPerSecond;
            f._loop = loop;
            f._frame = Mathf.Repeat(startFrame, f.FrameCount);
            f._roll = roll;
            f._foot = foot;
            f._mesh = new Mesh { name = "Flipbook", hideFlags = HideFlags.DontSave };
            f.Lay(1);
            go.AddComponent<MeshFilter>().sharedMesh = f._mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            f._renderer = r;
            f.Show();
            return f;
        }

        /// <summary>Tints (and fades, by alpha) the picture.</summary>
        public void SetTint(Color color)
        {
            _block ??= new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_block);
            _block.SetColor(UnlitColorId, color);
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>
        /// Shows a cloud that reaches <paramref name="deep"/> metres towards the eye, in place of a flat card that the floor and a
        /// wall behind it would cut off along a line: it is drawn at the cloud's near side, and what of it would be below
        /// <paramref name="floor"/> (a height) lies on the floor. From the eye it looks the same as the card.
        /// </summary>
        public void Fill(float deep, float floor)
        {
            _deep = Mathf.Max(0f, deep);
            _floor = floor;
            Lay(Bends);
            _shown = -1;
            Show();
        }

        // Makes the flat card, cut in strips from its foot up.
        private void Lay(int strips)
        {
            _strips = strips;
            _points = new Vector3[(strips + 1) * 2];
            _uv = new Vector2[_points.Length];
            var corners = new int[strips * 6];
            for (int i = 0; i <= strips; i++)
            {
                float up = i / (float)strips - _foot;
                _points[i * 2] = new Vector3(-0.5f, up, 0f);
                _points[i * 2 + 1] = new Vector3(0.5f, up, 0f);
                if (i == strips) break;
                int c = i * 6, p = i * 2;
                corners[c] = corners[c + 3] = p;
                corners[c + 1] = p + 2;
                corners[c + 2] = corners[c + 4] = p + 3;
                corners[c + 5] = p + 1;
            }
            _mesh.Clear();
            _mesh.vertices = _points;
            _mesh.triangles = corners;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
        }

        /// <summary>The texture coordinates of frame <paramref name="frame"/>'s lower-left corner on a sheet (v runs up, so the top row is frame 0).</summary>
        public static Vector2 FrameOrigin(int frame, int columns, int rows)
        {
            int col = frame % columns;
            int row = frame / columns;
            return new Vector2(col / (float)columns, 1f - (row + 1) / (float)rows);
        }

        private void LateUpdate()
        {
            _frame += _fps * (_loop ? FlameTime.Delta : Time.deltaTime);   // fires burn on behind a menu, sparks wait
            if (_frame >= FrameCount)
            {
                if (!_loop)
                {
                    Destroy(gameObject);
                    return;
                }
                _frame = Mathf.Repeat(_frame, FrameCount);
            }
            Show();
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            transform.rotation = _camera.transform.rotation * Quaternion.Euler(0f, 0f, _roll + Lean);
            if (_deep > 0f) Bend(_camera.transform.position);
        }

        // Draws each point of the card in towards the eye along the line of sight, where it is seen in the same place.
        private void Bend(Vector3 eye)
        {
            Transform card = transform;
            float far = (card.position - eye).magnitude;
            if (far < FromEye) return;
            float near = Mathf.Max(FromEye, far - _deep) / far, over = _floor + OverFloor;
            for (int i = 0; i <= _strips; i++)
                for (int side = 0; side < 2; side++)
                {
                    Vector3 sight = card.TransformPoint(new Vector3(side - 0.5f, i / (float)_strips - _foot, 0f)) - eye;
                    float share = near;
                    if (eye.y > over && eye.y + sight.y * near < over) share = (over - eye.y) / sight.y;   // where the line of sight meets the floor
                    _points[i * 2 + side] = card.InverseTransformPoint(eye + sight * share);
                }
            _mesh.vertices = _points;
            _mesh.RecalculateBounds();
        }

        private void Show()
        {
            int frame = Frame;
            if (frame == _shown) return;
            _shown = frame;
            Vector2 o = FrameOrigin(frame, _columns, _rows);
            float w = 1f / _columns, h = 1f / _rows;
            for (int i = 0; i <= _strips; i++)
            {
                float v = o.y + h * i / _strips;
                _uv[i * 2] = new Vector2(o.x, v);
                _uv[i * 2 + 1] = new Vector2(o.x + w, v);
            }
            _mesh.uv = _uv;
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
