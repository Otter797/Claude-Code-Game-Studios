using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Old bones to build with. The long ones are made entirely here, their shapes and their picture: the two knuckles at a thigh
    /// bone's lower end, a shin's flat top, a thigh bone's ball beside its knob, the round head of an upper arm, and the shafts
    /// between them. The skulls and the jaw are those on the "Sacrifice Table" by DivyeSh.PanchAl (CC BY 4.0, see CREDITS.md), the
    /// blood washed off their picture and the rest browned with age.
    /// </summary>
    public static class OldBones
    {
        /// <summary>The kinds of ends.</summary>
        public const int Knuckles = 0, Plateau = 1, Ball = 2, Arm = 3, Shapes = 4;
        /// <summary>How an end is painted: pale or brown and dark towards its shaft, as those are that stick out of a stack, or with light all round it.</summary>
        public const int Pale = 0, Brown = 1, Free = 2;

        // Raised whenever a picture's recipe below changes, so that it is made again.
        private const string SkullStamp = "bones-v2", EndStamp = "bone-ends-v3";
        private const string ModelPath = "Assets/Gravelight/Models/Decor/sacrifice_table.glb", ModelMaterial = "Sacrifice_table_Mat";
        private const string Materials = "Assets/Gravelight/Materials/Decor/", SkullPictures = MadeModel.Folder + "/bones_old", EndPictures = MadeModel.Folder + "/bone_ends";

        /// <summary>One bone by itself, ready to be laid.</summary>
        public sealed class Bone
        {
            /// <summary>Its points, which way it faces there, and where they are on its picture.</summary>
            public Vector3[] At, Normals;
            public Vector2[] Picture;
            /// <summary>Its faces: three points each.</summary>
            public int[] Corners;
            /// <summary>Half as wide, as high and as deep as it is.</summary>
            public Vector3 Half;

            /// <summary>Puts it about <paramref name="origin"/>, turns it, and makes it this many times as large.</summary>
            public Bone Set(Vector3 origin, Quaternion turn, float times)
            {
                var box = new Bounds();
                for (int i = 0; i < At.Length; i++)
                {
                    At[i] = turn * (At[i] - origin) * times;
                    Normals[i] = turn * Normals[i];
                    if (i == 0) box = new Bounds(At[0], Vector3.zero);
                    box.Encapsulate(At[i]);
                }
                Half = box.extents;
                return this;
            }

            /// <summary>The box round it.</summary>
            public Bounds Box()
            {
                var box = new Bounds(At[0], Vector3.zero);
                foreach (Vector3 p in At) box.Encapsulate(p);
                return box;
            }
        }

        // ---- The ends of long bones. Centimetres: an end looks along +Z, and its shaft runs back from the origin. ----

        private static float Egg(Vector3 p, float x, float y, float z, float wide, float high, float deep, float slant = 0f)
        {
            p = new Vector3(p.x - x, p.y - y, p.z - z);
            if (slant != 0f) p = new Vector3(p.x + slant * p.y, p.y - slant * p.x, p.z);
            Vector3 a = new Vector3(p.x / wide, p.y / high, p.z / deep), b = new Vector3(a.x / wide, a.y / high, a.z / deep);
            float k = a.magnitude, l = b.magnitude;
            return l < 1e-5f ? -Mathf.Min(wide, Mathf.Min(high, deep)) : k * (k - 1f) / l;
        }

        private static float Ball_(Vector3 p, float x, float y, float z, float radius) => new Vector3(p.x - x, p.y - y, p.z - z).magnitude - radius;

        // Two bodies grown together; one taken out of the other.
        private static float Soft(float a, float b, float within)
        {
            float h = Mathf.Max(within - Mathf.Abs(a - b), 0f) / within;
            return Mathf.Min(a, b) - h * h * within * 0.25f;
        }
        private static float Without(float a, float b, float within) => -Soft(-a, b, within);

        // The shaft: "thick" where it begins, and from "to" on only "thin".
        private static float Shaft(Vector3 p, float from, float thick, float to, float thin)
        {
            float z = Mathf.Min(p.z, from);
            return new Vector3(p.x, p.y, p.z - z).magnitude - Mathf.SmoothStep(thick, thin, (from - z) / (from - to));
        }

        /// <summary>How far a point is from the surface of an end, about; less than nothing within it. Centimetres.</summary>
        internal static float Field(int shape, Vector3 p)
        {
            switch (shape)
            {
                case Knuckles:
                    float knuckles = Soft(Egg(p, -2.2f, -0.35f, 0f, 1.95f, 3f, 2.5f, -0.17f), Egg(p, 2.25f, -0.3f, 0.1f, 2f, 2.9f, 2.6f, 0.2f), 0.7f);
                    return Soft(Soft(knuckles, Egg(p, 0f, 1.25f, -0.7f, 2.6f, 1.55f, 2f), 0.8f), Shaft(p, -1.7f, 1.8f, -8f, 1.4f), 1.9f);
                case Plateau:
                    // A flat oval with rounded edges, two shallow cups in it, the ridge between them, and a notch at the back.
                    const float round = 0.75f;
                    float side = (new Vector2(p.x / 3.9f, p.y / 2.75f).magnitude - 1f) * 3f + round, deep = Mathf.Abs(p.z + 1.1f) - 1.1f + round;
                    float plate = new Vector2(Mathf.Max(side, 0f), Mathf.Max(deep, 0f)).magnitude + Mathf.Min(Mathf.Max(side, deep), 0f) - round;
                    plate = Without(Without(plate, Ball_(p, 1.85f, 0.1f, 4.05f, 4.4f), 0.35f), Ball_(p, -1.85f, 0.1f, 4.05f, 4.4f), 0.35f);
                    plate = Soft(Without(plate, Egg(p, 0f, -3.2f, -1f, 1f, 1.2f, 2.4f), 0.6f), Egg(p, 0f, 0.1f, -0.2f, 0.5f, 0.85f, 0.55f), 0.4f);
                    return Soft(plate, Shaft(p, -2.3f, 2f, -9f, 1.35f), 2f);
                case Ball:
                    float ball = Without(Ball_(p, -1.75f, 0.35f, 0.3f, 2.35f), Ball_(p, -1.95f, 0.5f, 2.85f, 0.55f), 0.25f);
                    ball = Soft(Soft(ball, Egg(p, 0.35f, 0f, -1.7f, 2.6f, 1.6f, 1.7f), 0.5f), Egg(p, 2.35f, -0.25f, -1.1f, 1.75f, 2.2f, 2.3f), 0.6f);
                    return Soft(ball, Shaft(p, -2.2f, 1.8f, -8f, 1.4f), 1.8f);
                default:
                    float arm = Soft(Egg(p, -0.45f, 0f, -0.1f, 2.7f, 2.55f, 2.4f), Egg(p, 1.95f, 0.95f, -0.7f, 1.25f, 1.4f, 1.7f), 0.35f);
                    return Soft(Soft(arm, Egg(p, 2.1f, -1f, -0.9f, 0.95f, 1f, 1.4f), 0.35f), Shaft(p, -1.5f, 1.8f, -8f, 1.2f), 1.7f);
            }
        }

        // Rays to its surface start here: well inside, about its middle.
        private static Vector3 Middle(int shape) => shape == Knuckles ? new Vector3(0f, 0.2f, -0.9f) : shape == Plateau ? new Vector3(0f, 0f, -1.2f) : new Vector3(0.1f, 0.05f, -0.9f);

        // The outermost point of an end from "from" this way.
        private static Vector3 Hit(int shape, Vector3 from, Vector3 way)
        {
            const float step = 0.12f;
            float inside = 9f;
            while (inside > step && Field(shape, from + way * inside) > 0f) inside -= step;
            float outside = inside + step;
            for (int i = 0; i < 9; i++)
            {
                float half = (inside + outside) * 0.5f;
                if (Field(shape, from + way * half) > 0f) outside = half;
                else inside = half;
            }
            return from + way * inside;
        }

        private static Vector3 Facing(int shape, Vector3 p)
        {
            const float e = 0.05f;
            float Slope(Vector3 way) => Field(shape, p + way * e) - Field(shape, p - way * e);
            return new Vector3(Slope(Vector3.right), Slope(Vector3.up), Slope(Vector3.forward)).normalized;
        }

        // ---- Their meshes ----

        // Its picture goes this far round an end from its foremost point (degrees), and gives the front of it more room than the back.
        private const float Turned = 168f, Bent = 0.85f, Fills = 0.96f;
        private const int Around = 12, Squares = 4;

        private static Vector3 Way(float turned, float around) => new Vector3(Mathf.Sin(turned * Mathf.Deg2Rad) * Mathf.Cos(around), Mathf.Sin(turned * Mathf.Deg2Rad) * Mathf.Sin(around), Mathf.Cos(turned * Mathf.Deg2Rad));

        private sealed class Maker
        {
            public readonly List<Vector3> At = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<Vector2> Picture = new List<Vector2>();
            public readonly List<int> Corners = new List<int>();

            public int Add(Vector3 at, Vector3 facing, Vector2 picture)
            {
                At.Add(at);
                Normals.Add(facing);
                Picture.Add(picture);
                return At.Count - 1;
            }

            // A face, turned the way its corners look.
            public void Face(int a, int b, int c)
            {
                bool wrong = Vector3.Dot(Vector3.Cross(At[b] - At[a], At[c] - At[a]), Normals[a] + Normals[b] + Normals[c]) < 0f;
                Corners.AddRange(wrong ? new[] { a, c, b } : new[] { a, b, c });
            }

            // Those between two rings of as many points, the second right after the first.
            public void Band(int first, int second, int points, bool closed)
            {
                for (int i = 0; i < (closed ? points : points - 1); i++)
                {
                    int next = (i + 1) % points;
                    Face(first + i, first + next, second + i);
                    Face(first + next, second + next, second + i);
                }
            }

            public Bone Done() => new Bone { At = At.ToArray(), Normals = Normals.ToArray(), Picture = Picture.ToArray(), Corners = Corners.ToArray() };
        }

        // An end from its foremost point round to the last of "rings" (degrees). "turn" puts it where it belongs.
        private static void Cap(Maker maker, int shape, int paint, float[] rings, System.Func<Vector3, Vector3> place, System.Func<Vector3, Vector3> turn)
        {
            Vector3 middle = Middle(shape);
            Vector2 square = new Vector2(shape + 0.5f, paint + 0.5f) / Squares;
            int Point(float turned, float around)
            {
                Vector3 p = Hit(shape, middle, Way(turned, around));
                float out_ = Mathf.Pow(turned / Turned, Bent) * 0.5f * Fills / Squares;
                return maker.Add(place(p), turn(Facing(shape, p)), square + new Vector2(Mathf.Cos(around), Mathf.Sin(around)) * out_);
            }
            int tip = Point(0f, 0f), last = 0;
            for (int r = 0; r < rings.Length; r++)
            {
                int first = maker.At.Count;
                for (int i = 0; i < Around; i++) Point(rings[r], i * 2f * Mathf.PI / Around);
                if (r == 0)
                    for (int i = 0; i < Around; i++) maker.Face(tip, first + i, first + (i + 1) % Around);
                else maker.Band(last, first, Around, true);
                last = first;
            }
        }

        /// <summary>The end of a long bone and a little of its shaft, as much as is seen of one that lies in a stack: its foremost point at z = 0, about the middle of its outline. Metres.</summary>
        /// <param name="mirrored">Its picture the other way round, so that not all of a kind are alike. For the two kinds that are the same on both sides.</param>
        internal static Bone End(int shape, int paint, bool mirrored = false)
        {
            var maker = new Maker();
            Cap(maker, shape, paint, new[] { 24f, 48f, 72f, 100f, 146f }, p => p, n => n);
            Bone end = maker.Done();
            if (mirrored) end.Picture = System.Array.ConvertAll(end.Picture, p => new Vector2((2f * shape + 1f) / Squares - p.x, p.y));
            Bounds box = end.Box();
            return end.Set(new Vector3(box.center.x, box.center.y, box.max.z), Quaternion.identity, 0.01f);
        }

        /// <summary>A whole long bone, <paramref name="length"/> metres long: one end looks to the front, with its foremost point at z = 0, the other back.</summary>
        public static Bone Whole(int front, int back, float length, int paint = Free)
        {
            var maker = new Maker();
            float[] rings = { 24f, 48f, 72f, 96f };
            // The two ends' own origins are this far apart; between them the shaft is bent a little.
            float Foremost(int shape)
            {
                var alone = new Maker();
                Cap(alone, shape, paint, rings, p => p, n => n);
                return alone.Done().Box().max.z;
            }
            float ahead = Foremost(front), apart = length * 100f - ahead - Foremost(back);
            Vector3 Bow(Vector3 p) => p + Vector3.up * (0.7f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(-p.z / apart)));
            Vector3 Behind(Vector3 p) => Bow(new Vector3(-p.x, p.y, -apart - p.z));
            Cap(maker, front, paint, rings, Bow, n => n);
            Cap(maker, back, paint, rings, Behind, n => new Vector3(-n.x, n.y, -n.z));
            // The shaft, ring by ring from where the front end's last one is to where the back end's is.
            int last = -1;
            void Ring(int shape, bool behind, float at, bool edge)
            {
                int first = maker.At.Count;
                Vector3 axis = Middle(shape);
                for (int i = 0; i <= Around; i++)
                {
                    float around = i * 2f * Mathf.PI / Around, own = behind ? Mathf.PI - around : around;
                    Vector3 p = edge ? Hit(shape, axis, Way(rings[rings.Length - 1], own)) : Hit(shape, new Vector3(axis.x, axis.y, at), new Vector3(Mathf.Cos(own), Mathf.Sin(own), 0f)), n = Facing(shape, p);
                    if (behind) (p, n) = (Behind(p), new Vector3(-n.x, n.y, -n.z));
                    else p = Bow(p);
                    maker.Add(p, n, new Vector2((front + 0.02f + 0.96f * i / Around) / Squares, (3f + 0.02f + 0.96f * Mathf.Clamp01((ahead - p.z) / (length * 100f))) / Squares));
                }
                if (last >= 0) maker.Band(last, first, Around + 1, false);
                last = first;
            }
            float[] along = { -2.6f, -4.2f, -6.6f, -10f };
            Ring(front, false, 0f, true);
            foreach (float z in along) Ring(front, false, z, false);
            Ring(front, false, -apart * 0.5f, false);
            for (int i = along.Length - 1; i >= 0; i--) Ring(back, true, along[i], false);
            Ring(back, true, 0f, true);
            Bone whole = maker.Done();
            Bounds box = whole.Box();
            return whole.Set(new Vector3(0f, 0f, box.max.z), Quaternion.identity, 0.01f);
        }

        // ---- Their picture: four kinds side by side, and one over the other pale ones, brown ones, those with light all round, and shafts ----

        /// <summary>What the long bones are drawn with. Null outside HDRP.</summary>
        internal static Material Ends()
        {
            Material ends = MadeSurface.Build(Materials + "Bone_Ends.mat", EndPictures, EndStamp, PaintEnd, 1024, 1024, Vector2.one * 0.64f, TextureWrapMode.Clamp);
            if (ends == null) return null;
            // Greyer than the skulls, which one is to see first.
            ends.SetColor("_BaseColor", new Color(0.83f, 0.82f, 0.85f));
            EditorUtility.SetDirty(ends);
            return ends;
        }

        // What is found out about an end's surface, point by point of its own square: how far behind its front it lies (centimetres), and how open to the light it is (0..1).
        private const int Fine = 128;
        private static readonly Dictionary<int, Vector2[]> Found = new Dictionary<int, Vector2[]>();

        private static Vector2 Look(int shape, float x, float y)
        {
            if (!Found.TryGetValue(shape, out Vector2[] seen))
            {
                seen = new Vector2[Fine * Fine];
                float front = float.MinValue;
                for (int i = 0; i < seen.Length; i++)
                {
                    float across = ((i % Fine + 0.5f) / Fine * 2f - 1f) / Fills, up = ((i / Fine + 0.5f) / Fine * 2f - 1f) / Fills;
                    float turned = Turned * Mathf.Pow(Mathf.Min(1f, Mathf.Sqrt(across * across + up * up)), 1f / Bent);
                    Vector3 p = Hit(shape, Middle(shape), Way(turned, Mathf.Atan2(up, across))), n = Facing(shape, p);
                    float open = 0f;
                    foreach (float off in Offs) open += Mathf.Clamp01(Field(shape, p + n * off) / off) / Offs.Length;
                    seen[i] = new Vector2(p.z, open);
                    front = Mathf.Max(front, p.z);
                }
                for (int i = 0; i < seen.Length; i++) seen[i].x = front - seen[i].x;
                Found[shape] = seen;
            }
            float fx = Mathf.Clamp(x * Fine - 0.5f, 0f, Fine - 1.001f), fy = Mathf.Clamp(y * Fine - 0.5f, 0f, Fine - 1.001f);
            int ix = (int)fx, iy = (int)fy;
            return Vector2.Lerp(Vector2.Lerp(seen[iy * Fine + ix], seen[iy * Fine + ix + 1], fx - ix), Vector2.Lerp(seen[(iy + 1) * Fine + ix], seen[(iy + 1) * Fine + ix + 1], fx - ix), fy - iy);
        }
        private static readonly float[] Offs = { 0.3f, 0.7f, 1.4f };

        private static readonly Vector3 Dust = new Vector3(0.17f, 0.115f, 0.065f);

        // How bone darkens with age, from the paler parts (0) to the browner ones (1).
        private static Vector3 Tone(float age) => Vector3.Lerp(new Vector3(0.89f, 0.82f, 0.69f), new Vector3(0.6f, 0.505f, 0.39f), age);

        /// <summary>A point of the long bones' picture.</summary>
        internal static (Color32 colour, Color32 mask, float height) PaintEnd(float u, float v)
        {
            int column = (int)(u * Squares), row = (int)(v * Squares);
            float x = u * Squares - column, y = v * Squares - row, kind = 3.1f + 13f * column + 31f * row;
            bool shaft = row == 3;
            Vector2 look = shaft ? new Vector2(0f, 1f) : Look(column, x, y);
            // Across a shaft its picture closes round it. What is uneven on it runs along it.
            float Layers(float k, float across, float up) => RingNoise.Layered(kind + k, x * across, y * up, shaft ? (int)across : 997, 997);
            float clouds = shaft ? Layers(0f, 4f, 3f) : Layers(0f, 4f, 4f), grain = shaft ? Layers(2.7f, 40f, 9f) : Layers(2.7f, 30f, 30f);
            Vector3 bone = Vector3.Scale(new Vector3(0.79f, 0.735f, 0.64f), Tone(Ramp(0.4f, 0.7f, clouds))) * (0.88f + 0.24f * grain);
            if (row == Brown) bone = Vector3.Scale(bone, new Vector3(0.74f, 0.63f, 0.52f));

            // Where it was knocked or lay damp its smooth skin is gone, and the bone is a brown sponge.
            float worn = Ramp(0.62f, 0.66f, Layers(7.3f, shaft ? 6f : 5f, 5f)) * Ramp(0.5f, 0.8f, look.y), sponge = RingNoise.At(kind + 9.1f, x * 48f, y * 48f, shaft ? 48 : 997, 997);
            bone = Vector3.Lerp(bone, new Vector3(0.5f, 0.355f, 0.215f) * Mathf.Lerp(0.55f, 1.15f, sponge), worn * 0.7f);
            // Fine cracks; along a shaft they are long.
            float run = RingNoise.At(kind + 4.4f, x * (shaft ? 9f : 6f), y * (shaft ? 2f : 6f), shaft ? 9 : 997, 997), crack = Ramp(0.965f, 0.995f, 1f - Mathf.Abs(2f * run - 1f)) * (1f - worn);
            bone *= Mathf.Lerp(1f, 0.68f, crack);

            // Dirt fills its hollows. In a stack it is the darker the further back it lies.
            float open = look.y, back = shaft ? 0f : row == Free ? 0.2f * Ramp(3f, 8f, look.x) : 0.94f * Ramp(1.6f, 6.4f, look.x);
            bone = Vector3.Lerp(Vector3.Lerp(Dust, bone, Ramp(0.12f, 0.8f, open)), Dust * 0.5f, back);
            float height = 0.00025f * grain - 0.0012f * worn - 0.0009f * worn * (1f - sponge) - 0.0005f * crack;
            return (Stored(bone), new Color32(0, Byte(Mathf.Lerp(0.3f, 1f, open) * (1f - 0.6f * back)), 0, Byte(Mathf.Lerp(0.16f + 0.14f * (1f - grain), 0.04f, worn))), height);
        }

        // ---- The skulls ----

        /// <summary>The model that the skulls come from; null when it is not in the project.</summary>
        internal static GameObject Table() => AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);

        /// <summary>A skull of the table's (or its jaw) one metre high: it stands on y = 0 about its own middle and looks along +Z.</summary>
        internal static Bone Skull(GameObject table, string named)
        {
            MeshFilter part = System.Array.Find(table.GetComponentsInChildren<MeshFilter>(true), f => f.name.StartsWith(named));
            if (part == null) throw new System.InvalidOperationException($"{ModelPath} has no part called {named}");
            Matrix4x4 stand = part.transform.localToWorldMatrix, upright = stand.inverse.transpose;
            var skull = new Bone { At = part.sharedMesh.vertices, Normals = part.sharedMesh.normals, Picture = part.sharedMesh.uv, Corners = part.sharedMesh.triangles };
            for (int i = 0; i < skull.At.Length; i++)
            {
                skull.At[i] = stand.MultiplyPoint3x4(skull.At[i]);
                skull.Normals[i] = upright.MultiplyVector(skull.Normals[i]).normalized;
            }
            if (stand.determinant < 0f)
                for (int t = 0; t < skull.Corners.Length; t += 3) (skull.Corners[t + 1], skull.Corners[t + 2]) = (skull.Corners[t + 2], skull.Corners[t + 1]);
            // Where its picture is turned over or moved, the points are given their true places on it.
            Material material = part.GetComponent<Renderer>().sharedMaterial;
            Vector2 scale = material.GetTextureScale("baseColorTexture"), from = material.GetTextureOffset("baseColorTexture");
            for (int i = 0; i < skull.Picture.Length; i++) skull.Picture[i] = Vector2.Scale(skull.Picture[i], scale) + from;
            Bounds box = skull.Box();
            return skull.Set(new Vector3(box.center.x, box.min.y, box.center.z), Quaternion.identity, 1f / box.size.y);
        }

        /// <summary>What the skulls are drawn with: the model's own picture without its blood, brown in its cracks and hollows, and dull. Null outside HDRP.</summary>
        internal static Material Skulls(GameObject table, string name, Color tint)
        {
            Material from = ModelMaterials.Named(table, ModelMaterial);
            if (from == null) return null;
            var painted = from.GetTexture("baseColorTexture") as Texture2D;
            var worn = from.GetTexture("metallicRoughnessTexture") as Texture2D;
            if (painted == null || worn == null) return null;
            Color32[] colours = null, shades = null;   // read when they are first asked for: most often the pictures are there already
            Vector3[] places = null;
            int wide = painted.width, high = painted.height;
            (Color32, Color32, float) Paint(float u, float v)
            {
                colours ??= ModelMaterials.Texels(painted);
                shades ??= ModelMaterials.Texels(worn);
                places ??= Places(table, wide, high);
                int texel = (int)(v * high) * wide + (int)(u * wide);
                Color32 c = colours[texel];
                return Aged(new Vector3(c.r, c.g, c.b) / 255f, shades[(int)(v * worn.height) * worn.width + (int)(u * worn.width)].r / 255f, places[texel]);
            }
            Material bone = MadeSurface.Build(Materials + name + ".mat", SkullPictures, SkullStamp, Paint, wide, high, Vector2.one, TextureWrapMode.Clamp, maps: Maps.Mask);
            if (bone == null) return null;
            bone.SetColor("_BaseColor", tint);
            bone.SetTexture("_NormalMap", from.GetTexture("normalTexture"));
            HDMaterial.ValidateMaterial(bone);
            EditorUtility.SetDirty(bone);
            return bone;
        }

        // For each point of the skulls' picture, where on a skull one metre high it lies: what age did to it can then run on
        // across the seams between the pieces of its picture.
        private static Vector3[] Places(GameObject table, int wide, int high)
        {
            var places = new Vector3[wide * high];
            var known = new bool[places.Length];
            foreach (string named in Names)
            {
                Bone skull = Skull(table, named);
                for (int t = 0; t < skull.Corners.Length; t += 3)
                {
                    int i = skull.Corners[t], j = skull.Corners[t + 1], k = skull.Corners[t + 2];
                    Vector2 size = new Vector2(wide, high), a = Vector2.Scale(skull.Picture[i], size), b = Vector2.Scale(skull.Picture[j], size) - a, c = Vector2.Scale(skull.Picture[k], size) - a;
                    float area = b.x * c.y - b.y * c.x;
                    if (Mathf.Abs(area) < 1e-6f) continue;
                    int left = Mathf.FloorToInt(a.x + Mathf.Min(0f, Mathf.Min(b.x, c.x))) - 1, right = Mathf.CeilToInt(a.x + Mathf.Max(0f, Mathf.Max(b.x, c.x))) + 1;
                    int low = Mathf.FloorToInt(a.y + Mathf.Min(0f, Mathf.Min(b.y, c.y))) - 1, top = Mathf.CeilToInt(a.y + Mathf.Max(0f, Mathf.Max(b.y, c.y))) + 1;
                    for (int y = low; y <= top; y++)
                        for (int x = left; x <= right; x++)
                        {
                            Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - a;
                            float second = (p.x * c.y - p.y * c.x) / area, third = (b.x * p.y - b.y * p.x) / area;
                            if (second < -0.001f || third < -0.001f || second + third > 1.001f) continue;
                            int texel = (y % high + high) % high * wide + (x % wide + wide) % wide;
                            places[texel] = skull.At[i] + (skull.At[j] - skull.At[i]) * second + (skull.At[k] - skull.At[i]) * third;
                            known[texel] = true;
                        }
                }
            }
            // A few points beyond the edge of each piece: a picture seen from afar is smeared over them.
            for (int pass = 0; pass < 6; pass++)
            {
                var before = (bool[])known.Clone();
                for (int i = 0; i < places.Length; i++)
                {
                    if (before[i]) continue;
                    foreach (int near in new[] { i - 1, i + 1, i - wide, i + wide })
                        if (near >= 0 && near < places.Length && before[near]) (places[i], known[i]) = (places[near], true);
                }
            }
            return places;
        }
        private static readonly string[] Names = { "Skull_low", "Skull2_low", "Skull3_low", "Skull4_low", "Jaw_low" };

        /// <summary>What becomes of a point of the skulls' picture: its colour as the model has it, how much light reaches it there (0..1), and where on a skull one metre high it is.</summary>
        internal static (Color32 colour, Color32 mask, float height) Aged(Vector3 bone, float open, Vector3 at)
        {
            // Blood is much redder than bone. Under it only light and shade are left of the picture: the bone is painted in.
            float blood = Ramp(0.1f, 0.24f, (bone.x - bone.y) / Mathf.Max(bone.x, 0.05f)), light = 0.3f * bone.x + 0.59f * bone.y + 0.11f * bone.z;
            bone = Vector3.Lerp(bone, new Vector3(0.79f, 0.735f, 0.64f) * Mathf.Clamp(0.62f + light, 0.72f, 1.04f), blood);
            at += Vector3.one * 20f;
            float clouds = RingNoise.Layered(at.x * 3.4f, at.y * 3.4f, at.z * 3.4f, 997, 997), grain = RingNoise.Layered(at.x * 34f, at.y * 34f, at.z * 34f, 9973, 9973);
            bone = Vector3.Scale(bone, Tone(Ramp(0.42f, 0.72f, clouds))) * (0.9f + 0.2f * grain);
            bone = Vector3.Lerp(Dust, bone, Ramp(0.3f, 0.95f, open));
            return (Stored(bone), new Color32(0, Byte(Mathf.Lerp(0.35f, 1f, open)), 0, Byte(0.13f + 0.12f * (1f - grain))), 0f);
        }

        /// <summary>What is between the bones and in their hollows: old dust that no light reaches. Null outside HDRP.</summary>
        internal static Material Hollow()
        {
            Material dark = OakFurniture.LitAt(Materials + "Bone_Dust.mat");
            if (dark == null) return null;
            dark.SetColor("_BaseColor", new Color(0.05f, 0.036f, 0.026f));
            dark.SetFloat("_Smoothness", 0.05f);
            HDMaterial.ValidateMaterial(dark);
            EditorUtility.SetDirty(dark);
            return dark;
        }
    }
}
