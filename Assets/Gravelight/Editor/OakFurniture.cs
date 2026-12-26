using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Tables and benches of the same oak as the house's timbers, made entirely here. A table is a board of three planks on two
    /// trestles, held by a rail that runs through both and is wedged outside them, so that it could be taken apart after a feast;
    /// the bench is a plank on two notched ends, with an apron along either side. They stand on y = 0, with their long sides to
    /// the front. (The hall had one short table that was copied about, and a bench with a back to it that no table hides.)
    /// </summary>
    public static class OakFurniture
    {
        /// <summary>The pieces' ids in the decor catalogue: the hall's long table, the short one of kitchens and corners, and the bench.</summary>
        public const string FeastTable = "feast_table", SmallTable = "oak_table", Bench = "feast_bench";
        /// <summary>All of them.</summary>
        public static readonly string[] Ids = { FeastTable, SmallTable, Bench };

        /// <summary>How high the tables and the bench are, and how deep, metres.</summary>
        public const float TableHeight = 0.77f, TableDeep = 0.86f, BenchHeight = 0.46f, BenchDeep = 0.29f;

        // Raised whenever a shape below changes, so that they are made again.
        private const string Stamp = "oak-furniture-v2";
        private const string OakPath = "Assets/Gravelight/Materials/Decor/Oak_Furniture.mat";
        // Paler than the beams, which are black with smoke: hands and sleeves have rubbed it for years.
        private static readonly Color Worn = new Color(0.98f, 0.86f, 0.74f);

        private static readonly float[] Planks = { 0.292f, 0.274f, 0.286f };
        private const float Gap = 0.004f, PlankThick = 0.048f, Arris = 0.006f, SeatThick = 0.045f;

        /// <summary>How long a piece is, metres.</summary>
        public static float LengthOf(string id) => id == FeastTable ? 2.9f : id == SmallTable ? 1.7f : 2.4f;

        /// <summary>Where a piece is saved.</summary>
        public static string PathOf(string id) => $"{MadeModel.Folder}/{id}.prefab";

        /// <summary>The piece called <paramref name="id"/>, made when missing or out of date. Null outside HDRP.</summary>
        public static GameObject Build(string id, bool force = false)
        {
            Material oak = Oak();
            if (oak == null) return null;
            if (!force && MadeModel.IsMade(PathOf(id), Stamp, out GameObject made)) return made;
            return MadeModel.SavePrefab(PathOf(id), "Oak", MadeModel.Save(Shape(id), $"{MadeModel.Folder}/{id}_mesh.asset"), new[] { oak }, Quaternion.identity, Vector3.one, Stamp);
        }

        /// <summary>The oak they are made of.</summary>
        internal static Material Oak()
        {
            Material oak = LitAt(OakPath);
            if (oak != null) ManorArt.Oak(oak, Worn);
            return oak;
        }

        /// <summary>The lit material at a path, made when there is none. Null outside HDRP.</summary>
        internal static Material LitAt(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader lit = Shader.Find("HDRP/Lit");
            if (lit == null) return null;
            ModelMaterials.Folder(path.Substring(0, path.LastIndexOf('/')));
            material = new Material(lit);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>A piece's mesh.</summary>
        public static Mesh Shape(string id)
        {
            var pen = new MeshPen();
            if (id == Bench) DrawBench(pen, LengthOf(id));
            else DrawTable(pen, LengthOf(id), id == FeastTable ? 0.45f : 0.3f);
            return pen.ToMesh(id);
        }

        // A number for something of a piece's part, 0..1.
        private static float Chance(int part, int what) => RingNoise.At(part * 3f + 0.5f, what * 7f + 0.5f, 4.5f, 997, 997);

        // Every part shows its own stretch of the wood.
        private static void From(MeshPen pen, int part) => pen.PictureFrom = new Vector2(3f * Chance(part, 1), 3f * Chance(part, 2));

        private static void DrawTable(MeshPen pen, float length, float over)
        {
            float half = length * 0.5f, z = -TableDeep * 0.5f, under = TableHeight - PlankThick;
            for (int i = 0; i < Planks.Length; i++)
            {
                From(pen, i);
                float high = TableHeight - PlankThick * 0.5f - 0.0024f * Chance(i, 3), middle = z + Planks[i] * 0.5f;   // none lies quite level with the next
                pen.Bar(new[] { new Vector3(0.016f * Chance(i, 4) - half, high, middle), new Vector3(half - 0.016f * Chance(i, 5), high, middle) }, Vector3.up, Planks[i], PlankThick, Arris);
                z += Planks[i] + Gap;
            }
            float stand = half - over;
            foreach (float side in new[] { -1f, 1f })
            {
                int part = side < 0f ? 10 : 20;
                var at = new Vector3(side * stand, 0f, 0f);
                // The foot stands on its two ends; the head carries the planks. Their grain runs across the table.
                From(pen, part);
                pen.Board(at, Vector3.up, Vector3.forward, 0.09f, Arris, (-0.38f, 0f, 0.05f), (-0.33f, 0f, 0.066f), (-0.25f, 0f, 0.084f), (-0.21f, 0.018f, 0.092f), (-0.15f, 0.018f, 0.1f),
                    (0.15f, 0.018f, 0.1f), (0.21f, 0.018f, 0.092f), (0.25f, 0f, 0.084f), (0.33f, 0f, 0.066f), (0.38f, 0f, 0.05f));
                From(pen, part + 1);
                pen.Board(at, Vector3.up, Vector3.forward, 0.075f, Arris, (-0.385f, 0.69f, under), (-0.33f, 0.668f, under), (-0.24f, 0.642f, under), (-0.18f, 0.632f, under),
                    (0.18f, 0.632f, under), (0.24f, 0.642f, under), (0.33f, 0.668f, under), (0.385f, 0.69f, under));
                From(pen, part + 2);
                pen.Board(at, Vector3.forward, Vector3.up, 0.055f, Arris, (0.095f, -0.175f, 0.175f), (0.125f, -0.168f, 0.168f), (0.165f, -0.145f, 0.145f), (0.22f, -0.12f, 0.12f), (0.3f, -0.104f, 0.104f),
                    (0.38f, -0.1f, 0.1f), (0.46f, -0.106f, 0.106f), (0.53f, -0.124f, 0.124f), (0.585f, -0.152f, 0.152f), (0.637f, -0.19f, 0.19f));
                // The wedge that holds the rail.
                From(pen, part + 3);
                float outside = side * (stand + 0.0275f + 0.017f);
                pen.Bar(new[] { new Vector3(outside, 0.275f, 0f), new Vector3(outside + side * 0.004f, 0.455f, 0f) }, Vector3.right, 0.015f, 0.034f, 0.003f);
            }
            From(pen, 30);
            pen.Bar(new[] { new Vector3(-stand - 0.13f, 0.36f, 0f), new Vector3(stand + 0.13f, 0.36f, 0f) }, Vector3.up, 0.036f, 0.095f, 0.004f);
        }

        private static void DrawBench(MeshPen pen, float length)
        {
            float half = length * 0.5f, under = BenchHeight - SeatThick;
            From(pen, 40);
            pen.Bar(new[] { new Vector3(-half, under + SeatThick * 0.5f, 0f), new Vector3(half, under + SeatThick * 0.5f, 0f) }, Vector3.up, BenchDeep, SeatThick, Arris);
            foreach (float side in new[] { -1f, 1f })
            {
                // An end leans a little: its foot stands further out than its head. A notch makes two feet of it.
                int part = side < 0f ? 50 : 60;
                Vector3 up = new Vector3(-side * 0.09f, 1f, 0f).normalized;
                var at = new Vector3(side * (half - 0.2f), 0f, 0f);
                From(pen, part);
                pen.Board(at, Vector3.forward, up, 0.04f, 0.004f, (0f, -0.135f, -0.072f), (0.05f, -0.1335f, -0.066f), (0.1f, -0.132f, -0.05f), (0.14f, -0.131f, -0.026f), (0.165f, -0.13f, 0f));
                pen.Board(at, Vector3.forward, up, 0.04f, 0.004f, (0f, 0.072f, 0.135f), (0.05f, 0.066f, 0.1335f), (0.1f, 0.05f, 0.132f), (0.14f, 0.026f, 0.131f), (0.165f, 0f, 0.13f));
                pen.Board(at, Vector3.forward, up, 0.04f, 0.004f, (0.165f, -0.13f, 0.13f), (under / up.y, -0.12f, 0.12f));
                From(pen, part + 1);
                float apron = side * 0.1315f;
                // Its upper edge is let into the seat: laid against it, light came through between the two.
                pen.Bar(new[] { new Vector3(-half + 0.05f, under - 0.039f, apron), new Vector3(half - 0.05f, under - 0.039f, apron) }, Vector3.up, 0.022f, 0.09f, 0.004f);
            }
        }
    }
}
