using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Pictures that lie on the floor: a splash of blood, frost. Gives a flat square, a metre wide, face up with the top of
    /// its picture ahead (+Z), that shows a whole picture or one of the pictures on a sheet. Main thread only.
    /// <example><code>
    /// filter.sharedMesh = FlatPicture.OnSheet(column: 2, row: 0, columns: 4, rows: 2);
    /// </code></example>
    /// </summary>
    public static class FlatPicture
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly System.Collections.Generic.Dictionary<(int, int, int, int), Mesh> Made = new System.Collections.Generic.Dictionary<(int, int, int, int), Mesh>();
        private static MaterialPropertyBlock _block;

        /// <summary>The square that shows a whole picture.</summary>
        public static Mesh Whole => OnSheet(0, 0, 1, 1);

        /// <summary>The square that shows one picture of a sheet; the first row is the sheet's top one.</summary>
        public static Mesh OnSheet(int column, int row, int columns, int rows)
        {
            var key = (column, row, columns, rows);
            if (Made.TryGetValue(key, out Mesh mesh) && mesh != null) return mesh;
            float w = 1f / columns, h = 1f / rows, left = column * w, low = 1f - (row + 1) * h;
            mesh = new Mesh
            {
                name = "FlatPicture", hideFlags = HideFlags.DontSave,
                vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                tangents = new[] { new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f) },
                uv = new[] { new Vector2(left, low), new Vector2(left, low + h), new Vector2(left + w, low + h), new Vector2(left + w, low) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            Made[key] = mesh;
            return mesh;
        }

        /// <summary>Lets <paramref name="cover"/> of a see-through picture show, 0..1, in its own colours.</summary>
        public static void Fade(Renderer renderer, float cover)
        {
            _block ??= new MaterialPropertyBlock();
            Color color = renderer.sharedMaterial.GetColor(BaseColorId);
            color.a *= cover;
            renderer.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            renderer.SetPropertyBlock(_block);
        }
    }
}
