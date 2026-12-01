using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Places an imported model under a parent at a chosen size: scales it uniformly so one measure
    /// of its bounds matches, then centres it and stands it on the parent's ground (y = 0).
    /// <example><code>
    /// GameObject safe = ModelFit.Place(prefab, visual, ModelFit.Measure.Height, 1.1f, 180f);
    /// </code></example>
    /// </summary>
    public static class ModelFit
    {
        /// <summary>Which size of the model's bounds to match.</summary>
        public enum Measure { Height, LongestHorizontal }

        /// <summary>Instantiates <paramref name="prefab"/> under <paramref name="parent"/>, turned by <paramref name="yaw"/> and fitted.</summary>
        public static GameObject Place(GameObject prefab, Transform parent, Measure measure, float size, float yaw)
        {
            GameObject model = Object.Instantiate(prefab, parent);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            model.transform.localScale = Vector3.one;
            Bounds b = LocalBounds(parent, model);
            float current = measure == Measure.Height ? b.size.y : Mathf.Max(b.size.x, b.size.z);
            if (current <= 0.0001f) return model;
            model.transform.localScale = Vector3.one * (size / current);
            b = LocalBounds(parent, model);
            model.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            return model;
        }

        /// <summary>The bounds of every renderer under <paramref name="model"/>, in <paramref name="space"/>'s local space.</summary>
        public static Bounds LocalBounds(Transform space, GameObject model)
        {
            bool any = false;
            var b = new Bounds();
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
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
    }
}
