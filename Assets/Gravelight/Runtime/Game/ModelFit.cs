using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Places an imported model under a parent at a chosen size: scales it uniformly so one measure
    /// of its bounds matches, then centres it and stands it on the parent's ground (y = 0).
    /// Can keep only some named parts of a model (a gate's grate, one barrel of a set) and measure
    /// by one part (a chest's body, not the gold card inside it).
    /// <example><code>
    /// GameObject safe = ModelFit.Place(prefab, visual, ModelFit.Measure.Height, 1.1f, 180f);
    /// GameObject grate = ModelFit.Place(gate, bars, ModelFit.Measure.Height, 3.2f, 90f, keepOnly: "GrateGate");
    /// </code></example>
    /// </summary>
    public static class ModelFit
    {
        /// <summary>Which size of the model's bounds to match.</summary>
        public enum Measure { Height, LongestHorizontal, Width, Longest }

        /// <summary>
        /// Instantiates <paramref name="prefab"/> under <paramref name="parent"/>, turned by
        /// <paramref name="yaw"/> and fitted.
        /// </summary>
        /// <param name="keepOnly">Comma-separated name fragments: renderers matching none are switched off. Null keeps all.</param>
        /// <param name="measurePart">Name fragment of the part(s) to measure and centre on. Null measures everything kept.</param>
        /// <param name="keepAnimation">True to keep the model's Animation component (the caller then drives it).</param>
        /// <param name="tilt">Extra turn applied before the yaw, degrees (lays an upright model flat).</param>
        public static GameObject Place(GameObject prefab, Transform parent, Measure measure, float size, float yaw,
            string keepOnly = null, string measurePart = null, bool keepAnimation = false, Vector3 tilt = default)
        {
            // A wrapper carries the turn, size and position, so the model keeps whatever rotation
            // and scale its own top-level object was exported with (many files stand upright only
            // because of that).
            var model = new GameObject("Model");
            model.transform.SetParent(parent, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(tilt);
            model.transform.localScale = Vector3.one;
            GameObject instance = Object.Instantiate(prefab, model.transform);
            instance.name = prefab.name;
            // Imported clips play on their own (a gate would open itself): drop them unless wanted.
            if (!keepAnimation)
                foreach (Animation a in instance.GetComponentsInChildren<Animation>()) Object.DestroyImmediate(a);
            if (!string.IsNullOrEmpty(keepOnly))
            {
                string[] keep = keepOnly.Split(',');
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                    if (!Matches(r.name, keep)) r.gameObject.SetActive(false);
            }
            Bounds b = LocalBounds(parent, model, measurePart);
            float current = measure == Measure.Height ? b.size.y
                : measure == Measure.Width ? b.size.x
                : measure == Measure.Longest ? Mathf.Max(b.size.x, b.size.y, b.size.z)
                : Mathf.Max(b.size.x, b.size.z);
            if (current <= 0.0001f) return model;
            model.transform.localScale = Vector3.one * (size / current);
            b = LocalBounds(parent, model, measurePart);
            model.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            return model;
        }

        /// <summary>
        /// Repaints every renderer under <paramref name="model"/> in one flat base colour (a gold cup
        /// made silver), keeping normal and metal/smoothness maps. Uses property blocks, so the shared
        /// imported materials are untouched. Alpha 0 does nothing. Property blocks are not saved with a
        /// scene, so a <see cref="ModelRecolor"/> is added to repeat it whenever the model loads.
        /// </summary>
        public static void Recolor(GameObject model, Color color)
        {
            if (model == null || color.a <= 0f) return;
            model.AddComponent<ModelRecolor>().Color = color;
            ApplyColor(model, color);
        }

        /// <summary>Sets the flat base colour on every renderer under <paramref name="model"/> (see <see cref="Recolor"/>).</summary>
        public static void ApplyColor(GameObject model, Color color)
        {
            var block = new MaterialPropertyBlock();
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(block);
                // HDRP Lit names, then glTFast's own shader names.
                block.SetColor("_BaseColor", color);
                block.SetTexture("_BaseColorMap", Texture2D.whiteTexture);
                block.SetColor("baseColorFactor", color);
                block.SetTexture("baseColorTexture", Texture2D.whiteTexture);
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>
        /// The bounds of the active renderers under <paramref name="model"/> (only those whose name
        /// contains <paramref name="part"/>, when given), in <paramref name="space"/>'s local space.
        /// </summary>
        public static Bounds LocalBounds(Transform space, GameObject model, string part = null)
        {
            bool any = false;
            var b = new Bounds();
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (!string.IsNullOrEmpty(part) && r.name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                Bounds w = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var sign = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                    Vector3 local = space.InverseTransformPoint(w.center + Vector3.Scale(w.extents, sign));
                    if (!any) b = new Bounds(local, Vector3.zero);
                    else b.Encapsulate(local);
                    any = true;
                }
            }
            return b;
        }

        private static bool Matches(string name, string[] fragments)
        {
            foreach (string f in fragments)
                if (f.Length > 0 && name.IndexOf(f.Trim(), System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
    }
}
