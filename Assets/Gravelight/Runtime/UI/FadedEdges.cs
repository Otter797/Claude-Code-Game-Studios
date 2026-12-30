using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.UI
{
    /// <summary>
    /// Lets a picture fade into the dark as it nears its edges. The screen adds up light, and to the eye a little light in the dark is
    /// much: a picture that faded evenly would still show where it ends. So this one begins slowly.
    /// <example><code>
    /// picture.gameObject.AddComponent&lt;FadedEdges&gt;().Over = 150f;
    /// </code></example>
    /// </summary>
    public sealed class FadedEdges : BaseMeshEffect
    {
        // The picture is cut into so many strips each way; every corner of them is as strong as it ought to be there.
        private const int Strips = 32;

        [SerializeField, Min(0f)] private float _over = 100f;

        /// <summary>How far from its edges the picture begins to fade, in units of the screen.</summary>
        public float Over
        {
            get => _over;
            set
            {
                _over = Mathf.Max(0f, value);
                if (graphic != null) graphic.SetVerticesDirty();
            }
        }

        /// <inheritdoc/>
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount != 4) return;   // a plain picture: from its lower left corner round with the clock
            UIVertex low = default, high = default;
            mesh.PopulateUIVertex(ref low, 0);
            mesh.PopulateUIVertex(ref high, 2);
            Vector2 size = high.position - low.position;
            mesh.Clear();
            for (int y = 0; y <= Strips; y++)
            for (int x = 0; x <= Strips; x++)
            {
                float right = x / (float)Strips, up = y / (float)Strips;
                UIVertex corner = low;
                corner.position += new Vector3(size.x * right, size.y * up);
                corner.uv0 = new Vector4(Mathf.Lerp(low.uv0.x, high.uv0.x, right), Mathf.Lerp(low.uv0.y, high.uv0.y, up), low.uv0.z, low.uv0.w);
                corner.color.a = (byte)Mathf.RoundToInt(low.color.a * Strength(right, size.x) * Strength(up, size.y));
                mesh.AddVert(corner);
                if (x == 0 || y == 0) continue;
                int here = mesh.currentVertCount - 1, below = here - Strips - 1;
                mesh.AddTriangle(below - 1, here - 1, here);
                mesh.AddTriangle(here, below, below - 1);
            }
        }

        // How much of the picture there is at a share of its width or height.
        private float Strength(float at, float size)
        {
            float away = Mathf.Min(at, 1f - at) * size;
            float even = _over > 0f ? Mathf.SmoothStep(0f, 1f, away / _over) : 1f;
            return even * even;
        }
    }
}
