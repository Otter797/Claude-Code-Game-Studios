using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Game
{
    /// <summary>
    /// Puts a weapon model in the first-person hand, whatever way the file was exported: the model
    /// is turned so its tip part points up the view model's Y axis (the blade axis) from its grip
    /// part, its flat side faces the camera's sides (thin along Z, like the longsword), it is sized to
    /// a length, and the butt of the grip sits at the holder's origin.
    /// <example><code>
    /// Transform held = HeldModel.Attach(daggersGlb, viewModel, "_knife", "handle", "blade", 0.32f, new Vector3(0f, -0.12f, 0f));
    /// </code></example>
    /// </summary>
    public static class HeldModel
    {
        /// <summary>The name of the holder object made under the view model.</summary>
        public const string HolderName = "HeldModel";

        /// <summary>
        /// Instantiates <paramref name="prefab"/> under a new <see cref="HolderName"/> object on
        /// <paramref name="viewModel"/>, placed at <paramref name="offset"/>.
        /// </summary>
        /// <param name="keepOnly">Comma-separated name fragments of the parts to show; null or empty shows all.</param>
        /// <param name="gripPart">Name fragment of the handle's renderers.</param>
        /// <param name="tipPart">Name fragment of the blade's renderers.</param>
        /// <param name="length">The model's longest side, metres.</param>
        /// <param name="gripAt">How far up the model the grip point is: 0 the butt, 0.5 the middle. It sits at <paramref name="offset"/>.</param>
        /// <param name="flip">Turn the model end over end once it stands up.</param>
        /// <returns>The holder, or null without a prefab.</returns>
        /// <remarks>A model without distinct grip and tip parts (one mesh, like a staff or a bow) stands up along its longest side.</remarks>
        public static Transform Attach(GameObject prefab, Transform viewModel, string keepOnly, string gripPart, string tipPart, float length, Vector3 offset,
            float gripAt = 0f, bool flip = false)
        {
            if (prefab == null || viewModel == null) return null;
            var holder = new GameObject(HolderName).transform;
            holder.SetParent(viewModel, false);
            GameObject model = ModelFit.Place(prefab, holder, ModelFit.Measure.Longest, length, 0f, keepOnly);
            foreach (Collider c in model.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;

            // Point the blade up Y, from the grip; a one-piece model stands up along its longest side.
            bool parts = Has(model, gripPart) && Has(model, tipPart);
            Vector3 grip = Measure(holder, model, gripPart).center;
            Vector3 tip = Measure(holder, model, tipPart).center;
            if (!parts || (tip - grip).sqrMagnitude < 1e-8f)
            {
                parts = false;
                Vector3 size = Measure(holder, model).size;
                Vector3 longest = size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward;
                Turn(model.transform, Quaternion.FromToRotation(longest, Vector3.up));
            }
            else Turn(model.transform, Quaternion.FromToRotation(tip - grip, Vector3.up));
            if (flip) Turn(model.transform, Quaternion.Euler(0f, 0f, 180f));

            // Flat side to the sides: the blade is thinner along Z than across X.
            Bounds blade = Measure(holder, model, parts ? tipPart : null);
            if (blade.size.z > blade.size.x) Turn(model.transform, Quaternion.Euler(0f, 90f, 0f));

            // Sized to the length up the blade (Place measured in the view model's tilted world box).
            Bounds all = Measure(holder, model);
            if (all.size.y > 1e-5f)
            {
                float k = length / all.size.y;
                model.transform.localScale *= k;
                model.transform.localPosition *= k;
            }

            // The grip's axis on the origin (the model's own for a one-piece model), the grip point at y = 0.
            all = Measure(holder, model);
            grip = parts ? Measure(holder, model, gripPart).center : all.center;
            model.transform.localPosition += new Vector3(-grip.x, -(all.min.y + Mathf.Clamp01(gripAt) * all.size.y), -grip.z);
            holder.localPosition = offset;
            return holder;
        }

        // Whether any active renderer's name contains the part fragment.
        private static bool Has(GameObject model, string part)
        {
            if (string.IsNullOrEmpty(part)) return false;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
                if (r.name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        /// <summary>
        /// The tight bounds of the active renderers under <paramref name="model"/> (only those whose
        /// name contains <paramref name="part"/>, when given) in <paramref name="space"/>'s local space,
        /// from each mesh's own box, so a tilted view model does not inflate them as world boxes do.
        /// </summary>
        public static Bounds Measure(Transform space, GameObject model, string part = null)
        {
            bool any = false;
            var b = new Bounds();
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (!string.IsNullOrEmpty(part) && r.name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                Bounds own = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var sign = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                    Vector3 local = space.InverseTransformPoint(r.transform.TransformPoint(own.center + Vector3.Scale(own.extents, sign)));
                    if (!any) b = new Bounds(local, Vector3.zero);
                    else b.Encapsulate(local);
                    any = true;
                }
            }
            return b;
        }

        // Turns a child about its parent's origin.
        private static void Turn(Transform t, Quaternion turn)
        {
            t.localRotation = turn * t.localRotation;
            t.localPosition = turn * t.localPosition;
        }
    }
}
