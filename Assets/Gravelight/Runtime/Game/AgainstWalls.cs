using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.Game
{
    /// <summary>
    /// Stands a map's furniture, barrels and crates at its walls. A layout says which wall or corner a thing belongs to; how
    /// deep the thing is only its model knows, and by hand they came to stand up to a metre out in the room. What was to lie on
    /// a thing goes with it (<see cref="Follow"/>). For building maps, which happens in the editor: it goes by the walls as they
    /// are drawn, whose timbers and trims block nothing, and by the things' own shapes.
    /// </summary>
    public sealed class AgainstWalls : IDisposable
    {
        /// <summary>The air left between a thing and what it stands at, metres.</summary>
        public const float Air = 0.03f;

        // How far behind a thing its wall is looked for, and how far off the walls of the corner it stands in may be, metres.
        private const float Reach = 2f, CornerReach = 1.3f;
        // How far a thing steps aside of what keeps its one end off the wall, in what steps, and how much further back a metre aside must let it go.
        private const float Aside = 0.5f, Step = 0.05f, Worth = 0.3f;
        // What feels for a wall is a plate this thick, as wide and as high as the thing. It clears the floor by this much, and beside a thing that steps aside there is this much room.
        private const float Plate = 0.01f, FloorAir = 0.05f, Slack = 0.01f;

        private readonly struct Move
        {
            public readonly Matrix4x4 ToThing;
            public readonly Bounds Over;
            public readonly Vector3 By;

            public Move(Matrix4x4 toThing, Bounds over, Vector3 by)
            {
                ToThing = toThing;
                Over = over;
                By = by;
            }
        }

        private readonly Transform _structure;
        private readonly List<MeshFilter> _drawn = new List<MeshFilter>();
        private readonly List<Collider> _lent = new List<Collider>();
        private readonly List<Move> _moves = new List<Move>();

        /// <summary>For a map with these walls (its "Structure"); without one, whatever stands about is a wall.</summary>
        public AgainstWalls(Transform structure)
        {
            _structure = structure;
            if (structure == null) return;
            foreach (MeshRenderer r in structure.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.TryGetComponent(out MeshFilter shape) || shape.sharedMesh == null) continue;
                if (r.TryGetComponent(out Collider own) && own.enabled && !own.isTrigger) continue;
                _drawn.Add(shape);
            }
        }

        /// <summary>
        /// Moves a thing straight back until it stands against what is behind it. A jamb or a pier behind one end of it stops it
        /// too, unless half a metre aside there is room for it. With nothing behind it, it stays where it is.
        /// </summary>
        public void Back(Transform thing, GameObject model)
        {
            Bounds over = ModelFit.LocalBounds(thing, model);
            Matrix4x4 toThing = thing.worldToLocalMatrix;
            Vector3 from = thing.position;
            List<Collider> own = SwitchOff(thing);
            Push(thing, Corners(model), -thing.forward, Reach, Aside);
            own.ForEach(c => c.enabled = true);
            _moves.Add(new Move(toThing, over, thing.position - from));
        }

        /// <summary>Moves a thing that stands near a corner, or near one wall, up to each of those walls, whichever way it is turned.</summary>
        public void IntoCorner(Transform thing, GameObject model)
        {
            Bounds over = ModelFit.LocalBounds(thing, model);
            Matrix4x4 toThing = thing.worldToLocalMatrix;
            Vector3 from = thing.position;
            List<Collider> own = SwitchOff(thing);
            List<Vector3> corners = Corners(model);
            Quaternion square = _structure != null ? _structure.rotation : Quaternion.identity;
            var walls = new List<(float off, Vector3 way)>();
            foreach (Vector3 axis in new[] { Vector3.right, Vector3.forward })
            {
                (float off, Vector3 way) nearest = (CornerReach, Vector3.zero);
                foreach (float side in new[] { 1f, -1f })
                {
                    Vector3 way = square * axis * side;
                    float off = ToWall(corners, way);
                    if (off < nearest.off) nearest = (off, way);
                }
                if (nearest.way != Vector3.zero) walls.Add(nearest);
            }
            walls.Sort((a, b) => a.off.CompareTo(b.off));
            foreach ((float _, Vector3 way) in walls) Push(thing, corners, way, CornerReach, 0f);
            own.ForEach(c => c.enabled = true);
            _moves.Add(new Move(toThing, over, thing.position - from));
        }

        /// <summary>Where a thing belongs that was to be set down at <paramref name="at"/>: what stood there may have been moved, and it goes with that.</summary>
        public Vector3 Follow(Vector3 at)
        {
            for (int i = _moves.Count - 1; i >= 0; i--)
            {
                Vector3 local = _moves[i].ToThing.MultiplyPoint3x4(at) - _moves[i].Over.center;
                if (Mathf.Abs(local.x) <= _moves[i].Over.extents.x && Mathf.Abs(local.z) <= _moves[i].Over.extents.z) return at + _moves[i].By;
            }
            return at;
        }

        /// <summary>Takes back the colliders it lent the walls. <see cref="Follow"/> works on.</summary>
        public void Dispose()
        {
            foreach (Collider c in _lent)
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            _lent.Clear();
        }

        private void Push(Transform thing, List<Vector3> corners, Vector3 way, float reach, float aside)
        {
            Quaternion turn = Quaternion.LookRotation(way, Vector3.up);
            Bounds b = Seen(corners, turn);
            (Vector3 from, Vector3 half) = Feeler(b, turn);
            Lend(corners, reach);
            float best = 0f, back = 0f, step = 0f;
            for (int i = 0; ; i++)
            {
                // Nought, then a step to the one side, a step to the other, two steps...
                float s = (i + 1) / 2 * Step * (i % 2 == 1 ? 1f : -1f);
                if (Mathf.Abs(s) > aside + 0.001f) break;
                Vector3 at = from + turn * Vector3.right * s;
                Vector3 plate = half + (i > 0 ? Vector3.right * Slack : Vector3.zero);
                if (i > 0 && Physics.CheckBox(at, new Vector3(plate.x, half.y, Mathf.Max(b.extents.z - Slack, Plate)), turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                bool met = Physics.BoxCast(at, plate, way, out RaycastHit hit, turn, b.extents.z + reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (!met && i == 0) return;
                if (!met) continue;
                float found = hit.distance + half.z - b.extents.z - Air, worth = found - Worth * Mathf.Abs(s);
                if (i > 0 && worth <= best + Slack) continue;
                (best, back, step) = (worth, found, s);
            }
            Vector3 by = way * back + turn * Vector3.right * step;
            thing.position += by;
            for (int i = 0; i < corners.Count; i++) corners[i] += by;
        }

        // How far off the map's own wall is on one side, whatever stands between.
        private float ToWall(List<Vector3> corners, Vector3 way)
        {
            Quaternion turn = Quaternion.LookRotation(way, Vector3.up);
            Bounds b = Seen(corners, turn);
            (Vector3 from, Vector3 half) = Feeler(b, turn);
            Lend(corners, CornerReach);
            float off = float.MaxValue;
            foreach (RaycastHit hit in Physics.BoxCastAll(from, half, way, turn, b.extents.z + CornerReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.distance > 0f && (_structure == null || hit.collider.transform.IsChildOf(_structure))) off = Mathf.Min(off, hit.distance + half.z - b.extents.z);
            return off;
        }

        private (Vector3 from, Vector3 half) Feeler(Bounds b, Quaternion turn)
        {
            float floor = _structure != null ? _structure.position.y : 0f;
            float low = Mathf.Min(Mathf.Max(b.min.y, floor) + FloorAir, b.max.y - Plate);
            return (turn * new Vector3(b.center.x, (low + b.max.y) * 0.5f, b.center.z), new Vector3(b.extents.x, (b.max.y - low) * 0.5f, Plate * 0.5f));
        }

        // What is drawn of the walls near a thing, and has nothing to bump into, is lent a collider in its own shape.
        private void Lend(List<Vector3> corners, float reach)
        {
            Bounds near = Seen(corners, Quaternion.identity);
            near.Expand((reach + Aside) * 2f);
            for (int i = _drawn.Count - 1; i >= 0; i--)
            {
                if (!_drawn[i].GetComponent<Renderer>().bounds.Intersects(near)) continue;
                var surface = _drawn[i].gameObject.AddComponent<MeshCollider>();
                surface.sharedMesh = _drawn[i].sharedMesh;
                _lent.Add(surface);
                _drawn.RemoveAt(i);
            }
            Physics.SyncTransforms();
        }

        private static List<Collider> SwitchOff(Transform thing)
        {
            var own = new List<Collider>();
            foreach (Collider c in thing.GetComponentsInChildren<Collider>())
            {
                if (!c.enabled) continue;
                c.enabled = false;
                own.Add(c);
            }
            return own;
        }

        // Every corner of what shows of a model, in the world.
        private static List<Vector3> Corners(GameObject model)
        {
            var corners = new List<Vector3>();
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (r.TryGetComponent(out MeshFilter shape) && shape.sharedMesh != null && shape.sharedMesh.isReadable)
                {
                    foreach (Vector3 v in shape.sharedMesh.vertices) corners.Add(r.transform.TransformPoint(v));
                    continue;
                }
                Bounds b = r.bounds;
                for (int i = 0; i < 8; i++)
                    corners.Add(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)));
            }
            return corners;
        }

        // The box round them as one sees them looking that way: across, up, along.
        private static Bounds Seen(List<Vector3> corners, Quaternion turn)
        {
            if (corners.Count == 0) return default;
            Quaternion back = Quaternion.Inverse(turn);
            Vector3 least = Vector3.one * float.MaxValue, most = Vector3.one * float.MinValue;
            foreach (Vector3 corner in corners)
            {
                Vector3 at = back * corner;
                least = Vector3.Min(least, at);
                most = Vector3.Max(most, at);
            }
            var b = new Bounds();
            b.SetMinMax(least, most);
            return b;
        }
    }
}
