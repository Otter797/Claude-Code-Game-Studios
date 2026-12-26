using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The shield of the house, made entirely here: a knight's, of board and leather, bent round the body, painted with the arms
    /// the hall's cloths bear (see <see cref="HouseArms"/>) and knocked about; and a trophy of it hung over two crossed swords.
    /// Both hang on a wall: their backs are at z = 0 and their fronts look along +Z. (The swords are Poly Haven's antique estoc, CC0.)
    /// </summary>
    public static class HouseShield
    {
        /// <summary>The pieces' ids in the decor catalogue.</summary>
        public const string Shield = "wall_shield", Trophy = "trophy";
        /// <summary>Both of them.</summary>
        public static readonly string[] Ids = { Shield, Trophy };

        /// <summary>How high the shield is, and half how wide at its top, metres.</summary>
        public const float High = 0.7f, Half = 0.275f;

        // Raised whenever the picture's recipe, or a shape, below changes, so that they are made again.
        private const string PictureStamp = "house-shield-v1", ShapeStamp = "house-shield-shape-v3";
        private const string Materials = "Assets/Gravelight/Materials/Decor/";
        internal const string SwordPath = "Assets/Gravelight/Models/DecorPH/antique_estoc/antique_estoc_2k.gltf";
        private const int Size = 1024;
        private const float Rim = 0.008f, Belly = 0.06f, Straight = 0.44f;
        // How the swords lie: how far from upright, where they cross (from the pommel, metres), how far from the wall, and how much of their length is kept.
        private const float Slant = 42f, CrossAt = 0.72f, SwordsOff = 0.052f, SwordScale = 0.86f;

        /// <summary>Where a piece is saved.</summary>
        public static string PathOf(string id) => $"{MadeModel.Folder}/{id}.prefab";

        /// <summary>The piece called <paramref name="id"/>, made when missing or out of date. Null outside HDRP, or when the swords are not in the project.</summary>
        public static GameObject Build(string id, bool force = false)
        {
            Material board = Board(), iron = JawTrap.Iron();
            if (board == null || iron == null) return null;
            MeshFilter sword = null;
            if (id == Trophy)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(SwordPath);
                sword = model != null ? model.GetComponentInChildren<MeshFilter>(true) : null;
                if (sword == null) return null;
            }
            if (!force && MadeModel.IsMade(PathOf(id), ShapeStamp, out GameObject made)) return made;
            float off = id == Trophy ? SwordsOff + 0.012f : Rim;
            var parts = new List<MadeModel.Part>
            {
                new MadeModel.Part("Shield", MadeModel.Save(Face(), MadeModel.Folder + "/house_shield_mesh.asset"), new[] { board }, Vector3.forward * off, Quaternion.identity, Vector3.one),
                new MadeModel.Part("Rim", MadeModel.Save(Edge(), MadeModel.Folder + "/house_shield_rim.asset"), new[] { iron }, Vector3.forward * off, Quaternion.identity, Vector3.one),
            };
            if (sword != null)
            {
                Material[] steel = sword.GetComponent<Renderer>().sharedMaterials;
                Matrix4x4 own = sword.transform.localToWorldMatrix;   // its blade points up and its pommel is lowest. (The turn that stands it up is on the file's topmost object.)
                Bounds box = sword.sharedMesh.bounds;
                float low = float.MaxValue;
                foreach (float end in new[] { -1f, 1f }) low = Mathf.Min(low, own.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents, new Vector3(0f, 0f, end))).y);
                foreach (float side in new[] { 1f, -1f })
                {
                    // Points down, hilts up and outwards; they cross behind the middle of the shield, one just before the other.
                    Quaternion turn = Quaternion.AngleAxis(180f + side * Slant, Vector3.forward);
                    Vector3 cross = new Vector3(0f, High * 0.56f, SwordsOff + side * 0.004f), hold = Vector3.up * (low + CrossAt / SwordScale);
                    parts.Add(new MadeModel.Part(side > 0f ? "Sword_Left" : "Sword_Right", sword.sharedMesh, steel, cross - turn * hold * SwordScale, turn * own.rotation, own.lossyScale * SwordScale));
                }
            }
            return MadeModel.SavePrefab(PathOf(id), ShapeStamp, parts.ToArray());
        }

        // ---- The shape ----

        /// <summary>How far the shield reaches to either side, this high above its point.</summary>
        internal static float Reach(float y) => y >= Straight ? Half : Half * (1f - Mathf.Pow((Straight - y) / Straight, 1.75f));

        // How far it stands out, this far from its middle: it is bent round whoever carries it.
        private static float Bend(float x) => Belly * (1f - x * x / (Half * Half));

        // The heights at which it is cut into rows: closer where it narrows fastest.
        private static float RowAt(int row, int rows) => High * Mathf.Pow((float)row / rows, 1.35f);

        private static Mesh Face()
        {
            const int rows = 18, columns = 14;
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var picture = new List<Vector2>();
            var corners = new List<int>();
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= columns; i++)
                {
                    float y = RowAt(j, rows), x = Reach(y) * Mathf.Lerp(-1f, 1f, (float)i / columns);
                    points.Add(new Vector3(x, y, Bend(x)));
                    normals.Add(new Vector3(2f * Belly * x / (Half * Half), 0f, 1f).normalized);
                    picture.Add(new Vector2(0.5f - x / High, y / High));   // seen from the front, +x is to the left
                    if (j == 0 || i == 0) continue;
                    int d = points.Count - 1, c = d - 1, b = d - columns - 1, a = b - 1;
                    if (j > 1) corners.AddRange(new[] { a, b, c });   // the lowest row is its point
                    corners.AddRange(new[] { b, d, c });
                }
            var mesh = new Mesh { name = "house_shield" };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, picture);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh Edge()
        {
            const int rows = 18, across = 8;
            var line = new List<Vector3>();
            void Add(float x, float y) => line.Add(new Vector3(x, y, Bend(x)));
            for (int j = 0; j <= rows; j++) Add(Reach(RowAt(j, rows)), RowAt(j, rows));
            for (int i = 1; i < across; i++) Add(Mathf.Lerp(Half, -Half, (float)i / across), High);
            for (int j = rows; j >= 0; j--) Add(-Reach(RowAt(j, rows)), RowAt(j, rows));
            var pen = new MeshPen();
            pen.Tube(line, line.ConvertAll(_ => Rim), 8);
            return pen.ToMesh("house_shield_rim");
        }

        // ---- The picture ----

        private static Material Board()
        {
            StrokeSheet gold = null, rim = null, hurt = null;
            (Color32, Color32, float) Paint(float u, float v)
            {
                if (gold == null)
                {
                    List<HouseArms.Stroke> arms = HouseArms.Tree(new Vector2(High * 0.5f, High * 0.61f), 0.235f);
                    (gold, rim, hurt) = (HouseArms.Ink(arms, Size, High), HouseArms.Ink(arms, Size, High, 0.0022f), Blows());
                }
                return At(u * High, v * High, gold.At(u, v), rim.At(u, v), hurt.At(u, v));
            }
            return MadeSurface.Build(Materials + "House_Shield.mat", MadeModel.Folder + "/house_shield", PictureStamp, Paint, Size, Size, Vector2.one * High, TextureWrapMode.Clamp, twoSided: true, squeezed: true);
        }

        // Cuts and scrapes, most of them slanting the way a right-handed man strikes.
        private static StrokeSheet Blows()
        {
            var chance = new System.Random(4417);
            float Some(float from, float to) => Mathf.Lerp(from, to, (float)chance.NextDouble());
            var sheet = new StrokeSheet(Size, false);
            for (int i = 0; i < 46; i++)
            {
                float heading = (chance.NextDouble() < 0.7 ? Some(28f, 66f) : Some(-70f, 10f)) * Mathf.Deg2Rad, length = Some(0.02f, 0.14f), deep = Some(0.35f, 1f);
                Vector2 middle = new Vector2(Some(0.12f, 0.88f), Some(0.12f, 0.98f)), half = new Vector2(Mathf.Cos(heading), Mathf.Sin(heading)) * length * 0.5f;
                sheet.Line(middle - half, middle, new Vector2(0.3f, 0.5f + 1.8f * deep), new Vector2(0.4f, 1f) * deep);
                sheet.Line(middle, middle + half, new Vector2(0.5f + 1.8f * deep, 0.3f), new Vector2(1f, 0.4f) * deep);
            }
            return sheet;
        }

        // The shield at a point, metres from the picture's lower left corner (the shield's point is in the middle of its lower edge).
        private static (Color32 colour, Color32 mask, float height) At(float x, float y, float gold, float rim, float hurt)
        {
            float off = Mathf.Abs(x - High * 0.5f), slope = y < Straight ? Mathf.Sqrt(1f + Mathf.Pow(Half * 1.75f / Straight * Mathf.Pow((Straight - y) / Straight, 0.75f), 2f)) : 1f;
            float inside = Mathf.Min((Reach(y) - off) / slope, High - y);
            float clouds = RingNoise.Layered(7.7f, x * 9f, y * 9f, 997, 997), grain = RingNoise.Layered(19.2f, x * 130f, y * 130f, 9973, 9973), cracks = RingNoise.Layered(28.4f, x * 60f, y * 9f, 997, 997);
            float border = 1f - Ramp(0.0009f, 0.0021f, Mathf.Abs(inside - 0.031f) - 0.0035f);
            gold = Mathf.Max(gold, border);
            rim = Mathf.Max(rim, 1f - Ramp(0.0009f, 0.0021f, Mathf.Abs(inside - 0.031f) - 0.0058f));

            Vector3 red = new Vector3(0.44f, 0.095f, 0.075f) * (0.86f + 0.3f * (clouds - 0.5f) + 0.16f * grain);
            Vector3 colour = Vector3.Lerp(red, new Vector3(0.09f, 0.05f, 0.04f), 0.8f * rim * (1f - gold));
            colour = Vector3.Lerp(colour, new Vector3(0.74f, 0.55f, 0.26f) * (0.82f + 0.36f * grain), gold);
            // The paint has come off along the edge, where it cracked, and where it was struck: first the pale ground shows, then the wood.
            float gone = Mathf.Max(Ramp(0.5f, 0.75f, hurt + 0.4f * (grain - 0.5f)), Mathf.Max(Ramp(0.02f, 0.008f, inside + 0.024f * (clouds - 0.35f)), Ramp(0.715f, 0.745f, 0.75f * cracks + 0.25f * grain + 0.12f * clouds)));
            float bare = Ramp(0.45f, 0.95f, gone * (0.6f + 0.8f * grain));
            Vector3 ground = new Vector3(0.56f, 0.49f, 0.37f) * (0.8f + 0.3f * grain), wood = new Vector3(0.27f, 0.18f, 0.115f) * (0.7f + 0.7f * RingNoise.Layered(44.8f, x * 210f, y * 12f, 9973, 997));
            colour = Vector3.Lerp(colour, Vector3.Lerp(ground, wood, bare), gone);
            colour *= 1f - 0.3f * Ramp(0.5f, 0.75f, RingNoise.Layered(52.6f, x * 5f, y * 5f, 997, 997));   // soot

            float height = 0.0005f * gold * (1f - gone) - 0.0004f * gone - 0.0016f * Ramp(0.3f, 0.9f, hurt) + 0.0005f * (clouds - 0.5f) + 0.0002f * (grain - 0.5f);
            return (Stored(colour), new Color32(Byte(0.55f * gold * (1f - gone)), Byte(1f - 0.35f * gone * hurt), 0, Byte(Mathf.Lerp(0.36f + 0.2f * gold - 0.12f * clouds, 0.14f, gone))), height);
        }
    }
}
