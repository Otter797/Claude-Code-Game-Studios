using System.Collections.Generic;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// A cell of the old prison, made here: a cage of iron bars built out from a wall between two of the undercity's piers, with a
    /// gate, a plank to sleep on that hangs from the wall by chains, irons for whoever would not sleep, and what is left of the
    /// last who was kept in it. Its back is at z = 0, its gate looks along +Z, and it stands on y = 0. Nobody gets in.
    /// </summary>
    public static class CellCage
    {
        /// <summary>The cell's id in the decor catalogue.</summary>
        public const string Id = Gravelight.Game.UndercityDecor.Pieces.Cell;
        /// <summary>How wide it is, from the middle of one pier to that of the next, how far it stands out from the wall and how high it is, metres.</summary>
        public const float Wide = 4f, Deep = 2.1f, High = 2.32f;
        /// <summary>How far apart its bars are, from middle to middle, and how thick each is, metres.</summary>
        public const float Pitch = 0.125f, Thick = 0.024f;

        /// <summary>Where it is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/cell.prefab";
        // Raised whenever the shape below changes, so that it is made again.
        private const string Stamp = "cell-v2";
        // The gate: half its width, how high it is; and how far the piers the sides end at stand into the room.
        private const float Gate = 0.44f, GateHigh = 1.96f, Pier = 0.34f, PierHalf = 0.42f;
        private const float RailLow = 0.12f, RailMiddle = 1.12f, RailTop = 2.27f;

        /// <summary>The cell, made when missing or out of date. Null outside HDRP.</summary>
        public static GameObject Build(bool force = false)
        {
            Material iron = OldIron(), oak = OakFurniture.Oak();
            GameObject bones = BoneWall.Build(BoneWall.Loose);
            if (iron == null || oak == null) return null;
            if (!force && MadeModel.IsMade(PrefabPath, Stamp, out GameObject made)) return made;
            var parts = new List<MadeModel.Part>
            {
                new MadeModel.Part("Iron", MadeModel.Save(Iron(), MadeModel.Folder + "/cell_iron.asset"), new[] { iron }, Vector3.zero, Quaternion.identity, Vector3.one),
                new MadeModel.Part("Plank", MadeModel.Save(Plank(), MadeModel.Folder + "/cell_plank.asset"), new[] { oak }, Vector3.zero, Quaternion.identity, Vector3.one),
            };
            if (bones != null)
                foreach (MeshFilter shown in bones.GetComponentsInChildren<MeshFilter>(true))
                    parts.Add(new MadeModel.Part(shown.name, shown.sharedMesh, shown.GetComponent<Renderer>().sharedMaterials, new Vector3(0.95f, 0f, 0.95f), Quaternion.Euler(0f, 205f, 0f), Vector3.one));
            return MadeModel.SavePrefab(PrefabPath, Stamp, parts.ToArray());
        }

        /// <summary>The iron of what has rusted in the damp under the city for a hundred years: that of the house's things, dark and dull.</summary>
        internal static Material OldIron()
        {
            Material old = ModelMaterials.Copy(JawTrap.Iron(), "Assets/Gravelight/Materials/Decor/Cell_Iron.mat");
            if (old == null) return null;
            old.SetColor("_BaseColor", new Color(0.62f, 0.55f, 0.51f));
            old.SetFloat("_SmoothnessRemapMax", 0.62f);
            UnityEditor.EditorUtility.SetDirty(old);
            return old;
        }

        /// <summary>Where the bars stand between two posts: as far apart as they may be, or a little closer.</summary>
        public static IEnumerable<float> Bars(float from, float to)
        {
            int gaps = Mathf.CeilToInt((to - from) / Pitch - 0.001f);
            for (int i = 1; i < gaps; i++) yield return Mathf.Lerp(from, to, (float)i / gaps);
        }

        private static Mesh Iron()
        {
            var pen = new MeshPen();
            int part = 0;
            void From() => pen.PictureFrom = new Vector2(RingNoise.At(++part * 3f, 1.5f, 34.5f, 997, 997), RingNoise.At(part * 3f, 8.5f, 34.5f, 997, 997));
            void Round(Vector3 a, Vector3 b, float radius = Thick * 0.5f)
            {
                From();
                pen.Tube(new[] { a, b }, new[] { radius, radius }, 7);
            }
            // A flat bar: "wide" across what it is seen from, and thick through it.
            void Flat(Vector3 a, Vector3 b, Vector3 through, float wide, float thick)
            {
                From();
                pen.Bar(new[] { a, b }, through, wide, thick, 0.0022f);
            }

            float half = Wide * 0.5f;
            const float sunk = -0.03f;
            // The front: posts at its corners and beside the gate, rails, and the bars that go through them.
            foreach (float x in new[] { -half, -Gate - 0.03f, Gate + 0.03f, half }) Flat(new Vector3(x, sunk, Deep), new Vector3(x, High, Deep), Vector3.forward, 0.042f, 0.042f);
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float y in new[] { RailLow, RailMiddle }) Flat(new Vector3(side * (Gate + 0.03f), y, Deep), new Vector3(side * half, y, Deep), Vector3.forward, 0.046f, 0.03f);
                foreach (float x in Bars(Gate + 0.03f, half)) Round(new Vector3(side * x, sunk, Deep), new Vector3(side * x, RailTop, Deep));
                // The sides, which end at the piers.
                foreach (float y in new[] { RailLow, RailMiddle, RailTop }) Flat(new Vector3(side * half, y, Pier - 0.04f), new Vector3(side * half, y, Deep), Vector3.right, 0.046f, 0.03f);
                foreach (float z in Bars(Pier + 0.04f, Deep)) Round(new Vector3(side * half, sunk, z), new Vector3(side * half, RailTop, z));
            }
            Flat(new Vector3(-half, RailTop, Deep), new Vector3(half, RailTop, Deep), Vector3.forward, 0.046f, 0.03f);
            Flat(new Vector3(-Gate - 0.03f, GateHigh + 0.05f, Deep), new Vector3(Gate + 0.03f, GateHigh + 0.05f, Deep), Vector3.forward, 0.046f, 0.03f);
            foreach (float x in Bars(-Gate - 0.03f, Gate + 0.03f)) Round(new Vector3(x, GateHigh + 0.05f, Deep), new Vector3(x, RailTop, Deep));
            // The roof lies on them: bars from the wall, or from a pier, to the front, and one across.
            float lies = RailTop + 0.023f + Thick * 0.5f;
            foreach (float x in Bars(-half, half)) Round(new Vector3(x, lies, Mathf.Abs(x) > half - PierHalf ? Pier - 0.02f : 0.002f), new Vector3(x, lies, Deep + 0.05f));
            Flat(new Vector3(-half - 0.02f, RailTop + 0.009f, 1.15f), new Vector3(half + 0.02f, RailTop + 0.009f, 1.15f), Vector3.up, 0.04f, 0.028f);

            // The gate hangs a finger's breadth before the bars, on two hinges, and is locked.
            float hung = Deep + 0.034f;
            foreach (float x in new[] { -Gate, Gate }) Flat(new Vector3(x, 0.05f, hung), new Vector3(x, GateHigh, hung), Vector3.forward, 0.04f, 0.014f);
            foreach (float y in new[] { 0.07f, RailMiddle, GateHigh - 0.02f }) Flat(new Vector3(-Gate + 0.02f, y, hung), new Vector3(Gate - 0.02f, y, hung), Vector3.forward, 0.04f, 0.012f);
            foreach (float x in Bars(-Gate, Gate)) Round(new Vector3(x, 0.07f, hung), new Vector3(x, GateHigh - 0.02f, hung), 0.01f);
            foreach (float y in new[] { 0.36f, 1.62f })
            {
                From();
                pen.Rod(new Vector3(-Gate - 0.03f, y - 0.055f, hung), new Vector3(-Gate - 0.03f, y + 0.055f, hung), 0.014f, 0.002f, 10);
                Flat(new Vector3(-Gate - 0.03f, y, hung + 0.011f), new Vector3(-Gate + 0.3f, y, hung + 0.011f), Vector3.forward, 0.034f, 0.008f);
            }
            var box = new Vector3(Gate - 0.055f, RailMiddle, hung + 0.026f);
            Flat(box + Vector3.down * 0.11f, box + Vector3.up * 0.11f, Vector3.forward, 0.15f, 0.044f);
            Flat(box + new Vector3(0f, 0.03f, 0.024f), box + new Vector3(0f, -0.04f, 0.024f), Vector3.forward, 0.036f, 0.006f);   // the plate round the keyhole
            Flat(new Vector3(Gate, RailMiddle + 0.03f, hung + 0.012f), new Vector3(Gate + 0.055f, RailMiddle + 0.03f, hung + 0.012f), Vector3.forward, 0.03f, 0.016f);   // its bolt

            // What the plank hangs by, and the irons in the other half of the cell.
            foreach (float x in new[] { PlankFrom + 0.12f, PlankFrom + PlankLong - 0.12f })
            {
                Ring(pen, new Vector3(x, 1.12f, 0.02f), Vector3.right, 0.026f, 0.006f);
                Chain(pen, new Vector3(x, 1.1f, 0.035f), new Vector3(x, PlankHigh + 0.02f, PlankDeep - 0.05f), 0.02f);
                Flat(new Vector3(x, PlankHigh - 0.031f, 0.004f), new Vector3(x, PlankHigh - 0.031f, PlankDeep), Vector3.up, 0.05f, 0.016f);
            }
            foreach (float x in new[] { 0.72f, 1.18f })
            {
                Ring(pen, new Vector3(x, 1.55f, 0.02f), Vector3.right, 0.03f, 0.007f);
                Chain(pen, new Vector3(x, 1.52f, 0.03f), new Vector3(x + 0.02f, 1.06f, 0.03f), 0f);
                Ring(pen, new Vector3(x + 0.02f, 1f, 0.036f), Vector3.forward, 0.05f, 0.009f);
            }
            return pen.ToMesh("cell_iron");
        }

        private const float PlankFrom = -1.52f, PlankLong = 1.9f, PlankDeep = 0.72f, PlankHigh = 0.46f;

        private static Mesh Plank()
        {
            var pen = new MeshPen();
            float[] boards = { 0.246f, 0.223f, 0.238f };
            float z = 0.006f;
            for (int i = 0; i < boards.Length; i++)
            {
                pen.PictureFrom = new Vector2(0.37f + 0.61f * i, 0.29f + 0.83f * i);
                float middle = z + boards[i] * 0.5f, high = PlankHigh - 0.002f * i;
                pen.Bar(new[] { new Vector3(PlankFrom + 0.014f * i, high, middle), new Vector3(PlankFrom + PlankLong - 0.02f * (2 - i), high, middle) }, Vector3.up, boards[i], 0.042f, 0.005f);
                z += boards[i] + 0.005f;
            }
            return pen.ToMesh("cell_plank");
        }

        // Links from one place to another, by turns on edge and flat, hanging through by "sag".
        private static void Chain(MeshPen pen, Vector3 from, Vector3 to, float sag)
        {
            const float wire = 0.0042f, longHalf = 0.021f, wideHalf = 0.0125f, apart = 0.0335f;
            int links = Mathf.Max(2, Mathf.RoundToInt((to - from).magnitude / apart));
            Vector3 At(float t) => Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t));
            Vector3 across = Mathf.Abs((to - from).normalized.x) < 0.9f ? Vector3.right : Vector3.forward;
            for (int i = 0; i < links; i++)
            {
                float t = (i + 0.5f) / links;
                Vector3 along = (At(t + 0.02f) - At(t - 0.02f)).normalized, side = i % 2 == 0 ? Vector3.ProjectOnPlane(across, along).normalized : Vector3.Cross(along, across).normalized;
                var loop = new List<Vector3>();
                const int bends = 8;
                for (int k = 0; k <= bends; k++)
                {
                    float a = k * 2f * Mathf.PI / bends;
                    loop.Add(At(t) + along * (Mathf.Cos(a) * longHalf) + side * (Mathf.Sin(a) * wideHalf));
                }
                pen.Tube(loop, loop.ConvertAll(_ => wire), 4);
            }
        }

        // A ring that is seen round from "facing".
        private static void Ring(MeshPen pen, Vector3 at, Vector3 facing, float radius, float wire)
        {
            Vector3 right = Mathf.Abs(facing.y) < 0.9f ? Vector3.Cross(Vector3.up, facing).normalized : Vector3.right, up = Vector3.Cross(facing, right);
            var loop = new List<Vector3>();
            for (int k = 0; k <= 16; k++) loop.Add(at + right * (Mathf.Cos(k * Mathf.PI / 8f) * radius) + up * (Mathf.Sin(k * Mathf.PI / 8f) * radius));
            pen.Tube(loop, loop.ConvertAll(_ => wire), 6);
        }
    }
}
