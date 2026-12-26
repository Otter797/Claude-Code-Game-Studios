using System.Collections.Generic;
using Gravelight.Config;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Stands a map's furniture and decor in its rooms: every <see cref="DecorSpot"/> whose id the
    /// catalogue knows. Things that rest on others (a jug on a table) are set down last, on whatever
    /// lies under their spot. Maps are built in the editor and saved with their scene.
    /// </summary>
    public static class DecorBuilder
    {
        private const float RestProbeHeight = 2.4f;
        // A top that slopes by more than this many degrees tilts what is set down on it; one that is steeper than the
        // second is no top but the side of something, and the thing stands upright on it.
        private const float SlopeFrom = 4f, SlopeTo = 25f;

        /// <summary>
        /// Builds the decor under a "Decor" object on <paramref name="root"/>; returns it (null when there is nothing to build).
        /// Pieces that belong at a wall or in a corner go there with <paramref name="walls"/>, or those of the root's own "Structure".
        /// </summary>
        public static Transform Build(Transform root, DecorSpot[] spots, DecorCatalog catalog, AgainstWalls walls = null)
        {
            if (spots == null || spots.Length == 0 || catalog == null) return null;
            if (walls != null) return Stand(root, spots, catalog, walls);
            using (var own = new AgainstWalls(root.Find("Structure"))) return Stand(root, spots, catalog, own);
        }

        private static Transform Stand(Transform root, DecorSpot[] spots, DecorCatalog catalog, AgainstWalls walls)
        {
            var parent = new GameObject("Decor").transform;
            parent.SetParent(root, false);
            var resting = new List<Transform>();
            foreach (DecorSpot spot in spots)
            {
                if (!catalog.TryFind(spot.Id, out DecorEntry entry) || entry.Model == null) continue;
                var holder = new GameObject(spot.Id).transform;
                holder.SetParent(parent, false);
                holder.localPosition = spot.Rest ? new Vector3(spot.Position.x, 0f, spot.Position.z) : spot.Position;
                // Fitted square to the world, then turned: the fit measures world-aligned boxes, so a
                // piece set at 45 degrees was measured too wide and came out shrunk.
                holder.rotation = parent.rotation;
                GameObject model = ModelFit.Place(entry.Model, holder, entry.Measure, entry.Size, entry.Yaw,
                    string.IsNullOrEmpty(entry.Part) ? null : entry.Part, tilt: entry.Tilt);
                ModelFit.Sink(model, entry.Sink);
                ModelFit.Swap(model, entry.Swaps);
                ModelFit.SeeThroughCastsNoShadow(model);
                foreach (Collider c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                if (entry.Solid || entry.Underfoot > 0f)
                {
                    Bounds b = ModelFit.LocalBounds(holder, model);
                    // What is walked on carries things at its surface, not as high as its highest fold.
                    if (!entry.Solid) b.max = new Vector3(b.max.x, b.min.y + entry.Underfoot, b.max.z);
                    var box = holder.gameObject.AddComponent<BoxCollider>();
                    box.center = b.center;
                    box.size = b.size;
                }
                FireHolder.Kindle(model, holder, entry.Fire, catalog.CullDistance, parent.childCount * 7.3f);
                holder.localRotation = Quaternion.Euler(0f, spot.Yaw, 0f);
                if (spot.AgainstWall && entry.Fire.Lumens <= 0f) walls.Back(holder, model);
                else if (spot.InCorner && entry.Fire.Lumens <= 0f) walls.IntoCorner(holder, model);
                holder.gameObject.AddComponent<DistanceCull>().Configure(catalog.CullDistance);
                if (spot.Rest) resting.Add(holder);
            }
            foreach (Transform thing in resting) thing.position = walls.Follow(thing.position);
            if (resting.Count > 0) SetDown(parent, resting);
            return parent;
        }

        // Sets each of the "resting" things down on what is under it: the surface of a piece itself, not the box round it
        // that blocks the way. That box is as high as the piece's highest part, so what was set on a bench with a back, or
        // on a table with a raised rim, hung in the air. A thing on a sloping top lies along it.
        private static void SetDown(Transform parent, List<Transform> resting)
        {
            var surfaces = new List<Collider>();
            var boxes = new List<Collider>();
            foreach (Transform piece in parent)
            {
                if (resting.Contains(piece)) continue;
                foreach (MeshFilter part in piece.GetComponentsInChildren<MeshFilter>(false))
                {
                    if (part.sharedMesh == null || !part.TryGetComponent(out Renderer shown) || !resting.Exists(r => IsOver(r.position, shown.bounds))) continue;
                    var surface = part.gameObject.AddComponent<MeshCollider>();
                    surface.sharedMesh = part.sharedMesh;
                    surfaces.Add(surface);
                }
                if (!piece.TryGetComponent(out BoxCollider box)) continue;
                box.enabled = false;
                boxes.Add(box);
            }
            Physics.SyncTransforms();
            foreach (Transform thing in resting)
            {
                Vector3 from = thing.position + parent.up * RestProbeHeight;
                if (!Physics.Raycast(from, -parent.up, out RaycastHit hit, RestProbeHeight + 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                thing.position = hit.point;
                float slope = Vector3.Angle(parent.up, hit.normal);
                if (slope > SlopeFrom && slope < SlopeTo) thing.rotation = Quaternion.FromToRotation(parent.up, hit.normal) * thing.rotation;
            }
            foreach (Collider c in surfaces) Object.DestroyImmediate(c);
            foreach (Collider c in boxes) c.enabled = true;
        }

        private static bool IsOver(Vector3 at, Bounds b) => Mathf.Abs(at.x - b.center.x) <= b.extents.x && Mathf.Abs(at.z - b.center.z) <= b.extents.z;
    }
}
