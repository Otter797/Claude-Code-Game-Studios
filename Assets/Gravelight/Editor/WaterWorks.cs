using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// What belongs to the water under the city, made entirely here: the mouth of a drain, an arch of dressed stone with bars in
    /// it and the dark behind; a stone basin at a wall that a pipe runs into; and the water that stands on the floors, in four
    /// shapes on one picture (see <see cref="Gravelight.Game.StandingWater"/>). Drain and basin have their backs at z = 0, look
    /// along +Z and stand on y = 0.
    /// </summary>
    public static class WaterWorks
    {
        /// <summary>The pieces' ids in the decor catalogue.</summary>
        public const string Drain = Gravelight.Game.UndercityDecor.Pieces.Drain, Basin = Gravelight.Game.UndercityDecor.Pieces.Basin;
        /// <summary>Both of them.</summary>
        public static readonly string[] Ids = { Drain, Basin };

        /// <summary>The basin: how long, how deep and how high it is, and how high its water stands, metres.</summary>
        public const float BasinWide = 2.8f, BasinDeep = 1.02f, BasinHigh = 0.68f, WaterHigh = 0.575f;
        /// <summary>The drain's mouth: half its width, how high its arch springs from the jambs, and how far apart its bars are, metres.</summary>
        public const float Mouth = 0.72f, Spring = 1.06f, BarPitch = 0.144f;

        // Raised whenever a shape or a picture below changes, so that it is made again.
        private const string ShapeStamp = "water-works-v3", RippleStamp = "ripples-v1", PuddleStamp = "puddles-v2";
        private const string Materials = "Assets/Gravelight/Materials/Decor/";
        // The stones: the joint between two, and how much of their edges is worn off. The drain's jambs and sill.
        private const float Joint = 0.005f, Worn = 0.013f, Jamb = 0.29f, Stand = 0.24f, Sill = 0.17f;
        // How far behind the stones' faces the mortar between them lies.
        private const float Mortar = 0.017f;

        /// <summary>Where a piece is saved.</summary>
        public static string PathOf(string id) => $"{MadeModel.Folder}/{id}.prefab";

        /// <summary>The piece called <paramref name="id"/>, made when missing or out of date. Null outside HDRP.</summary>
        public static GameObject Build(string id, bool force = false)
        {
            Material stone = WetStone(), iron = CellCage.OldIron(), other = id == Drain ? Darkness() : DarkWater();
            if (stone == null || iron == null || other == null) return null;
            if (!force && MadeModel.IsMade(PathOf(id), ShapeStamp, out GameObject made)) return made;
            MadeModel.Part Of(string name, Mesh mesh, Material material) =>
                new MadeModel.Part(name, MadeModel.Save(mesh, $"{MadeModel.Folder}/{id}_{name.ToLowerInvariant()}.asset"), new[] { material }, Vector3.zero, Quaternion.identity, Vector3.one);
            return id == Drain
                ? MadeModel.SavePrefab(PathOf(id), ShapeStamp, Of("Stone", Arch(), stone), Of("Bars", Bars(), iron), Of("Dark", Throat(), other))
                : MadeModel.SavePrefab(PathOf(id), ShapeStamp, Of("Stone", Trough(), stone), Of("Pipe", Pipe(), iron), Of("Water", Surface(), other));
        }

        // A number for something of a stone, 0..1.
        private static float Chance(int stone, int what) => RingNoise.At(stone * 3f + 0.5f, what * 7f + 0.5f, 44.5f, 997, 997);

        // Every stone shows its own patch of the picture.
        private static void From(MeshPen pen, int stone) => pen.PictureFrom = new Vector2(Chance(stone, 1), Chance(stone, 2));

        /// <summary>
        /// A dressed stone: <paramref name="outline"/> is its front, against the clock as one looks at it, from <paramref name="at"/>
        /// to the right and up; it reaches <paramref name="thick"/> back from there. The edges of its front are worn off.
        /// </summary>
        private static void Stone(MeshPen pen, int stone, Vector3 at, Vector3 right, Vector3 up, float thick, params Vector2[] outline)
        {
            From(pen, stone);
            Vector3 front = Vector3.Cross(right, up);
            int n = outline.Length;
            Vector3 Point(Vector2 p, float back) => at + right * p.x + up * p.y - front * back;
            Vector2 Off(int edge)
            {
                Vector2 way = (outline[(edge + 1) % n] - outline[edge]).normalized;
                return new Vector2(way.y, -way.x);
            }
            // Its face, so much smaller that every edge of it has moved in by what is worn off.
            var face = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = Off((i + n - 1) % n), b = Off(i);
                face[i] = outline[i] - (a + b) * (Worn / (1f + Vector2.Dot(a, b)));
            }
            pen.Face(front, System.Array.ConvertAll(face, p => Point(p, 0f)));
            pen.Face(-front, System.Array.ConvertAll(outline, p => Point(p, thick)));
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vector3 off = right * Off(i).x + up * Off(i).y;
                pen.Face(off + front, Point(outline[i], Worn), Point(outline[next], Worn), Point(face[next], 0f), Point(face[i], 0f));
                pen.Face(off, Point(outline[i], Worn), Point(outline[next], Worn), Point(outline[next], thick), Point(outline[i], thick));
            }
        }

        private static Vector2[] Square(float left, float low, float right, float high) => new[] { new Vector2(left, low), new Vector2(right, low), new Vector2(right, high), new Vector2(left, high) };

        // One that looks to the front, from one corner of it to the one across.
        private static void Block(MeshPen pen, int stone, Vector3 low, Vector3 high) =>
            Stone(pen, stone, new Vector3(0f, 0f, high.z), Vector3.right, Vector3.up, high.z - low.z, Square(low.x, low.y, high.x, high.y));

        /// <summary>A course of such stones along a wall, this high and this far out from it. Its joints, from one end to the other, are at <paramref name="joints"/>.</summary>
        internal static void Course(MeshPen pen, int stone, float high, float deep, params float[] joints)
        {
            for (int i = 0; i + 1 < joints.Length; i++, stone++)
                Block(pen, stone, new Vector3(joints[i] + (i > 0 ? Joint : 0f), 0f, 0f), new Vector3(joints[i + 1], high - 0.006f * Chance(stone, 6), deep - 0.008f * Chance(stone, 4)));
            Block(pen, stone, new Vector3(joints[0] + Mortar, 0f, 0f), new Vector3(joints[joints.Length - 1] - Mortar, high - Mortar, deep - Mortar));
        }

        // ---- The drain ----

        // How high the mouth is, this far from its middle.
        private static float Crown(float x) => Spring + Mathf.Sqrt(Mathf.Max(0f, Mouth * Mouth - x * x));

        private static Mesh Arch()
        {
            var pen = new MeshPen();
            // The sill, of two stones, stands out further than the rest.
            Block(pen, 1, new Vector3(-Mouth - Jamb - 0.07f, 0f, 0f), new Vector3(-0.16f - Joint, Sill, Stand + 0.09f));
            Block(pen, 2, new Vector3(-0.16f, 0f, 0f), new Vector3(Mouth + Jamb + 0.07f, Sill, Stand + 0.09f));
            foreach (float side in new[] { -1f, 1f })
            {
                float[] joints = side < 0f ? new[] { Sill, 0.6f, Spring } : new[] { Sill, 0.47f, 0.8f, Spring };
                for (int i = 0; i + 1 < joints.Length; i++)
                {
                    float near = Mouth + 0.006f * (Chance(i, 5) - 0.5f), far = Mouth + Jamb + 0.03f * Chance(i + 7, 6), out_ = Stand + 0.008f * (Chance(i + (side < 0f ? 0 : 9), 7) - 0.5f);
                    Block(pen, 10 + i + (side < 0f ? 0 : 10), new Vector3(side < 0f ? -far : near, joints[i] + Joint, 0f), new Vector3(side < 0f ? -near : far, joints[i + 1], out_));
                }
            }
            // Mortar between them, and between those of the arch.
            foreach (float side in new[] { -1f, 1f })
                Block(pen, side < 0f ? 30 : 31, new Vector3(side < 0f ? Mortar - Mouth - Jamb : Mouth + Mortar, Sill - 0.02f, 0f), new Vector3(side < 0f ? -Mouth - Mortar : Mouth + Jamb - Mortar, Spring + 0.03f, Stand - Mortar));
            for (int i = 1; i < 9; i++)
            {
                float angle = i * 20f * Mathf.Deg2Rad;
                var up = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Stone(pen, 31 + i, new Vector3(0f, Spring, Stand - Mortar), Vector3.Cross(up, Vector3.forward), up, Stand - Mortar, Square(-0.024f, Mouth + Mortar, 0.024f, Mouth + Jamb - Mortar));
            }
            // The arch: wedges about its middle, the topmost one larger.
            const int wedges = 9;
            const float turn = 180f / wedges;
            for (int i = 0; i < wedges; i++)
            {
                bool key = i == wedges / 2;
                float angle = (i + 0.5f) * turn * Mathf.Deg2Rad, spread = Mathf.Tan(turn * 0.5f * Mathf.Deg2Rad);
                var up = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                float near = Mouth - (key ? 0.02f : 0f), far = Mouth + Jamb + (key ? 0.075f : 0.02f * Chance(i, 8)), thick = Stand + (key ? 0.03f : 0.008f * (Chance(i, 9) - 0.5f));
                float Half(float r) => r * spread - Joint * 0.5f;
                Stone(pen, 40 + i, new Vector3(0f, Spring, thick), Vector3.Cross(up, Vector3.forward), up, thick, new Vector2(-Half(near), near), new Vector2(Half(near), near), new Vector2(Half(far), far), new Vector2(-Half(far), far));
            }
            return pen.ToMesh("drain_stone");
        }

        private static Mesh Bars()
        {
            var pen = new MeshPen();
            const float set = Stand * 0.55f, into = 0.03f;
            int count = Mathf.RoundToInt(2f * Mouth / BarPitch) - 1;
            for (int i = 0; i < count; i++)
            {
                float x = -Mouth + (i + 1) * 2f * Mouth / (count + 1);
                From(pen, 60 + i);
                pen.Tube(new[] { new Vector3(x, Sill - into, set), new Vector3(x, Crown(x) + into, set) }, new[] { 0.0135f, 0.0135f }, 9);
            }
            foreach (float y in new[] { 0.46f, 0.94f, 1.38f })
            {
                float reach = (y <= Spring ? Mouth : Mathf.Sqrt(Mouth * Mouth - (y - Spring) * (y - Spring))) + into;
                From(pen, 80 + (int)(y * 10f));
                pen.Bar(new[] { new Vector3(-reach, y, set), new Vector3(reach, y, set) }, Vector3.forward, 0.05f, 0.034f, 0.003f);
            }
            return pen.ToMesh("drain_bars");
        }

        private static Mesh Throat()
        {
            var pen = new MeshPen();
            const float off = 0.012f;
            var outline = new List<Vector3> { new Vector3(-Mouth - 0.02f, Sill - 0.02f, off), new Vector3(Mouth + 0.02f, Sill - 0.02f, off) };
            for (int i = 0; i <= 12; i++) outline.Add(new Vector3(Mathf.Cos(i * Mathf.PI / 12f) * (Mouth + 0.02f), Spring + Mathf.Sin(i * Mathf.PI / 12f) * (Mouth + 0.02f), off));
            pen.Face(Vector3.forward, outline.ToArray());
            return pen.ToMesh("drain_dark");
        }

        // ---- The basin ----

        private const float WallThick = 0.17f, Coping = 0.1f, Over = 0.025f;

        private static Mesh Trough()
        {
            var pen = new MeshPen();
            float half = BasinWide * 0.5f - Over, front = BasinDeep - Over, top = BasinHigh - Coping;
            // Two courses along the front, their joints over the middles of the stones below, and at each end.
            int stone = 100;
            float[][] courses = { new[] { -half, -0.62f, 0.31f, half }, new[] { -half, -1.02f, -0.18f, 0.74f, half } };
            for (int c = 0; c < 2; c++)
            {
                float low = c == 0 ? 0f : top * 0.52f + Joint, high = c == 0 ? top * 0.52f : top;
                for (int i = 0; i + 1 < courses[c].Length; i++)
                    Block(pen, stone++, new Vector3(courses[c][i] + (i > 0 ? Joint : 0f), low, front - WallThick), new Vector3(courses[c][i + 1], high, front - 0.006f * Chance(stone, 4)));
                // Those at the ends look to the side.
                foreach (float side in new[] { -1f, 1f })
                    Stone(pen, stone++, new Vector3(side * half, 0f, 0f), Vector3.forward * -side, Vector3.up, WallThick, side < 0f ? Square(0f, low, front - WallThick - Joint, high) : Square(WallThick + Joint - front, low, 0f, high));
            }
            // Mortar between them, up into the joints of the coping.
            Block(pen, 90, new Vector3(Mortar - half, 0f, front - WallThick + Mortar), new Vector3(half - Mortar, BasinHigh - 0.022f, front - Mortar));
            foreach (float side in new[] { -1f, 1f })
                Stone(pen, 91, new Vector3(side * (half - Mortar), 0f, 0f), Vector3.forward * -side, Vector3.up, WallThick - 2f * Mortar, side < 0f ? Square(0f, 0f, front - 0.06f, BasinHigh - 0.022f) : Square(0.06f - front, 0f, 0f, BasinHigh - 0.022f));
            // The coping, worn by sleeves and buckets.
            float[] lids = { -BasinWide * 0.5f, -0.41f, 0.55f, BasinWide * 0.5f };
            void Lid(Vector3 from, Vector3 to, float wide)
            {
                From(pen, stone);
                float high = BasinHigh - 0.004f * Chance(stone++, 5), low = top + 0.003f;
                pen.Bar(new[] { new Vector3(from.x, (low + high) * 0.5f, from.z), new Vector3(to.x, (low + high) * 0.5f, to.z) }, Vector3.up, wide, high - low, Worn);
            }
            const float lid = WallThick + 2f * Over;
            for (int i = 0; i + 1 < lids.Length; i++) Lid(new Vector3(lids[i] + (i > 0 ? Joint : 0f), 0f, BasinDeep - lid * 0.5f), new Vector3(lids[i + 1], 0f, BasinDeep - lid * 0.5f), lid);
            foreach (float side in new[] { -1f, 1f }) Lid(new Vector3(side * (BasinWide - lid) * 0.5f, 0f, 0f), new Vector3(side * (BasinWide - lid) * 0.5f, 0f, BasinDeep - lid - Joint), lid);
            // The stone the pipe comes out of.
            Block(pen, stone, new Vector3(-0.21f, 1.02f, 0f), new Vector3(0.21f, 1.4f, 0.1f));
            return pen.ToMesh("basin_stone");
        }

        private static Mesh Pipe()
        {
            var pen = new MeshPen();
            const float high = 1.22f, radius = 0.036f;
            pen.PictureFrom = new Vector2(0.3f, 0.7f);
            pen.Rod(new Vector3(0f, high, 0.095f), new Vector3(0f, high, 0.112f), 0.075f, 0.004f, 20);   // the collar it is let in with
            var path = new List<Vector3> { new Vector3(0f, high, 0.1f), new Vector3(0f, high, 0.26f) };
            for (int i = 1; i <= 6; i++) path.Add(new Vector3(0f, high - 0.09f + Mathf.Cos(i * Mathf.PI / 12f) * 0.09f, 0.26f + Mathf.Sin(i * Mathf.PI / 12f) * 0.09f));
            path.Add(new Vector3(0f, high - 0.13f, 0.35f));
            pen.Tube(path, path.ConvertAll(_ => radius), 14);
            // Its lip, and inside it as far up as one can look.
            Vector3 end = path[path.Count - 1];
            pen.Turned(end, new[] { new Vector2(radius - 0.006f, 0f), new Vector2(radius + 0.007f, 0f), new Vector2(radius + 0.007f, 0.018f), new Vector2(radius - 0.001f, 0.023f) }, 14);
            pen.Turned(end, new[] { new Vector2(0.002f, 0.07f), new Vector2(radius - 0.006f, 0f) }, 14);
            return pen.ToMesh("basin_pipe");
        }

        private static Mesh Surface()
        {
            var pen = new MeshPen();
            float half = BasinWide * 0.5f - Over - WallThick + 0.02f, front = BasinDeep - Over - WallThick + 0.02f;
            pen.Face(Vector3.up, new Vector3(-half, WaterHigh, 0.002f), new Vector3(half, WaterHigh, 0.002f), new Vector3(half, WaterHigh, front), new Vector3(-half, WaterHigh, front));
            return pen.ToMesh("basin_water");
        }

        // ---- What they are made of ----

        // The altar's stone, dark with damp.
        internal static Material WetStone()
        {
            Material dry = StoneAltar.Stone();
            if (dry == null) return null;
            Material wet = OakFurniture.LitAt(Materials + "Drain_Stone.mat");
            if (wet == null) return null;
            wet.CopyPropertiesFromMaterial(dry);
            wet.SetColor("_BaseColor", new Color(0.6f, 0.61f, 0.53f));
            wet.SetFloat("_SmoothnessRemapMin", 0.1f);
            HDMaterial.ValidateMaterial(wet);
            EditorUtility.SetDirty(wet);
            return wet;
        }

        // Nothing at all: no light comes back out of a drain.
        private static Material Darkness()
        {
            Shader unlit = Shader.Find("HDRP/Unlit");
            if (unlit == null) return null;
            const string path = Materials + "Drain_Dark.mat";
            var dark = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (dark == null)
            {
                dark = new Material(unlit);
                AssetDatabase.CreateAsset(dark, path);
            }
            dark.shader = unlit;
            dark.SetColor("_UnlitColor", Color.black);
            HDMaterial.ValidateMaterial(dark);
            EditorUtility.SetDirty(dark);
            return dark;
        }

        // Water too deep and too dark to look into: what shows on it are the lights, broken by its ripples.
        internal static Material DarkWater()
        {
            const float metres = 1.2f;
            Material water = MadeSurface.Build(Materials + "Water_Dark.mat", MadeModel.Folder + "/ripples", RippleStamp, (u, v) => (new Color32(255, 255, 255, 255), default, Ripple(u, v)), 512, 512, Vector2.one * metres, TextureWrapMode.Repeat, maps: Maps.Bumps);
            if (water == null) return null;
            water.SetColor("_BaseColor", new Color(0.055f, 0.07f, 0.06f));
            water.SetFloat("_Smoothness", 0.94f);
            water.SetTextureScale("_BaseColorMap", Vector2.one / metres);
            HDMaterial.ValidateMaterial(water);
            EditorUtility.SetDirty(water);
            return water;
        }

        /// <summary>How high the water stands at a point of its picture, which repeats, metres: drops fall into it and their rings cross.</summary>
        internal static float Ripple(float u, float v)
        {
            float slow = RingNoise.Layered(3.7f, u * 6f, v * 6f, 6, 6) - 0.5f, quick = RingNoise.Layered(9.2f, u * 17f, v * 17f, 17, 17) - 0.5f;
            return 0.0042f * slow + 0.0009f * quick;
        }

        // How many shapes of puddles there are, side by side and one over the other on their picture.
        private const int PuddlesAcross = Gravelight.Game.StandingWater.Across;

        /// <summary>The water on the floors: what it does to the stones it lies on. Null outside HDRP.</summary>
        public static Material Puddles()
        {
            Shader shader = Shader.Find("HDRP/Decal");
            if (shader == null) return null;
            const int size = 1024;
            const string pictures = MadeModel.Folder + "/puddles", colourPath = pictures + "_colour.png", maskPath = pictures + "_mask.png", bumpPath = pictures + "_normal.png";
            if (!ModelMaterials.IsMade(colourPath, PuddleStamp) || !ModelMaterials.IsMade(maskPath, PuddleStamp) || !ModelMaterials.IsMade(bumpPath, PuddleStamp))
            {
                var colour = new Color32[size * size];
                var mask = new Color32[colour.Length];
                var high = new float[colour.Length];
                for (int i = 0; i < colour.Length; i++) (colour[i], mask[i], high[i]) = PuddleAt((i % size + 0.5f) / size, (i / size + 0.5f) / size);
                ModelMaterials.SavePicture(colourPath, colour, size, size, true, true, TextureWrapMode.Clamp, PuddleStamp);
                SavePlain(maskPath, PuddleStamp, mask, size, size, TextureWrapMode.Clamp, i => i.alphaSource = TextureImporterAlphaSource.FromInput);
                SavePlain(bumpPath, PuddleStamp, Tilt(high, size, size, 2.4f * PuddlesAcross, 2.4f * PuddlesAcross), size, size, TextureWrapMode.Clamp, i => i.textureType = TextureImporterType.NormalMap);
            }
            const string path = Materials + "Puddle_Water.mat";
            var water = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (water == null)
            {
                ModelMaterials.Folder(Materials.TrimEnd('/'));
                water = new Material(shader);
                AssetDatabase.CreateAsset(water, path);
            }
            water.shader = shader;
            water.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(colourPath));
            water.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
            water.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(bumpPath));
            water.SetColor("_BaseColor", Color.white);
            // The mask's blue says how much of the stone's own unevenness and dullness is under water; the colours' alpha how dark it is there.
            foreach ((string what, float value) in new[] { ("_DecalBlend", 1f), ("_NormalBlendSrc", 1f), ("_MaskBlendSrc", 1f), ("_DecalMaskMapBlueScale", 1f), ("_AffectAlbedo", 1f), ("_AffectNormal", 1f),
                         ("_AffectSmoothness", 1f), ("_AffectMetal", 0f), ("_AffectAO", 0f), ("_AffectEmission", 0f), ("_SmoothnessRemapMin", 0f), ("_SmoothnessRemapMax", 1f) })
                water.SetFloat(what, value);
            HDMaterial.ValidateMaterial(water);
            EditorUtility.SetDirty(water);
            return water;
        }

        /// <summary>
        /// A point of the puddles' picture: how dark the stone is there (the colour's alpha), its mask (blue: how much of the
        /// stone is under water, alpha: how smooth that is) and how high the water stands. Round every puddle the stone is damp.
        /// </summary>
        public static (Color32 colour, Color32 mask, float height) PuddleAt(float u, float v)
        {
            float x = Mathf.Repeat(u * PuddlesAcross, 1f) * 2f - 1f, y = Mathf.Repeat(v * PuddlesAcross, 1f) * 2f - 1f;
            float kind = 17.3f + 11f * (int)(u * PuddlesAcross) + 23f * (int)(v * PuddlesAcross);
            // Deepest in the middle; its edge runs in and out with the hollows of the floor.
            float bays = RingNoise.Layered(kind, (x + 1f) * 1.7f, (y + 1f) * 1.7f, 997, 997) - 0.5f, stones = RingNoise.Layered(kind + 5.1f, (x + 1f) * 6f, (y + 1f) * 6f, 997, 997) - 0.5f;
            float deep = 0.62f - Mathf.Sqrt(x * x + y * y) + 1.15f * bays + 0.26f * stones;
            deep = Mathf.Min(deep, (0.92f - 0.16f * (stones + 0.5f) - Mathf.Max(Mathf.Abs(x), Mathf.Abs(y))) * 3f);   // dry before the picture's edge, where it would be seen to end
            float water = Ramp(0f, 0.05f, deep), damp = Ramp(-0.2f, 0.02f, deep);
            float under = Mathf.Max(water, 0.3f * damp);
            return (new Color32(9, 9, 7, Byte(0.42f * damp + 0.3f * water * Ramp(0f, 0.5f, deep))), new Color32(0, 255, Byte(under), Byte(Mathf.Lerp(0.5f, 0.95f, water))), Ripple(u * 4f, v * 4f) * 0.45f);
        }
    }
}
