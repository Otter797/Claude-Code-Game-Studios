using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// No two walls, floors or beams of different stuff lie in one plane where that can be seen: they show through each other
    /// there, and flicker as one walks. The yard's stone walls ended exactly in the plane of the Great Hall's plaster, so a
    /// strip of rubble stood beside its torches, and every rail lay in one plane with every stud it crossed (model audit,
    /// 2026-12-25). Nor does anything stand a hair above what it rests on: light gets into such a slit and draws a bright line.
    /// These are the maps as they are built.
    /// </summary>
    public sealed class FlushFacesTests
    {
        // How near to one plane two faces must lie, and how wide a patch they must share, metres.
        private const float Flush = 0.002f, Shared = 0.02f;
        private const int Looks = 3;   // places looked at along each side of a shared patch
        // A gap at least this high and at most that is a slit, metres; anything higher is meant.
        private const float SlitFrom = 0.0005f, SlitTo = 0.015f;
        private const float SlitStep = 0.5f;   // how far apart the places looked at along a slit are, metres

        private struct Face
        {
            public Renderer Of;
            public Material Stuff;
            public float Plane;
            public Rect Area;
        }

        [TestCase("AshfordManorGreybox", "ManorConfig", 1000)]
        [TestCase("UndercityGreybox", "UndercityLayout", 1)]
        public void NoTwoStuffs_LieInOnePlane_WhereItIsSeen(string map, string layout, int atLeast)
        {
            var built = new BuiltBlocks(map, layout);
            try
            {
                List<Renderer> square = built.All.Where(r => Square(r.transform)).ToList();
                Assert.GreaterOrEqual(square.Count, atLeast, "blocks looked at");
                var wrong = new List<string>();
                for (int axis = 0; axis < 3; axis++)
                    foreach (int side in new[] { -1, 1 })
                        wrong.AddRange(Clashes(built, square, axis, side));
                Assert.IsEmpty(wrong, $"{wrong.Count} patches where two show through each other:\n" + string.Join("\n", wrong));
            }
            finally
            {
                built.Close();
            }
        }

        [TestCase("AshfordManorGreybox", "ManorConfig", 1000)]
        [TestCase("UndercityGreybox", "UndercityLayout", 1)]
        public void NothingStandsAHairAbove_WhatItRestsOn(string map, string layout, int atLeast)
        {
            var built = new BuiltBlocks(map, layout);
            try
            {
                List<Bounds> square = built.All.Where(r => Square(r.transform)).Select(r => r.bounds).ToList();
                List<string> names = built.All.Where(r => Square(r.transform)).Select(r => r.name).ToList();
                Assert.GreaterOrEqual(square.Count, atLeast, "blocks looked at");
                var wrong = new List<string>();
                for (int over = 0; over < square.Count; over++)
                    for (int under = 0; under < square.Count; under++)
                    {
                        Bounds a = square[over], b = square[under];
                        float gap = a.min.y - b.max.y;
                        if (gap < SlitFrom || gap > SlitTo) continue;
                        Rect both = Rect.MinMaxRect(Mathf.Max(a.min.x, b.min.x), Mathf.Max(a.min.z, b.min.z), Mathf.Min(a.max.x, b.max.x), Mathf.Min(a.max.z, b.max.z));
                        if (both.width < Shared || both.height < Shared || !Open(built, both, b.max.y + gap * 0.5f, gap, out Vector3 at)) continue;
                        wrong.Add($"{names[over]} over {names[under]} at {at}: a slit of {gap * 1000f:0} mm");
                    }
                Assert.IsEmpty(wrong, $"{wrong.Count} slits in sight:\n" + string.Join("\n", wrong));
            }
            finally
            {
                built.Close();
            }
        }

        // Whether one can look into a slit of this outline somewhere along its rim.
        private static bool Open(BuiltBlocks built, Rect outline, float height, float gap, out Vector3 at)
        {
            foreach (Vector3 way in new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward })
            {
                bool alongZ = way.x != 0f;
                float length = alongZ ? outline.height : outline.width;
                int looks = Mathf.Max(1, Mathf.CeilToInt(length / SlitStep));
                for (int i = 0; i < looks; i++)
                {
                    float share = (i + 0.5f) / looks;
                    at = alongZ
                        ? new Vector3(way.x < 0f ? outline.xMin : outline.xMax, height, Mathf.Lerp(outline.yMin, outline.yMax, share))
                        : new Vector3(Mathf.Lerp(outline.xMin, outline.xMax, share), height, way.z < 0f ? outline.yMin : outline.yMax);
                    if (!Physics.CheckSphere(at - way * 0.005f, gap * 0.1f, ~0, QueryTriggerInteraction.Ignore) && built.InSight(at, way)) return true;
                }
            }
            at = default;
            return false;
        }

        // Whether it stands square to the world, so that its box is exactly what is drawn.
        private static bool Square(Transform t)
        {
            foreach (Vector3 axis in new[] { t.right, t.up })
                if (Mathf.Max(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z)) < 0.99999f) return false;
            return true;
        }

        private static IEnumerable<string> Clashes(BuiltBlocks built, List<Renderer> blocks, int axis, int side)
        {
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            Vector3 normal = Vector3.zero;
            normal[axis] = side;
            List<Face> faces = blocks.Select(r => new Face
            {
                Of = r,
                Stuff = BuiltBlocks.On(r, axis),
                Plane = r.bounds.center[axis] + side * r.bounds.extents[axis],
                Area = Rect.MinMaxRect(r.bounds.min[u], r.bounds.min[v], r.bounds.max[u], r.bounds.max[v]),
            }).OrderBy(f => f.Plane).ToList();
            for (int i = 0; i < faces.Count; i++)
                for (int j = i + 1; j < faces.Count && faces[j].Plane - faces[i].Plane < Flush; j++)
                {
                    Face a = faces[i], b = faces[j];
                    if (a.Stuff == b.Stuff) continue;
                    Rect both = Rect.MinMaxRect(Mathf.Max(a.Area.xMin, b.Area.xMin), Mathf.Max(a.Area.yMin, b.Area.yMin),
                        Mathf.Min(a.Area.xMax, b.Area.xMax), Mathf.Min(a.Area.yMax, b.Area.yMax));
                    if (both.width < Shared || both.height < Shared || !Seen(built, both, a.Plane, axis, u, v, normal)) continue;
                    var at = new Vector3 { [axis] = a.Plane, [u] = both.center.x, [v] = both.center.y };
                    yield return $"{a.Of.name} ({a.Stuff.name}) and {b.Of.name} ({b.Stuff.name}) at {at}, facing {(side > 0 ? "+" : "-")}{"xyz"[axis]}: {both.width:0.00} by {both.height:0.00} m";
                }
        }

        private static bool Seen(BuiltBlocks built, Rect patch, float plane, int axis, int u, int v, Vector3 normal)
        {
            for (int i = 0; i < Looks; i++)
                for (int j = 0; j < Looks; j++)
                    if (built.InSight(new Vector3 { [axis] = plane, [u] = Mathf.Lerp(patch.xMin, patch.xMax, (i + 0.5f) / Looks), [v] = Mathf.Lerp(patch.yMin, patch.yMax, (j + 0.5f) / Looks) }, normal))
                        return true;
            return false;
        }
    }
}
