using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Sits things that hang on a wall (pictures, mirrors, wall loot) flat against the wall behind
    /// them. On a timber-framed wall they go on the plaster between two timbers when they fit
    /// there, and on the faces of the timbers when they do not.
    /// </summary>
    public static class WallHang
    {
        /// <summary>Air left between a piece's back and what it hangs on, metres.</summary>
        public const float Gap = 0.004f;
        /// <summary>Clearance kept to the timbers either side of a piece, metres.</summary>
        public const float Margin = 0.03f;
        /// <summary>The farthest a piece is moved along its wall to clear the timbers, metres.</summary>
        public const float Reach = 1.2f;
        /// <summary>How far in front of or inside a wall a piece may start and still be hung on it, metres.</summary>
        public const float Search = 0.6f;
        /// <summary>The deepest thing that counts as hanging on a wall, metres.</summary>
        public const float MaxDepth = 0.16f;
        /// <summary>The lowest a hanging thing's bottom edge may be, metres.</summary>
        public const float MinHeight = 0.5f;

        // How the ids of the furniture that hangs on walls begin.
        private static readonly string[] Hung = { "frame_", "mirror", "cloth_", "wall_shield", "trophy" };

        /// <summary>True for the furniture that hangs on a wall, by its id in the decor catalogue: pictures, mirrors, cloths, shields.</summary>
        public static bool IsHung(string id)
        {
            foreach (string start in Hung)
                if (id != null && id.StartsWith(start, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>
        /// The place nearest to <paramref name="centre"/> at which a piece <paramref name="width"/> wide
        /// clears every timber (x = where it starts along the wall, y = where it ends) by
        /// <paramref name="margin"/>. False when a timber crosses the piece and no gap between two
        /// timbers within <paramref name="reach"/> is wide enough; <paramref name="settled"/> is then
        /// <paramref name="centre"/>.
        /// </summary>
        public static bool Between(float centre, float width, IReadOnlyList<Vector2> timbers, float margin, float reach, out float settled)
        {
            settled = centre;
            float half = width * 0.5f + margin;
            bool crossed = false;
            if (timbers != null)
                foreach (Vector2 t in timbers)
                    if (t.y > centre - half && t.x < centre + half) { crossed = true; break; }
            if (!crossed) return true;

            // Timbers that touch or overlap count as one.
            var sorted = new List<Vector2>(timbers);
            sorted.Sort((a, b) => a.x.CompareTo(b.x));
            var runs = new List<Vector2>();
            foreach (Vector2 t in sorted)
            {
                if (runs.Count > 0 && t.x <= runs[runs.Count - 1].y)
                    runs[runs.Count - 1] = new Vector2(runs[runs.Count - 1].x, Mathf.Max(runs[runs.Count - 1].y, t.y));
                else
                    runs.Add(t);
            }

            // Only the gaps between two timbers: past the last one is a corner or a doorway.
            bool found = false;
            float best = float.MaxValue;
            for (int i = 0; i + 1 < runs.Count; i++)
            {
                float lo = runs[i].y + half, hi = runs[i + 1].x - half;
                if (lo > hi) continue;
                float place = Mathf.Clamp(centre, lo, hi);
                float moved = Mathf.Abs(place - centre);
                if (moved > reach || moved >= best) continue;
                best = moved;
                settled = place;
                found = true;
            }
            return found;
        }

        /// <summary>
        /// True when <paramref name="piece"/> is something that hangs on a wall: shallow front to
        /// back and clear of the floor.
        /// </summary>
        public static bool Hangs(Transform piece)
        {
            if (piece == null || !TryBounds(piece, out Bounds b)) return false;
            Vector3 back = Back(piece);
            return Along(b.size, back) <= MaxDepth && b.min.y >= MinHeight;
        }

        /// <summary>
        /// Moves <paramref name="piece"/> (its back is the side it faces away from) onto the wall
        /// behind it: clear of the timbers that stand on that wall, with its back to the plaster,
        /// when a gap between them is wide enough; otherwise with its back to the timbers' faces.
        /// Returns false, moving nothing, when none of <paramref name="walls"/> lies behind it.
        /// </summary>
        public static bool Settle(Transform piece, IReadOnlyList<Bounds> walls, IReadOnlyList<Bounds> timbers)
        {
            if (piece == null || walls == null || !TryBounds(piece, out Bounds b)) return false;
            Vector3 back = Back(piece);
            var line = new Vector3(Mathf.Abs(back.z), 0f, Mathf.Abs(back.x));   // the way the wall runs
            float pieceBack = Vector3.Dot(b.center, back) + Along(b.extents, back);
            float centre = Vector3.Dot(b.center, line), halfWidth = Along(b.extents, line);

            // The wall: the nearest face behind (or just around) the piece's back that spans it.
            bool any = false;
            float face = 0f, nearest = float.MaxValue;
            foreach (Bounds w in walls)
            {
                if (w.max.y <= b.min.y || w.min.y >= b.max.y) continue;
                float lo = Vector3.Dot(w.center, line) - Along(w.extents, line), hi = Vector3.Dot(w.center, line) + Along(w.extents, line);
                if (Mathf.Min(hi, centre + halfWidth) - Mathf.Max(lo, centre - halfWidth) < halfWidth) continue;
                float f = Vector3.Dot(w.center, back) - Along(w.extents, back);
                float off = Mathf.Abs(f - pieceBack);
                if (off > Search || off >= nearest) continue;
                nearest = off;
                face = f;
                any = true;
            }
            if (!any) return false;

            // The timbers standing on that face, at the piece's height.
            var spans = new List<Vector2>();
            var fronts = new List<float>();
            if (timbers != null)
                foreach (Bounds t in timbers)
                {
                    if (t.max.y <= b.min.y + 0.01f || t.min.y >= b.max.y - 0.01f) continue;
                    float tBack = Vector3.Dot(t.center, back) + Along(t.extents, back);
                    if (Mathf.Abs(tBack - face) > 0.03f) continue;
                    float c = Vector3.Dot(t.center, line), e = Along(t.extents, line);
                    spans.Add(new Vector2(c - e, c + e));
                    fronts.Add(tBack - 2f * Along(t.extents, back));
                }

            float target;
            if (Between(centre, halfWidth * 2f, spans, Margin, Reach, out float settled))
                target = face - Gap;
            else
            {
                // No room between the timbers: hang on the faces of the ones behind it.
                settled = centre;
                float front = face;
                for (int i = 0; i < spans.Count; i++)
                    if (spans[i].y > centre - halfWidth && spans[i].x < centre + halfWidth) front = Mathf.Min(front, fronts[i]);
                target = front - Gap;
            }
            piece.position += back * (target - pieceBack) + line * (settled - centre);
            return true;
        }

        /// <summary>The world bounds of everything <paramref name="piece"/> draws. False when it draws nothing.</summary>
        public static bool TryBounds(Transform piece, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (Renderer r in piece.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (!any) bounds = r.bounds;
                else bounds.Encapsulate(r.bounds);
                any = true;
            }
            return any;
        }

        // The level, axis-straight direction from a piece to the wall behind it.
        private static Vector3 Back(Transform piece)
        {
            Vector3 f = piece.forward;
            return Mathf.Abs(f.x) > Mathf.Abs(f.z) ? new Vector3(-Mathf.Sign(f.x), 0f, 0f) : new Vector3(0f, 0f, -Mathf.Sign(f.z));
        }

        // The size of a box along a level axis.
        private static float Along(Vector3 size, Vector3 axis) => Mathf.Abs(axis.x) * size.x + Mathf.Abs(axis.z) * size.z;
    }
}
