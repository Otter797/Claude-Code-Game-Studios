using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The pictures of the house: portraits of five people, painted between 1470 and 1520, and a landscape (credits in CREDITS.md). Each
    /// is in a frame made here for it, of dark oak with a gilt edge and without glass, as pictures were framed then. Every frame is cut
    /// to its own painting, so none of them is stretched. They hang on a wall: their backs are at z = 0 and their fronts look along +Z.
    /// </summary>
    public static class PictureFrames
    {
        /// <summary>The people whose pictures hang on a nail, by their ids in the decor catalogue: a man in a red hat (Dieric Bouts), an old man (Hans Memling), a woman with a prayer book (Quinten Massijs).</summary>
        public const string RedHat = "frame_red_hat", OldMan = "frame_old_man", PrayerBook = "frame_prayer_book";
        /// <summary>And the landscape: a road over a hill.</summary>
        public const string Landscape = "frame_wide";
        /// <summary>The lady that a hole in the wall is hidden behind (Pollaiuolo): nothing shows what holds her.</summary>
        public const string Lady = "frame_lady";
        /// <summary>The man at prayer (Hugo van der Goes) that is strapped to the wall with iron.</summary>
        public const string AtPrayer = "frame_at_prayer";
        /// <summary>All of them; those that stand in the decor catalogue; and those that show somebody.</summary>
        public static readonly string[] Ids = { RedHat, OldMan, PrayerBook, Landscape, Lady, AtPrayer }, Decor = { RedHat, OldMan, PrayerBook, Landscape }, People = { RedHat, OldMan, PrayerBook, Lady, AtPrayer };

        /// <summary>What a painting's material is called: it begins like this when it shows somebody, and like that when it does not.</summary>
        public const string PortraitName = "Portrait_", PaintingName = "Painting_";
        /// <summary>The part that holds a frame fast to its wall.</summary>
        public const string BandsName = "Bands";

        /// <summary>How wide the frame round a painting is, metres.</summary>
        public const float Rail = 0.085f;

        private const string Portraits = "Assets/Gravelight/Textures/Portraits/", Materials = "Assets/Gravelight/Materials/Decor/";
        // Raised whenever a shape, or the gilding, below changes, so that it is made again.
        private const string ShapeStamp = "picture-frame-v4", GiltStamp = "frame-gilt-v2";
        private const float Behind = 0.006f;   // how far the painting is from the wall, metres
        // How much of a gilt moulding its picture covers: longer than any rail, so that its worn places never come round again, and wider than the moulding is.
        private static readonly Vector2 GiltMetres = new Vector2(1.3f, 0.0406f);
        private static readonly Color OldOak = new Color(0.46f, 0.39f, 0.33f);

        /// <summary>Where a picture is saved in its frame.</summary>
        public static string PathOf(string id) => $"{MadeModel.Folder}/{id}.prefab";

        /// <summary>The picture called <paramref name="id"/> in its frame, made when missing or out of date. Null outside HDRP, or when what it shows is not in the project.</summary>
        public static GameObject Build(string id, bool force = false)
        {
            // What it shows, the part of that (0..1, from the lower left corner), how high it is as painted, metres, and how brown its varnish and the smoke of the candles have made it.
            bool person = id != Landscape;
            string file = person ? Portraits + id.Substring("frame_".Length) + ".jpg" : DecorAssets.LandscapePath;
            Rect part = person ? new Rect(0f, 0f, 1f, 1f) : new Rect(0.4f, 0.33f, 0.569f, 0.333f);
            float painted = person ? 0.86f : 0.56f;
            Color varnish = id == Landscape ? new Color(0.6f, 0.54f, 0.46f)   // it hangs by a torch, and its sky burned white there
                : id == Lady || id == PrayerBook ? new Color(0.88f, 0.83f, 0.74f) : new Color(1f, 0.97f, 0.91f);   // the men are painted dark on dark

            Texture2D picture = person ? Portrait(file) : AssetDatabase.LoadAssetAtPath<Texture2D>(file);
            Material oak = OakFurniture.LitAt(Materials + "Frame_Oak.mat"), gilt = Gilt(), iron = JawTrap.Iron();
            if (picture == null || oak == null || gilt == null || iron == null) return null;
            ManorArt.Oak(oak, OldOak);
            Material paint = Painted(person ? PortraitName + System.IO.Path.GetFileNameWithoutExtension(file) : PaintingName + "Hill", picture, varnish);
            string stamp = $"{ShapeStamp} {picture.width}x{picture.height}";
            if (!force && MadeModel.IsMade(PathOf(id), stamp, out GameObject made)) return made;

            float wide = painted * picture.width * part.width / (picture.height * part.height) + Rail * 2f, high = painted + Rail * 2f;
            MeshPen wood = new MeshPen(), edge = new MeshPen(), panel = new MeshPen(), held = new MeshPen();
            Moulding(wood, wide, high, Wood());
            wood.Face(Vector3.back, new Vector3(-wide * 0.5f, 0f, 0.0005f), new Vector3(-wide * 0.5f, high, 0.0005f), new Vector3(wide * 0.5f, high, 0.0005f), new Vector3(wide * 0.5f, 0f, 0.0005f));
            Moulding(edge, wide, high, Bead());
            Panel(panel, wide * 0.5f - Rail + 0.001f, Rail - 0.001f, high - Rail + 0.001f, part);
            var parts = new List<MadeModel.Part> { Part("Frame", wood, id, oak), Part("Gilt", edge, id, gilt, false), Part("Painting", panel, id, paint, false) };
            if (id == AtPrayer)
            {
                Bands(held, wide * 0.5f, high);
                parts.Add(Part(BandsName, held, id, iron));
            }
            else if (id != Lady)
            {
                Ring(held, high);
                parts.Add(Part("Ring", held, id, iron));
            }
            return MadeModel.SavePrefab(PathOf(id), stamp, parts.ToArray());
        }

        private static MadeModel.Part Part(string name, MeshPen pen, string id, Material material, bool casts = true)
        {
            string file = $"{id}_{name.ToLowerInvariant()}";
            return new MadeModel.Part(name, MadeModel.Save(pen.ToMesh(file), $"{MadeModel.Folder}/{file}.asset"), new[] { material }, Vector3.zero, Quaternion.identity, Vector3.one, casts);
        }

        // ---- The shape ----

        // The mouldings: how far in from the frame's outer edge (x), and how far out from the wall (y), metres.
        // Of oak: a flat band with its edge taken off, a step down, and a hollow.
        private static Vector2[] Wood()
        {
            var line = new List<Vector2> { new Vector2(0f, 0f), new Vector2(0f, 0.026f), new Vector2(0.005f, 0.031f), new Vector2(0.022f, 0.031f), new Vector2(0.025f, 0.027f) };
            for (int i = 0; i <= 6; i++) line.Add(new Vector2(0.064f - 0.035f * Mathf.Cos(i * 15f * Mathf.Deg2Rad), 0.027f - 0.017f * Mathf.Sin(i * 15f * Mathf.Deg2Rad)));
            return line.ToArray();
        }

        // And gilt: a round bead, and a slope from it down to the painting.
        private static Vector2[] Bead()
        {
            var line = new List<Vector2>();
            for (int i = 0; i <= 6; i++) line.Add(new Vector2(0.0715f - 0.0075f * Mathf.Cos(i * 30f * Mathf.Deg2Rad), 0.01f + 0.0075f * Mathf.Sin(i * 30f * Mathf.Deg2Rad)));
            line.Add(new Vector2(Rail, Behind));
            return line.ToArray();
        }

        // A moulding laid round all four sides, its corners mitred. Bends of less than fifty degrees are drawn round.
        private static void Moulding(MeshPen pen, float wide, float high, Vector2[] line)
        {
            Vector2 Facing(int stretch)
            {
                Vector2 d = line[stretch + 1] - line[stretch];
                return new Vector2(-d.y, d.x).normalized;
            }
            Vector2 At(int point, int stretch)
            {
                int next = point == stretch ? stretch - 1 : stretch + 1;
                Vector2 own = Facing(stretch);
                if (next < 0 || next > line.Length - 2) return own;
                Vector2 other = Facing(next);
                return Vector2.Angle(own, other) < 50f ? (own + other).normalized : own;
            }
            for (int side = 0; side < 4; side++)
            {
                Vector2 outward = side == 0 ? Vector2.down : side == 1 ? Vector2.right : side == 2 ? Vector2.up : Vector2.left, along = new Vector2(-outward.y, outward.x);
                float half = (side % 2 == 0 ? wide : high) * 0.5f, off = (side % 2 == 0 ? high : wide) * 0.5f, laid = 0f;
                pen.PictureFrom = new Vector2(0.71f * side, 0.23f * side);   // each rail is a piece of wood of its own
                (Vector3, Vector3, Vector2) Corner(float end, int point, int stretch, float across)
                {
                    float reach = end * (half - line[point].x);
                    Vector2 at = outward * (off - line[point].x) + along * reach, facing = At(point, stretch);
                    return (new Vector3(at.x, at.y + high * 0.5f, line[point].y), new Vector3(-outward.x * facing.x, -outward.y * facing.x, facing.y), new Vector2(reach, across));
                }
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    float next = laid + (line[i + 1] - line[i]).magnitude;
                    pen.Quad(Corner(-1f, i, i, laid), Corner(1f, i, i, laid), Corner(1f, i + 1, i, next), Corner(-1f, i + 1, i, next));
                    laid = next;
                }
            }
            pen.PictureFrom = Vector2.zero;
        }

        private static void Panel(MeshPen pen, float half, float low, float top, Rect shown)
        {
            (Vector3, Vector3, Vector2) Corner(float side, float up) =>   // seen from the front, +x is to the left
                (new Vector3(-side * half, up > 0f ? top : low, Behind - 0.0005f), Vector3.forward, shown.position + Vector2.Scale(shown.size, new Vector2(side * 0.5f + 0.5f, up)));
            pen.Quad(Corner(-1f, 0f), Corner(1f, 0f), Corner(1f, 1f), Corner(-1f, 1f));
        }

        // An iron ring let into the top of the frame, and the nail in the wall that it hangs on.
        private static void Ring(MeshPen pen, float high)
        {
            const float round = 0.015f, thick = 0.0024f;
            var middle = new Vector3(0f, high + 0.011f, 0.011f);
            var line = new List<Vector3>();
            for (int i = 0; i <= 18; i++) line.Add(middle + new Vector3(Mathf.Cos(i * 20f * Mathf.Deg2Rad), Mathf.Sin(i * 20f * Mathf.Deg2Rad), 0f) * round);
            pen.Tube(line, line.ConvertAll(_ => thick), 8);
            var nail = new Vector3(0f, middle.y + round - thick - 0.003f, 0f);
            pen.Rod(nail, nail + Vector3.forward * 0.021f, 0.003f, 0.0004f, 6);
            pen.Rod(nail + Vector3.forward * 0.019f, nail + Vector3.forward * 0.024f, 0.0065f, 0.002f, 6);
        }

        // Two bands of flat iron, along its top and its bottom: each is nailed to the wall on both sides, bent up the sides of the frame and laid over it, and nailed there too.
        private static void Bands(MeshPen pen, float half, float high)
        {
            const float thick = 0.004f, broad = 0.036f, front = 0.031f, inset = 0.0215f, reach = 0.08f, bend = 0.005f;
            pen.PictureSlant = 0.31f;
            foreach (float level in new[] { inset, high - inset })
            {
                // The way of one half of a band, from the wall to the front of the frame, with a point just before and just after each bend, which keeps the stretches between them flat.
                Vector3 At(float side, float x, float z) => new Vector3(side * (half + x), level, z);
                const float mid = thick * 0.5f;
                Vector3[] Way(float side) => new[]
                {
                    At(side, reach, mid), At(side, mid + bend, mid), At(side, mid, mid), At(side, mid, mid + bend),
                    At(side, mid, front + mid - bend), At(side, mid, front + mid), At(side, mid - bend, front + mid),
                };
                var way = new List<Vector3>(Way(-1f));
                Vector3[] back = Way(1f);
                System.Array.Reverse(back);
                way.AddRange(back);
                pen.PictureFrom = new Vector2(0f, level);
                pen.Bar(way, Vector3.up, thick, broad, 0.0008f);
                foreach (float side in new[] { -1f, 1f })
                {
                    pen.Rod(At(side, reach - 0.022f, thick - 0.001f), At(side, reach - 0.022f, thick + 0.007f), 0.0105f, 0.0045f, 5);
                    pen.Rod(At(side, -0.016f, front + thick - 0.001f), At(side, -0.016f, front + thick + 0.007f), 0.0105f, 0.0045f, 5);
                }
            }
        }

        // ---- What it is made of ----

        // A portrait as it was cut: Unity would squeeze it to the nearest power of two.
        private static Texture2D Portrait(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return null;
            if (importer.npotScale != TextureImporterNPOTScale.None || importer.wrapMode != TextureWrapMode.Clamp || importer.textureCompression != TextureImporterCompression.CompressedHQ || importer.anisoLevel != 4)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.anisoLevel = 4;   // one walks past them: they are mostly seen from the side
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Painted(string name, Texture2D picture, Color varnish)
        {
            Material material = OakFurniture.LitAt($"{Materials}{name}.mat");
            material.SetTexture("_BaseColorMap", picture);
            material.SetTextureScale("_BaseColorMap", Vector2.one);
            material.SetTextureOffset("_BaseColorMap", Vector2.zero);
            material.SetColor("_BaseColor", varnish);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.28f);
            material.SetFloat("_DoubleSidedEnable", 0f);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Gilt()
        {
            Material gilt = MadeSurface.Build(Materials + "Frame_Gilt.mat", MadeModel.Folder + "/frame_gilt", GiltStamp, GiltAt, 2048, 64, GiltMetres, TextureWrapMode.Repeat);
            if (gilt == null) return null;
            gilt.SetTextureScale("_BaseColorMap", new Vector2(1f / GiltMetres.x, 1f / GiltMetres.y));   // the frame is laid out in metres
            EditorUtility.SetDirty(gilt);
            return gilt;
        }

        // Gold leaf, thin with age: where it is rubbed, most of all along the top of the bead, the red clay it was laid on shows through.
        private static (Color32 colour, Color32 mask, float height) GiltAt(float u, float v)
        {
            float clouds = RingNoise.Layered(3.7f, u * 37f, v, 37, 1), grain = RingNoise.Layered(9.2f, u * 420f, v * 13f, 420, 13), top = Mathf.Clamp01(1f - Mathf.Abs(v - 0.29f) / 0.24f);
            float rubbed = Ramp(0.6f, 0.74f, 0.62f * clouds + 0.26f * grain + 0.14f * top);
            Vector3 gold = new Vector3(0.87f, 0.68f, 0.36f) * (0.8f + 0.3f * grain), clay = new Vector3(0.4f, 0.18f, 0.115f) * (0.8f + 0.4f * grain);
            return (Stored(Vector3.Lerp(gold, clay, rubbed)), new Color32(Byte(1f - rubbed), 255, 0, Byte(Mathf.Lerp(0.54f - 0.2f * clouds, 0.3f, rubbed))), 0.0002f * (clouds - 0.5f) - 0.0001f * rubbed);
        }
    }
}
