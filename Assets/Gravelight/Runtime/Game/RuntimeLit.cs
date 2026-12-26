using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// A plain HDRP Lit material for shapes made at runtime (arrows, bolts, spell effects, stand-in
    /// weapons). A primitive's default material is stripped from player builds and draws magenta;
    /// this one is tinted per renderer with a MaterialPropertyBlock (_BaseColor, _EmissiveColor).
    /// Main thread only.
    /// <example><code>
    /// RuntimeLit.Apply(GameObject.CreatePrimitive(PrimitiveType.Cube).GetComponent&lt;Renderer&gt;());
    /// </code></example>
    /// </summary>
    public static class RuntimeLit
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissiveId = Shader.PropertyToID("_EmissiveColor");
        private static Material _material;

        /// <summary>The shared material, or null when HDRP/Lit is not in the build.</summary>
        public static Material Material
        {
            get
            {
                if (_material != null) return _material;
                Shader lit = Shader.Find("HDRP/Lit");
                if (lit == null) return null;
                _material = new Material(lit) { name = "RuntimeLit", hideFlags = HideFlags.DontSave };
                _material.SetColor("_BaseColor", Color.white);
                return _material;
            }
        }

        /// <summary>Gives <paramref name="renderer"/> the shared lit material (keeps its own when there is none).</summary>
        public static void Apply(Renderer renderer)
        {
            Material m = Material;
            if (renderer != null && m != null) renderer.sharedMaterial = m;
        }

        /// <summary>
        /// A plain tinted shape under <paramref name="parent"/> that nothing bumps into: what is drawn of a thing the project has
        /// no model or picture for.
        /// </summary>
        /// <param name="glow">How many times its own colour it shines (0 = not at all).</param>
        public static Renderer Shape(PrimitiveType type, Transform parent, Vector3 scale, Color color, float glow = 0f)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            var solid = go.GetComponent<Collider>();
            solid.enabled = false;
            Object.Destroy(solid);
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            Apply(r);
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            if (glow > 0f) block.SetColor(EmissiveId, color * glow);
            r.SetPropertyBlock(block);
            return r;
        }
    }
}
