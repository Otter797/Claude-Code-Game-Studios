using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Places an imported model under a parent at a chosen size: scales it uniformly so one measure
    /// of its bounds matches, then centres it and stands it on the parent's ground (y = 0).
    /// Can keep only some named parts of a model (a gate's grate, one barrel of a set) and measure
    /// by one part (a chest's body, not the gold card inside it).
    /// <example><code>
    /// GameObject shelf = ModelFit.Place(prefab, visual, ModelFit.Measure.Height, 2.3f, 180f);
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
        /// <param name="keepOnly">Comma-separated name fragments (see <see cref="Matches"/>): renderers matching none are switched off. Null keeps all.</param>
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
                Renderer[] all = model.GetComponentsInChildren<Renderer>();
                for (int i = 0; i < all.Length; i++)
                    if (!Matches(all[i].name, keep, i)) all[i].gameObject.SetActive(false);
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
        /// Lowers a placed <paramref name="model"/> (as <see cref="Place"/> returns it) by <paramref name="share"/>
        /// of its height, so the patch of ground a scanned model was lifted with lies under the floor and
        /// only what stood on it shows. Returns how far it went down, in its parent's units.
        /// </summary>
        public static float Sink(GameObject model, float share)
        {
            if (model == null || model.transform.parent == null || share <= 0f) return 0f;
            float drop = LocalBounds(model.transform.parent, model).size.y * Mathf.Clamp01(share);
            model.transform.localPosition += Vector3.down * drop;
            return drop;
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
        /// Replaces, on every renderer under <paramref name="model"/>, each material whose name contains a
        /// swap's fragment (any case) with that swap's material. The change is on the placed copy and is
        /// saved with its scene; the imported model is untouched. Returns how many were replaced.
        /// </summary>
        public static int Swap(GameObject model, Gravelight.Config.MaterialSwap[] swaps)
        {
            if (model == null || swaps == null || swaps.Length == 0) return 0;
            int replaced = 0;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    foreach (Gravelight.Config.MaterialSwap s in swaps)
                    {
                        if (s.With == null || string.IsNullOrEmpty(s.Named)) continue;
                        if (mats[i].name.IndexOf(s.Named, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                        mats[i] = s.With;
                        changed = true;
                        replaced++;
                        break;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
            return replaced;
        }

        /// <summary>True when <paramref name="material"/> is drawn with the see-through things: glass, a cobweb, a painted flame.</summary>
        public static bool IsSeeThrough(Material material) => material != null && material.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT");

        /// <summary>
        /// Switches off the shadow of every part of <paramref name="model"/> that is see-through all over. HDRP draws
        /// such a shadow as if the thing were solid: a cobweb throws that of a board. A part with something solid to
        /// it too keeps its shadow.
        /// </summary>
        public static void SeeThroughCastsNoShadow(GameObject model)
        {
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterials.Length > 0 && System.Array.TrueForAll(r.sharedMaterials, IsSeeThrough))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>
        /// The bounds of the active renderers under <paramref name="model"/> (only those whose name
        /// contains <paramref name="part"/>, when given), in <paramref name="space"/>'s local space.
        /// </summary>
        public static Bounds LocalBounds(Transform space, GameObject model, string part = null) =>
            BoundsOf(space, model, r => string.IsNullOrEmpty(part) || r.name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>The same of what shows of <paramref name="model"/>: a renderer that is switched off (a stand-in shape kept as a collider) does not count.</summary>
        public static Bounds ShownBounds(Transform space, GameObject model) => BoundsOf(space, model, r => r.enabled);

        private static Bounds BoundsOf(Transform space, GameObject model, System.Predicate<Renderer> counts)
        {
            bool any = false;
            var b = new Bounds();
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (!counts(r)) continue;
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

        // How finely Rest feels for where two things touch: this many places along the longer side.
        private const int RestSteps = 48;

        /// <summary>
        /// Sets <paramref name="thing"/> down on <paramref name="ground"/>: straight up or down until the two touch, shape on
        /// shape. (Stood on the box round it, a pot between a plinth's raised scrolls hung in the air as high as the scrolls.)
        /// Returns false, moving nothing, when none of the ground is under it. For building maps: see <see cref="ModelSurface"/>.
        /// </summary>
        public static bool Rest(Transform thing, GameObject ground)
        {
            Bounds over = WorldBounds(thing.gameObject), under = WorldBounds(ground);
            float low = Mathf.Min(over.min.y, under.min.y) - 0.1f, high = Mathf.Max(over.max.y, under.max.y) + 0.1f;
            float step = Mathf.Max(over.size.x, over.size.z) / RestSteps, gap = float.MaxValue;
            if (step <= 0f) return false;
            using (var foot = new ModelSurface(thing.gameObject))
            using (var top = new ModelSurface(ground))
                for (float x = over.min.x + step * 0.5f; x < over.max.x; x += step)
                    for (float z = over.min.z + step * 0.5f; z < over.max.z; z += step)
                    {
                        if (!foot.Meets(new Vector3(x, low, z), Vector3.up, high - low, out RaycastHit lowest)) continue;
                        if (!top.Meets(new Vector3(x, high, z), Vector3.down, high - low, out RaycastHit highest)) continue;
                        gap = Mathf.Min(gap, lowest.point.y - highest.point.y);
                    }
            if (gap == float.MaxValue) return false;
            thing.position += Vector3.down * gap;
            return true;
        }

        private static Bounds WorldBounds(GameObject model)
        {
            var b = new Bounds();
            bool any = false;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (any) b.Encapsulate(r.bounds);
                else b = r.bounds;
                any = true;
            }
            return b;
        }

        /// <summary>
        /// True when a part called <paramref name="name"/> (the model's <paramref name="index"/>th renderer)
        /// matches one of <paramref name="fragments"/>: a plain fragment anywhere in the name, <c>^text</c>
        /// only at its start, <c>#3</c> the renderer with that index (for packs whose parts share one name).
        /// </summary>
        public static bool Matches(string name, string[] fragments, int index = -1)
        {
            foreach (string raw in fragments)
            {
                string f = raw.Trim();
                if (f.Length == 0) continue;
                if (f[0] == '#')
                {
                    if (int.TryParse(f.Substring(1), out int wanted) && wanted == index) return true;
                }
                else if (f[0] == '^')
                {
                    if (name.StartsWith(f.Substring(1), System.StringComparison.OrdinalIgnoreCase)) return true;
                }
                else if (name.IndexOf(f, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }
    }
}
