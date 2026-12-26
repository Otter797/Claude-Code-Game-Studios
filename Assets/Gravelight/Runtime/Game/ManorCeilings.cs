using System;
using System.Collections.Generic;
using Gravelight.Config;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Gravelight.Game
{
    /// <summary>
    /// Ceilings for the manor's rooms, each in the style its <see cref="RoomCeiling"/> names: timber
    /// joists, beams or coffers, plaster panels, or stone barrel and groin vaults. A ceiling starts at
    /// the top of the kit wall's curved brick (or the wall top when the walls are plain) and spans the
    /// room inside it. Over every ceiling a roof (a slab, and walls up to it where a vault rises above
    /// the walls) keeps the moonlight out. Everything for one room hangs under "Roof_&lt;room&gt;", which
    /// the map tour hides to see the plan.
    /// </summary>
    public static class ManorCeilings
    {
        private const float PlankThickness = 0.08f;
        private const float RoofThickness = 0.3f;
        private const float RoofClearance = 0.12f;
        // Timber reaches this far past the ceiling's edge, under the wall plate, so no seam shows.
        private const float TimberTuck = 0.15f;
        // The old flat roof stands this far inside the faces of the walls, metres: the city hides it behind an upper storey, which must not lie in one plane with it.
        internal const float RoofInset = 0.02f;
        private const int ArchSegments = 24;
        // A hall's girders, and the bolsters that lie on its piers to carry them: how wide and how deep, metres; and how long a bolster is.
        private const float GirderWide = 0.45f, GirderDeep = 0.5f, BolsterWide = 0.5f, BolsterDeep = 0.28f, BolsterLong = 1.9f;
        // How far the panels of a coffered or a plastered ceiling lie over the walls' top, and what a vault rises at the least, metres.
        private const float PanelsUp = 0.3f, LeastRise = 0.2f;

        /// <summary>The shape of every vault arch: 1 at the crown (a = 0), 0 at the springing (|a| = 1).</summary>
        /// <param name="a">Distance from the crown as a fraction of the half-span.</param>
        /// <param name="fullness">0.1 is a shallow segment of a circle; 1 is a half ellipse.</param>
        public static float ArchShape(float a, float fullness)
        {
            a = Mathf.Clamp01(Mathf.Abs(a));
            float q = Mathf.Clamp(fullness, 0.05f, 1f);
            float r = (1f + q * q) / (2f * q);   // circle through (±1, 0) and (0, q)
            return Mathf.Clamp01((Mathf.Sqrt(Mathf.Max(0f, r * r - a * a)) - (r - q)) / q);
        }

        /// <summary>How high a pier at <paramref name="at"/> is, metres: up to the bolster under its room's girder, or to the ceiling where there is none.</summary>
        public static float PierTop(ManorConfig layout, Vector2 at)
        {
            foreach (ManorRoom room in layout.Rooms)
                if (Mathf.Abs(at.x - room.Center.x) <= room.Size.x * 0.5f && Mathf.Abs(at.y - room.Center.y) <= room.Size.y * 0.5f && layout.CeilingFor(room.Name).Style == CeilingStyle.Beams)
                    return layout.WallHeight - GirderDeep - BolsterDeep;
            return layout.WallHeight;
        }

        /// <summary>How high a room is where it is highest, metres: up to its boards, or to the crown of its vault.</summary>
        public static float Top(ManorConfig layout, ManorRoom room)
        {
            RoomCeiling c = layout.CeilingFor(room.Name);
            switch (c.Style)
            {
                case CeilingStyle.Barrel:
                case CeilingStyle.Groin: return layout.WallHeight + Mathf.Max(LeastRise, c.Rise);
                case CeilingStyle.Coffered:
                case CeilingStyle.Plaster: return layout.WallHeight + PanelsUp;
                default: return layout.WallHeight;
            }
        }

        /// <summary>The room's ceiling outline: its half-size inside the walls (and their cladding).</summary>
        public static Vector2 InnerHalf(ManorRoom room, float inset) =>
            new Vector2(Mathf.Max(0.5f, room.Size.x * 0.5f - inset), Mathf.Max(0.5f, room.Size.y * 0.5f - inset));

        /// <summary>
        /// Builds every room's ceiling and roof under <paramref name="parent"/>. Rooms in
        /// <paramref name="openRooms"/> stay open to the sky.
        /// </summary>
        /// <param name="inset">From a wall's centre line to where the ceiling starts, metres.</param>
        /// <param name="spring">Height the ceiling starts at, metres.</param>
        public static void Build(Transform parent, ManorConfig layout, string[] openRooms, ArenaMaterials m, float inset, float spring)
        {
            foreach (ManorRoom room in layout.Rooms)
            {
                if (openRooms != null && Array.IndexOf(openRooms, room.Name) >= 0) continue;
                BuildRoom(parent, layout, room, layout.CeilingFor(room.Name), m, inset, spring);
            }
        }

        /// <summary>Builds one room's ceiling and the roof over it; returns the room's root.</summary>
        public static Transform BuildRoom(Transform parent, ManorConfig layout, ManorRoom room, RoomCeiling ceiling, ArenaMaterials m, float inset, float spring)
        {
            var root = new GameObject("Roof_" + room.Name).transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(room.Center.x, 0f, room.Center.y);
            Vector2 half = InnerHalf(room, inset);
            // Over walls of stone the ribs are of their dressed stone, and come down on corbels.
            Material dressed = !layout.IsStone(room.Name, out bool pale) ? null : pale && m.PaleDressedStone != null ? m.PaleDressedStone : m.DressedStone;

            float top;
            switch (ceiling.Style)
            {
                case CeilingStyle.Barrel:
                    top = Barrel(root, half, spring, ceiling, layout.VaultFullness, m, dressed);
                    break;
                case CeilingStyle.Groin:
                    top = Groin(root, half, spring, ceiling, layout.VaultFullness, m, dressed);
                    break;
                default:
                    top = Timber(root, layout, room, half, spring, ceiling, m);
                    break;
            }
            BuildRoof(root, layout, room, top + RoofClearance, m);
            return root;
        }

        // ---------------------------------------------------------------- timber

        private static float Timber(Transform root, ManorConfig layout, ManorRoom room, Vector2 half, float spring, RoomCeiling c, ArenaMaterials m)
        {
            Timbers.Wood wood = Timbers.Beams(m);
            Material boardMat = m.CeilingBoards != null ? m.CeilingBoards : wood.Level;
            Material panels = c.Style == CeilingStyle.Plaster && m.Plaster != null ? m.Plaster : boardMat;
            bool alongX = half.x >= half.y;   // the room's length
            float spacing = Mathf.Max(0.3f, c.Spacing);
            float spanX = half.x * 2f + TimberTuck * 2f, spanZ = half.y * 2f + TimberTuck * 2f;

            // Coffers and plaster panels sit up between their ribs; other ceilings lie on their beams.
            float boards = c.Style == CeilingStyle.Coffered || c.Style == CeilingStyle.Plaster ? spring + PanelsUp : spring;
            Box(root, "Boards", new Vector3(0f, boards + PlankThickness * 0.5f, 0f), new Vector3(spanX, PlankThickness, spanZ), panels);

            switch (c.Style)
            {
                case CeilingStyle.Joists:
                {
                    // Close joists across the room, one summer beam down its length.
                    var joist = new Vector2(0.14f, 0.2f);
                    foreach (float at in Positions(alongX ? half.x : half.y, spacing))
                        Beam(root, "Joist", alongX, at, alongX ? spanZ : spanX, joist, boards, wood, across: true);
                    Beam(root, "SummerBeam", alongX, 0f, alongX ? spanX : spanZ, new Vector2(0.32f, 0.36f), boards, wood, across: false);
                    break;
                }
                case CeilingStyle.Beams:
                {
                    // Girders along the room's pillar lines (or down its middle), heavy beams across them.
                    var lines = new List<float>();
                    if (layout.Pillars != null)
                        foreach (Vector2 p in layout.Pillars)
                        {
                            Vector2 local = p - room.Center;
                            if (Mathf.Abs(local.x) > half.x || Mathf.Abs(local.y) > half.y) continue;
                            float line = alongX ? local.y : local.x;
                            if (!lines.Exists(l => Mathf.Abs(l - line) < 0.5f)) lines.Add(line);
                            Bolster(root, alongX, local, boards - GirderDeep, wood);
                        }
                    if (lines.Count == 0) lines.Add(0f);
                    foreach (float line in lines)
                        Beam(root, "Girder", alongX, line, alongX ? spanX : spanZ, new Vector2(GirderWide, GirderDeep), boards, wood, across: false);
                    foreach (float at in Positions(alongX ? half.x : half.y, spacing))
                        Beam(root, "Beam", alongX, at, alongX ? spanZ : spanX, new Vector2(0.28f, 0.32f), boards, wood, across: true);
                    break;
                }
                default:
                {
                    // Coffered and plaster: a grid of ribs both ways, hanging from the raised boards to the springing.
                    // One way they hang a hair lower than the other, and run through where the two cross.
                    var rib = new Vector2(0.2f, boards - spring + 0.18f);
                    foreach (float x in Positions(half.x, spacing, edges: true))
                        Beam(root, "RibX", alongX: true, x, spanZ, rib, boards, wood, across: true);
                    foreach (float z in Positions(half.y, spacing, edges: true))
                        Beam(root, "RibZ", alongX: true, z, spanX, rib - new Vector2(0f, 0.005f), boards, wood, across: false);
                    break;
                }
            }
            // A wall plate round the edge hides where the ceiling meets the brick.
            Frame(root, half, spring - 0.06f, new Vector2(0.36f, 0.22f), wood);
            return boards + PlankThickness;
        }

        // Evenly spaced positions from -half to +half, gap close to `spacing`, not on the edges unless asked.
        private static IEnumerable<float> Positions(float half, float spacing, bool edges = false)
        {
            int gaps = Mathf.Max(1, Mathf.RoundToInt(half * 2f / spacing));
            float step = half * 2f / gaps;
            for (int i = edges ? 0 : 1; i <= (edges ? gaps : gaps - 1); i++) yield return -half + i * step;
        }

        // A timber hung under the boards. `across` = it runs across the room's length (at a position along it).
        private static void Beam(Transform root, string name, bool alongX, float at, float length, Vector2 section, float boards, Timbers.Wood wood, bool across)
        {
            bool runsX = alongX != across;   // the room's length is X: beams across it run along Z
            Vector3 centre = runsX ? new Vector3(0f, boards - section.y * 0.5f, at) : new Vector3(at, boards - section.y * 0.5f, 0f);
            Vector3 size = runsX ? new Vector3(length, section.y, section.x) : new Vector3(section.x, section.y, length);
            Timbers.Lay(Box(root, name, centre, size, null).transform, wood);
        }

        // The short timber between a pier and the girder it carries, its ends cut to a round and a hollow. "top": where the girder lies on it.
        private static void Bolster(Transform root, bool alongX, Vector2 at, float top, Timbers.Wood wood)
        {
            // Half of its underside, from the middle out: how far along, how high (0 = its top), and the way it faces there.
            var under = new List<(Vector2 at, Vector2 facing)> { (new Vector2(0f, -BolsterDeep), Vector2.down), (new Vector2(0.6f, -BolsterDeep), Vector2.down) };
            const int parts = 8;
            const float round = 0.13f, hollow = 0.11f;
            for (int i = 0; i <= parts; i++)
            {
                float a = Mathf.Lerp(-90f, 0f, (float)i / parts) * Mathf.Deg2Rad;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                under.Add((new Vector2(0.6f, round - BolsterDeep) + way * round, way));
            }
            float step = round - BolsterDeep;
            under.Add((new Vector2(0.6f + round, step), Vector2.down));
            under.Add((new Vector2(0.76f, step), Vector2.down));
            for (int i = 0; i <= parts; i++)
            {
                float a = Mathf.Lerp(180f, 90f, (float)i / parts) * Mathf.Deg2Rad;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                under.Add((new Vector2(0.76f + hollow, step) + way * hollow, -way));
            }
            under.Add((new Vector2(0.76f + hollow, step + hollow), Vector2.down));
            under.Add((new Vector2(BolsterLong * 0.5f, step + hollow), Vector2.down));
            under.Add((new Vector2(BolsterLong * 0.5f, step + hollow), Vector2.right));
            under.Add((new Vector2(BolsterLong * 0.5f, 0f), Vector2.right));

            List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            List<int> sides = new List<int>(), level = new List<int>();
            Vector3 Turned(float along, float high, float across) => alongX ? new Vector3(along, high, across) : new Vector3(across, high, along);
            void Quad(List<int> corners, params (Vector3 at, Vector3 facing)[] of)
            {
                int first = points.Count;
                foreach ((Vector3 p, Vector3 facing) in of)
                {
                    points.Add(p);
                    normals.Add(facing.normalized);
                }
                for (int i = 1; i <= 2; i++)
                {
                    Vector3 normal = Vector3.Cross(of[i].at - of[0].at, of[i + 1].at - of[0].at);
                    if (normal.sqrMagnitude < 1e-14f) continue;
                    bool turned = Vector3.Dot(normal, of[0].facing + of[1].facing + of[2].facing + of[3].facing) < 0f;
                    corners.AddRange(new[] { first, first + (turned ? i + 1 : i), first + (turned ? i : i + 1) });
                }
            }
            const float worn = 0.012f, half = BolsterWide * 0.5f;
            foreach (float end in new[] { -1f, 1f })
                for (int k = 0; k + 1 < under.Count; k++)
                {
                    (Vector2 at, Vector2 facing) a = under[k], b = under[k + 1];
                    Vector3 Facing(Vector2 n) => Turned(end * n.x, n.y, 0f);
                    Quad(level, (Turned(end * a.at.x, a.at.y, worn - half), Facing(a.facing)), (Turned(end * a.at.x, a.at.y, half - worn), Facing(a.facing)),
                        (Turned(end * b.at.x, b.at.y, half - worn), Facing(b.facing)), (Turned(end * b.at.x, b.at.y, worn - half), Facing(b.facing)));
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector3 outward = Turned(0f, 0f, side);
                        Vector2 inA = a.at - a.facing * worn, inB = b.at - b.facing * worn;
                        // The worn edge, and the side from it up to the girder.
                        Quad(level, (Turned(end * a.at.x, a.at.y, side * (half - worn)), Facing(a.facing)), (Turned(end * b.at.x, b.at.y, side * (half - worn)), Facing(b.facing)),
                            (Turned(end * inB.x, inB.y, side * half), outward), (Turned(end * inA.x, inA.y, side * half), outward));
                        Quad(sides, (Turned(end * inA.x, inA.y, side * half), outward), (Turned(end * inB.x, inB.y, side * half), outward),
                            (Turned(end * inB.x, 0f, side * half), outward), (Turned(end * inA.x, 0f, side * half), outward));
                    }
                }
            var mesh = new Mesh { name = "Bolster", subMeshCount = 2 };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(sides, 0);
            mesh.SetTriangles(level, 1);
            mesh.RecalculateBounds();
            var go = new GameObject("Bolster") { isStatic = true };
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(at.x, top, at.y);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { wood.Level, alongX ? wood.Level : wood.Up };
        }

        // Round the edge of a ceiling: two run the whole way, and the other two stand between them.
        private static void Frame(Transform root, Vector2 half, float y, Vector2 section, Timbers.Wood wood)
        {
            float w = section.x, h = section.y;
            void Plate(string name, Vector3 at, Vector3 size) => Timbers.Lay(Box(root, name, at, size, null).transform, wood);
            Plate("Plate_N", new Vector3(0f, y, half.y), new Vector3(half.x * 2f + w, h, w));
            Plate("Plate_S", new Vector3(0f, y, -half.y), new Vector3(half.x * 2f + w, h, w));
            Plate("Plate_E", new Vector3(half.x, y, 0f), new Vector3(w, h, half.y * 2f - w));
            Plate("Plate_W", new Vector3(-half.x, y, 0f), new Vector3(w, h, half.y * 2f - w));
        }

        // ---------------------------------------------------------------- vaults

        private static float Barrel(Transform root, Vector2 half, float spring, RoomCeiling c, float fullness, ArenaMaterials m, Material dressed)
        {
            Material stone = m.Pillar;
            Material web = m.CeilingStone != null ? m.CeilingStone : stone;
            bool alongX = half.x >= half.y;
            float length = alongX ? half.x : half.y, span = alongX ? half.y : half.x;
            float rise = Mathf.Max(LeastRise, c.Rise);
            // Point on the vault at (along, across), in the room's frame.
            Vector3 At(float along, float across)
            {
                float y = spring + rise * ArchShape(across / span, fullness);
                return alongX ? new Vector3(along, y, across) : new Vector3(across, y, along);
            }

            var vault = new MeshBuilder();
            for (int i = 0; i < ArchSegments; i++)
            {
                float a0 = Mathf.Lerp(-span, span, i / (float)ArchSegments), a1 = Mathf.Lerp(-span, span, (i + 1) / (float)ArchSegments);
                vault.Quad(At(-length, a0), At(length, a0), At(length, a1), At(-length, a1), Vector3.down);
            }
            Surface(root, "Vault", vault, web, collide: true);

            // Lunette walls closing each end, and an arch rib on each.
            var ends = new MeshBuilder();
            foreach (float end in new[] { EndWallIn - length, length - EndWallIn })
            {
                Vector3 inward = alongX ? new Vector3(-Mathf.Sign(end), 0f, 0f) : new Vector3(0f, 0f, -Mathf.Sign(end));
                for (int i = 0; i < ArchSegments; i++)
                {
                    float a0 = Mathf.Lerp(-span, span, i / (float)ArchSegments), a1 = Mathf.Lerp(-span, span, (i + 1) / (float)ArchSegments);
                    Vector3 t0 = At(end, a0), t1 = At(end, a1);
                    ends.Quad(new Vector3(t0.x, spring, t0.z), new Vector3(t1.x, spring, t1.z), t1, t0, inward);
                }
            }
            Surface(root, "EndWalls", ends, web, collide: false);

            if (dressed != null)
            {
                Masonry arches = new Masonry(), corbels = new Masonry();
                int number = 0;
                foreach (float at in Positions(length, Mathf.Max(0.6f, c.Spacing), edges: true))
                {
                    Rib(arches, Curve(a => At(at, a), -span, span), spring, PlainRib, number);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector3 foot = At(at, side * span), along = alongX ? Vector3.right : Vector3.forward, room = alongX ? new Vector3(0f, 0f, -side) : new Vector3(-side, 0f, 0f);
                        foot.y = spring - CorniceDeep;
                        corbels.Run(Masonry.Straight(foot - along * (CorbelWide * 0.5f), along, room, Vector3.up), CorbelWide, CorbelWide, Corbel(1f), 700 + number++, ends: true);
                    }
                }
                arches.Put(root, "Ribs", dressed, ShadowCastingMode.TwoSided);
                corbels.Put(root, "Corbels", dressed);
                Cornice(root, half, spring, dressed);
                return spring + rise;
            }

            var ribs = new MeshBuilder();
            var section = new Vector2(0.34f, 0.2f);
            foreach (float at in Positions(length, Mathf.Max(0.6f, c.Spacing), edges: true))
                ribs.Sweep(Curve(a => At(at, a), -span, span), section, new Vector3(0f, spring - 20f, 0f));
            Surface(root, "Ribs", ribs, stone, collide: false);

            Frame(root, half, spring - 0.04f, new Vector2(0.42f, 0.2f), new Timbers.Wood(stone, stone));
            return spring + rise;
        }

        private static float Groin(Transform root, Vector2 half, float spring, RoomCeiling c, float fullness, ArenaMaterials m, Material dressed)
        {
            Material stone = m.Pillar;
            Material web = m.CeilingStone != null ? m.CeilingStone : stone;
            float rise = Mathf.Max(LeastRise, c.Rise);
            float Height(float x, float z) =>
                spring + rise * Mathf.Max(ArchShape(x / half.x, fullness), ArchShape(z / half.y, fullness));

            // Four triangular cells, one under each arch, meeting on the diagonals (the groins).
            var vault = new MeshBuilder();
            const int rows = 16, cols = 24;
            foreach (var (edge, alongEdge) in new[] { (Vector2.up, Vector2.right), (Vector2.down, Vector2.right), (Vector2.right, Vector2.up), (Vector2.left, Vector2.up) })
            {
                Vector3 P(int row, int col)
                {
                    float shrink = 1f - row / (float)rows;
                    float s = Mathf.Lerp(-1f, 1f, col / (float)cols) * shrink;
                    Vector2 p = Vector2.Scale(edge * shrink + alongEdge * s, half);
                    return new Vector3(p.x, Height(p.x, p.y), p.y);
                }
                for (int r = 0; r < rows; r++)
                for (int k = 0; k < cols; k++)
                    vault.Quad(P(r, k), P(r, k + 1), P(r + 1, k + 1), P(r + 1, k), Vector3.down);
            }
            Surface(root, "Vault", vault, web, collide: true);

            var walls = new MeshBuilder();
            var ribs = new MeshBuilder();
            var arches = new Masonry();
            int number = 0;
            var section = new Vector2(0.3f, 0.2f);
            Vector3 below = new Vector3(0f, spring - 20f, 0f);
            foreach (var (edge, alongEdge) in new[] { (Vector2.up, Vector2.right), (Vector2.down, Vector2.right), (Vector2.right, Vector2.up), (Vector2.left, Vector2.up) })
            {
                Vector3 OnEdge(float s)
                {
                    Vector2 p = Vector2.Scale(edge + alongEdge * s, half);
                    return new Vector3(p.x, Height(p.x, p.y), p.y);
                }
                Vector3 inward = new Vector3(-edge.x, 0f, -edge.y);
                for (int i = 0; i < ArchSegments; i++)
                {
                    Vector3 t0 = OnEdge(Mathf.Lerp(-1f, 1f, i / (float)ArchSegments)) + inward * EndWallIn, t1 = OnEdge(Mathf.Lerp(-1f, 1f, (i + 1) / (float)ArchSegments)) + inward * EndWallIn;
                    walls.Quad(new Vector3(t0.x, spring, t0.z), new Vector3(t1.x, spring, t1.z), t1, t0, inward);
                }
                if (dressed != null) Rib(arches, Curve(OnEdge, -1f, 1f), spring, PlainRib, number++);
                else ribs.Sweep(Curve(OnEdge, -1f, 1f), section, below);
            }
            // Diagonal ribs on the groins, from each corner to the crown.
            foreach (Vector2 corner in new[] { new Vector2(1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(-1f, -1f) })
            {
                List<Vector3> groin = Curve(t =>
                {
                    Vector2 p = Vector2.Scale(corner * (1f - t), half);
                    return new Vector3(p.x, Height(p.x, p.y), p.y);
                }, 0f, 1f);
                if (dressed != null) Rib(arches, groin, spring, RolledRib, number++);
                else ribs.Sweep(groin, section, below);
            }
            if (dressed != null)
            {
                Surface(root, "EndWalls", walls, web, collide: false);
                arches.Put(root, "Ribs", dressed, ShadowCastingMode.TwoSided);
                var corbels = new Masonry();
                foreach (Vector2 corner in new[] { new Vector2(1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(-1f, -1f) })
                {
                    // A quarter of a round one in each corner, for the three ribs that come down there.
                    Vector3 at = new Vector3(corner.x * half.x, spring - CorniceDeep, corner.y * half.y), one = new Vector3(-corner.x, 0f, 0f), other = new Vector3(0f, 0f, -corner.y);
                    corbels.Run(Masonry.Arc(at, one, other, 1f, Vector3.up), Mathf.PI * 0.5f, 1f, Corbel(1.9f, 1f), 800 + number++, curved: true, joints: false);
                }
                corbels.Put(root, "Corbels", dressed);
                var knob = new Masonry();
                knob.Run(Masonry.Arc(new Vector3(0f, spring + rise - 0.06f, 0f), Vector3.right, Vector3.forward, 1f, Vector3.up), Mathf.PI * 2f, 1f, RoundBoss(1f), 900, curved: true, joints: false);
                knob.Put(root, "Boss", dressed);
                Cornice(root, half, spring, dressed);
                return spring + rise;
            }
            Surface(root, "EndWalls", walls, web, collide: false);
            Surface(root, "Ribs", ribs, stone, collide: false);

            GameObject boss = Box(root, "Boss", new Vector3(0f, spring + rise - 0.12f, 0f), new Vector3(0.55f, 0.3f, 0.55f), stone);
            boss.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            Frame(root, half, spring - 0.04f, new Vector2(0.42f, 0.2f), new Timbers.Wood(stone, stone));
            return spring + rise;
        }

        // How far into the room the wall under a vault's end stands from the plane of the walls below, metres: that plane is also the back
        // of a higher house's wall beyond, and the two would show through each other. The rib and the cornice hide the step.
        private const float EndWallIn = 0.02f;
        // How far under the springing the cornice begins, how far out of the wall it stands, how much lower it is on two of the walls (in
        // the corners two of its faces would lie in one plane), how long its stones are, and how long those of a rib; metres.
        private const float CorniceDeep = 0.2f, CorniceOut = 0.2f, Hair = 0.006f, CorniceStone = 0.9f, RibStone = 0.52f;
        // How wide a corbel is, and how high, metres.
        private const float CorbelWide = 0.4f, CorbelHigh = 0.47f;

        private static Vector2 V(float x, float y) => new Vector2(x, y);

        // A rib under the curve, stone by stone.
        private static void Rib(Masonry stones, List<Vector3> under, float spring, List<Masonry.Point> outline, int number)
        {
            Func<float, Masonry.Place> line = Masonry.Curve(under, new Vector3(0f, spring - 20f, 0f), out float length);
            stones.Run(line, length, RibStone, outline, 600 + number, curved: true);
        }

        // A rib cut across, seen along it: its edges cut back; and a finer one, with a roll along its foot and a hollow on either side.
        private static readonly List<Masonry.Point> PlainRib = Masonry.Outline(Masonry.Flat(V(-0.17f, 0.03f), V(-0.17f, -0.125f)), Masonry.Flat(V(-0.17f, -0.125f), V(-0.1f, -0.2f)),
            Masonry.Flat(V(-0.1f, -0.2f), V(0.1f, -0.2f)), Masonry.Flat(V(0.1f, -0.2f), V(0.17f, -0.125f)), Masonry.Flat(V(0.17f, -0.125f), V(0.17f, 0.03f)));
        private static readonly List<Masonry.Point> RolledRib = Masonry.Outline(Masonry.Flat(V(-0.16f, 0.03f), V(-0.16f, -0.06f)), Masonry.Flat(V(-0.16f, -0.06f), V(-0.135f, -0.06f)),
            Masonry.Hollow(V(-0.135f, -0.13f), 0.07f, 0.07f, 90f, 0f, 5), Masonry.Roll(V(0f, -0.16f), 0.072f, 156f, 384f, 12),
            Masonry.Hollow(V(0.135f, -0.13f), 0.07f, 0.07f, 180f, 90f, 5), Masonry.Flat(V(0.135f, -0.06f), V(0.16f, -0.06f)), Masonry.Flat(V(0.16f, -0.06f), V(0.16f, 0.03f)));

        // A corbel cut across, seen along its wall: a roll at its foot, a hollow that opens upward, and the block the rib stands on. Its
        // top is at 0, and goes on up into the cornice. "from": what is measured out from the wall is measured from there on a round one.
        private static List<Masonry.Point> Corbel(float wider, float from = 0f)
        {
            Vector2 At(float off, float high) => V(off * wider - from, high);
            const float foot = -CorbelHigh;
            return Masonry.Outline(Masonry.Flat(At(0.015f, foot), At(0.035f, foot)), Lean(Masonry.Roll(V(0.035f, foot + 0.03f), 0.03f, -90f, 90f), wider, from), Masonry.Flat(At(0.035f, foot + 0.06f), At(0.045f, foot + 0.06f)),
                Lean(Masonry.Hollow(V(0.16f, foot + 0.06f), 0.115f, 0.25f, 180f, 90f, 8), wider, from), Masonry.Flat(At(0.16f, foot + 0.31f), At(0.178f, foot + 0.31f)), Masonry.Flat(At(0.178f, foot + 0.31f), At(0.178f, 0.12f)));
        }

        // The same outline, that many times further out.
        private static List<Masonry.Point> Lean(List<Masonry.Point> line, float wider, float from) =>
            line.ConvertAll(p => new Masonry.Point(V(p.At.x * wider - from, p.At.y), V(p.Facing.x / wider, p.Facing.y).normalized));

        // The boss where the ribs meet, from its middle out: a dome, a hollow and a roll. "from" as above.
        private static List<Masonry.Point> RoundBoss(float from) => Lean(Masonry.Outline(Masonry.Roll(V(0f, -0.13f), 0.13f, -90f, -10f, 8), Masonry.Flat(V(0.128f, -0.15f), V(0.15f, -0.15f)),
            Masonry.Hollow(V(0.15f, -0.19f), 0.05f, 0.04f, 90f, 20f, 4), Masonry.Roll(V(0.235f, -0.15f), 0.045f, -140f, 60f, 9), Masonry.Flat(V(0.258f, -0.111f), V(0.3f, -0.111f)), Masonry.Flat(V(0.3f, -0.111f), V(0.3f, 0.12f))), 1f, from);

        // The moulded course a vault springs from, round the room.
        private static void Cornice(Transform root, Vector2 half, float spring, Material dressed)
        {
            var stones = new Masonry();
            for (int side = 0; side < 4; side++)
            {
                Vector3 outward = Quaternion.Euler(0f, side * 90f, 0f) * Vector3.forward, along = Quaternion.Euler(0f, side * 90f, 0f) * Vector3.right;
                bool first = side % 2 == 0;
                float reach = first ? half.x : half.y, low = first ? 0f : -Hair;
                Vector3 from = outward * (first ? half.y : half.x) - along * reach + Vector3.up * (spring + low);
                stones.Run(Masonry.Straight(from, along, -outward, Vector3.up), reach * 2f, CorniceStone, Masonry.Outline(
                    Masonry.Flat(V(0.02f, -CorniceDeep), V(0.05f, -CorniceDeep)), Masonry.Flat(V(0.05f, -CorniceDeep), V(0.05f, -0.18f)), Masonry.Hollow(V(0.15f, -0.18f), 0.1f, 0.1f, 180f, 90f),
                    Masonry.Flat(V(0.15f, -0.08f), V(0.165f, -0.08f)), Masonry.Roll(V(0.165f, -0.055f), 0.025f, -90f, 90f), Masonry.Flat(V(0.165f, -0.03f), V(CorniceOut, -0.03f)),
                    Masonry.Flat(V(CorniceOut, -0.03f), V(CorniceOut, 0.045f)), Masonry.Flat(V(CorniceOut, 0.045f), V(-0.02f, 0.09f))), 500 + side);
            }
            stones.Put(root, "Cornice", dressed);
        }

        private static List<Vector3> Curve(Func<float, Vector3> at, float from, float to)
        {
            var points = new List<Vector3>(ArchSegments + 1);
            for (int i = 0; i <= ArchSegments; i++) points.Add(at(Mathf.Lerp(from, to, i / (float)ArchSegments)));
            return points;
        }

        // ---------------------------------------------------------------- roof

        // A slab over the room and, where the ceiling rises above the walls, walls up to it: the moon stays out.
        private static void BuildRoof(Transform root, ManorConfig layout, ManorRoom room, float bottom, ArenaMaterials m)
        {
            float t = layout.WallThickness - RoofInset * 2f;
            bottom = Mathf.Max(bottom, layout.WallHeight);
            GameObject slab = Box(root, "Slab", new Vector3(0f, bottom + RoofThickness * 0.5f, 0f), new Vector3(room.Size.x + t, RoofThickness, room.Size.y + t), m.Roof, collide: true);
            slab.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            float rise = bottom - layout.WallHeight;
            if (rise < 0.01f) return;
            float y = layout.WallHeight + rise * 0.5f;
            Vector2 h = room.Size * 0.5f;
            Box(root, "Parapet_N", new Vector3(0f, y, h.y), new Vector3(room.Size.x + t, rise, t), m.Wall);
            Box(root, "Parapet_S", new Vector3(0f, y, -h.y), new Vector3(room.Size.x + t, rise, t), m.Wall);
            Box(root, "Parapet_E", new Vector3(h.x, y, 0f), new Vector3(t, rise, room.Size.y + t), m.Wall);
            Box(root, "Parapet_W", new Vector3(-h.x, y, 0f), new Vector3(t, rise, room.Size.y + t), m.Wall);
        }

        // ---------------------------------------------------------------- pieces

        private static GameObject Box(Transform parent, string name, Vector3 at, Vector3 size, Material mat, bool collide = false)
        {
            GameObject go = ArenaBuilder.Primitive(PrimitiveType.Cube, name, parent, at, size, mat, collide);
            go.isStatic = true;
            return go;
        }

        private static void Surface(Transform root, string name, MeshBuilder builder, Material mat, bool collide)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.isStatic = true;
            Mesh mesh = builder.ToMesh(root.name + "_" + name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
            if (mat != null) renderer.sharedMaterial = mat;
            if (collide) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>Collects triangles facing a given way, and sweeps rib sections along curves.</summary>
        public sealed class MeshBuilder
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<int> _triangles = new List<int>();

            /// <summary>Vertices added so far.</summary>
            public IReadOnlyList<Vector3> Vertices => _vertices;

            /// <summary>A quad a-b-c-d (in order round its edge), turned to face <paramref name="facing"/>.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
                int i = _vertices.Count;
                _vertices.Add(a); _vertices.Add(b); _vertices.Add(c); _vertices.Add(d);
                if (Vector3.Dot(normal, facing) >= 0f) _triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                else _triangles.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }

            /// <summary>
            /// A rib under a vault: a <paramref name="section"/> (width, depth) swept along
            /// <paramref name="path"/>, hanging from the path toward <paramref name="toward"/>.
            /// Its underside and both sides are built (its top is inside the vault).
            /// </summary>
            public void Sweep(IList<Vector3> path, Vector2 section, Vector3 toward)
            {
                int n = path.Count;
                var left = new Vector3[n]; var right = new Vector3[n]; var lowLeft = new Vector3[n]; var lowRight = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    Vector3 tangent = (path[Mathf.Min(n - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                    Vector3 side = Vector3.Cross(Vector3.up, tangent);
                    if (side.sqrMagnitude < 1e-6f) side = Vector3.right;
                    side.Normalize();
                    Vector3 down = Vector3.Cross(side, tangent).normalized;
                    if (Vector3.Dot(down, toward - path[i]) < 0f) down = -down;
                    left[i] = path[i] - side * section.x * 0.5f - down * 0.02f;
                    right[i] = path[i] + side * section.x * 0.5f - down * 0.02f;
                    lowLeft[i] = left[i] + down * (section.y + 0.02f);
                    lowRight[i] = right[i] + down * (section.y + 0.02f);
                }
                for (int i = 0; i < n - 1; i++)
                {
                    Vector3 mid = (path[i] + path[i + 1]) * 0.5f;
                    Vector3 down = ((lowLeft[i] + lowRight[i]) * 0.5f - (left[i] + right[i]) * 0.5f).normalized;
                    Vector3 side = (right[i] - left[i]).normalized;
                    Quad(lowLeft[i], lowRight[i], lowRight[i + 1], lowLeft[i + 1], down);
                    Quad(left[i], lowLeft[i], lowLeft[i + 1], left[i + 1], -side);
                    Quad(right[i], lowRight[i], lowRight[i + 1], right[i + 1], side);
                    _ = mid;
                }
            }

            /// <summary>The mesh, with normals and bounds.</summary>
            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(_vertices);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
