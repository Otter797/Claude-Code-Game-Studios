using System.Collections.Generic;
using System.Linq;
using Gravelight.Loot;
using UnityEditor;
using UnityEngine;
using static Gravelight.EditorTools.MadeSurface;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The strongbox with a dial for a lock, made entirely here: an oak chest that stands on the ends of its corner boards, bound in
    /// iron. Its lid lifts (see <see cref="LootInteractable.LidName"/>) and has on its underside the bolts that held it. It stands on
    /// y = 0 with its front to +Z. (A steel safe with a maker's plate stood in its place, six hundred years too young.)
    /// </summary>
    public static class Strongbox
    {
        /// <summary>Where it is saved.</summary>
        public const string PrefabPath = MadeModel.Folder + "/strongbox.prefab";
        /// <summary>The names of the parts that turn when its lock is worked: they are photographed apart (see <see cref="LockPictures"/>).</summary>
        public const string DialName = "Dial", HandleName = "Handle";
        /// <summary>How many numbers its dial is marked with. The last stands at the top, where counting begins, as twelve does on a clock.</summary>
        public const int DialNumbers = 40;
        /// <summary>How many pins come out of its lock's plate, one for each number that opens it.</summary>
        public const int Pins = 3;
        /// <summary>How far the dial and its handle reach from their middle, metres.</summary>
        public const float DialRadius = SafeLockView.DialSize * 0.5f / SafeLockView.PerMetre, HandleRadius = 0.0553f;
        /// <summary>Where the middle of the dial is, on the front of the box as it stands.</summary>
        public static readonly Vector3 DialAt = new Vector3(0f, 0.462f, Deep * 0.5f + PlateThick);

        /// <summary>Where its wood, its iron and its brass are.</summary>
        public const string OakPath = Materials + "Strongbox_Oak.mat", IronPath = Materials + "Strongbox_Iron.mat", BrassPath = Materials + "Strongbox_Dial.mat";

        // Raised whenever the shapes or the pictures below change, so that they are made again.
        private const string Stamp = "strongbox-v2", DialStamp = "strongbox-dial-v3", IronStamp = "strongbox-iron-v3";
        private const string Materials = "Assets/Gravelight/Materials/Decor/";
        private const int DialPixels = 1024, IronPixels = 1024;
        // How much of the iron its picture covers.
        private const float IronMetres = 0.5f;

        // The box: how wide and deep it is, where its floor is and where its boards end. Its feet are what its corner boards reach below that floor.
        private const float Wide = 0.98f, Deep = 0.52f, Feet = 0.19f, High = 0.73f;
        private const float Thick = 0.046f, CornerWide = 0.17f, CornerThick = 0.05f, Arris = 0.004f, Sunk = 0.0015f, Let = 0.005f;
        // The lid: it lies a hair above the boards, and reaches out over them at the front and at the sides.
        private const float LidThick = 0.052f, LidOver = 0.012f, LidOff = 0.0012f;
        // The iron: how wide and thick its bands are, how much thicker what lies over them, and where on the box they run.
        private const float Band = 0.042f, BandThick = 0.005f, StrapThick = 0.009f, Filed = 0.0012f, LowBand = 0.243f, HighBand = 0.688f, CornerStrap = 0.405f, LockStrap = 0.19f, SideStrap = 0.125f;
        private const float PlateThick = 0.006f, NailWide = 0.021f;
        // The three pins that come out of the lock's plate as its numbers are set, from the middle of the dial.
        private const float PinsUnder = SafeLockView.PinsUnder / SafeLockView.PerMetre, PinGap = SafeLockView.PinGap / SafeLockView.PerMetre;

        /// <summary>The strongbox, made when missing or out of date. Null outside HDRP.</summary>
        public static GameObject Build(bool force = false)
        {
            Material oak = Oak(), iron = Iron(), brass = Brass();
            if (oak == null || iron == null || brass == null) return null;
            if (!force && MadeModel.IsMade(PrefabPath, Stamp, out GameObject made)) return made;
            Mesh Saved(Mesh mesh, string of) => MadeModel.Save(mesh, $"{MadeModel.Folder}/strongbox_{of}_mesh.asset");
            Quaternion ahead = Quaternion.Euler(90f, 0f, 0f);   // what is turned on a lathe stands up: laid down, its top is its front
            return MadeModel.SavePrefab(PrefabPath, Stamp,
                new MadeModel.Part("Body", Saved(Joined("strongbox_body", BodyOak(), BodyIron(), LockBrass()), "body"), new[] { oak, iron, brass }, Vector3.zero, Quaternion.identity, Vector3.one),
                new MadeModel.Part(LootInteractable.LidName, Saved(Joined("strongbox_lid", LidOak(), LidIron()), "lid"), new[] { oak, iron }, new Vector3(0f, High, -Deep * 0.5f), Quaternion.identity, Vector3.one),
                new MadeModel.Part(DialName, Saved(DialShape(), "dial"), new[] { brass }, DialAt, ahead, Vector3.one),
                new MadeModel.Part(HandleName, Saved(HandleShape(), "handle"), new[] { iron }, DialAt + Vector3.forward * DialThick, ahead, Vector3.one));
        }

        // A number for something of a piece's part, 0..1.
        private static float Chance(int part, int what) => RingNoise.At(part, what * 7, 4, 997, 997);

        // Every part shows its own stretch of the wood or the iron.
        private static void From(MeshPen pen, int part) => pen.PictureFrom = new Vector2(3f * Chance(part, 1), 3f * Chance(part, 2));

        // One mesh of these, each with a material of its own.
        private static Mesh Joined(string name, params Mesh[] each)
        {
            var whole = new Mesh { name = name };
            whole.CombineMeshes(each.Select(m => new CombineInstance { mesh = m }).ToArray(), false, false);
            foreach (Mesh m in each) Object.DestroyImmediate(m);
            whole.RecalculateBounds();
            return whole;
        }

        // The first with the second in it, laid where "at" says.
        private static Mesh With(Mesh first, Mesh second, Matrix4x4 at)
        {
            var whole = new Mesh();
            whole.CombineMeshes(new[] { new CombineInstance { mesh = first, transform = Matrix4x4.identity }, new CombineInstance { mesh = second, transform = at } }, true, true);
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
            return whole;
        }

        // ---------- the wood ----------

        // The boards that the tables are made of, dark with age, smoke and wax.
        private static Material Oak()
        {
            Material old = ModelMaterials.Copy(OakFurniture.Oak(), OakPath);
            if (old == null) return null;
            ManorArt.Tint(old, new Color(0.76f, 0.68f, 0.6f));
            EditorUtility.SetDirty(old);
            return old;
        }

        private static Mesh BodyOak()
        {
            var pen = new MeshPen();
            int part = 0;
            float side = Wide * 0.5f, front = Deep * 0.5f, plank = (High - Feet) * 0.5f, inner = front - CornerThick + Let;
            foreach (float z in new[] { 1f, -1f })
            {
                foreach (float x in new[] { 1f, -1f })
                {
                    // A corner board. Its lower end is a foot, cut away on the inside in a curve.
                    float half = CornerWide * 0.5f;
                    (float, float, float) Row(float high, float wide) => x > 0f ? (high, half - wide, half) : (high, -half, wide - half);
                    From(pen, ++part);
                    pen.Board(new Vector3(x * (side - half), 0f, z * (front - CornerThick * 0.5f)), Vector3.right, Vector3.up, CornerThick, Arris,
                        Row(0f, 0.104f), Row(0.09f, 0.107f), Row(0.125f, 0.114f), Row(0.15f, 0.126f), Row(0.17f, 0.144f), Row(Feet, CornerWide), Row(High, CornerWide));
                }
                for (int i = 0; i < 2; i++)
                {
                    From(pen, ++part);
                    float reach = side - CornerWide + Let, high = Feet + (i + 0.5f) * plank, at = z * (front - Sunk - Thick * 0.5f);
                    pen.Bar(new[] { new Vector3(-reach, high, at), new Vector3(reach, high, at) }, Vector3.forward, plank, Thick, Arris);
                }
            }
            foreach (float x in new[] { 1f, -1f })
                for (int i = 0; i < 2; i++)
                {
                    From(pen, ++part);
                    float high = Feet + (i + 0.5f) * plank, at = x * (side - Sunk - Thick * 0.5f);
                    pen.Bar(new[] { new Vector3(at, high, -inner), new Vector3(at, high, inner) }, Vector3.right, plank, Thick, Arris);
                }
            // Its floor, and the till at one end: a small box with a lid of its own, for what must not lie among the coin.
            float within = side - Thick;
            for (int i = 0; i < 2; i++)
            {
                From(pen, ++part);
                float at = (i - 0.5f) * inner;
                pen.Bar(new[] { new Vector3(-within, Feet + 0.022f, at), new Vector3(within, Feet + 0.022f, at) }, Vector3.up, inner, 0.026f, 0.003f);
            }
            foreach ((Vector3 at, Vector3 up, float wide) in new[]
            {
                (new Vector3(within - 0.14f, 0.615f, 0f), Vector3.right, 0.15f), (new Vector3(within - 0.07f, 0.546f, 0f), Vector3.up, 0.15f), (new Vector3(within - 0.071f, 0.696f, 0f), Vector3.up, 0.156f),
            })
            {
                From(pen, ++part);
                pen.Bar(new[] { at + Vector3.back * inner, at + Vector3.forward * inner }, up, wide, 0.012f, 0.002f);
            }
            return pen.ToMesh("oak");
        }

        // The lid's boards. Its hinge is at 0, along its back edge.
        private static Mesh LidOak()
        {
            var pen = new MeshPen();
            const int boards = 3;
            float wide = (Deep + LidOver) / boards, reach = Wide * 0.5f + LidOver;
            for (int i = 0; i < boards; i++)
            {
                From(pen, 40 + i);
                float high = LidOff + LidThick * 0.5f - 0.0016f * Chance(40 + i, 3), at = (i + 0.5f) * wide;   // none lies quite level with the next
                pen.Bar(new[] { new Vector3(-reach, high, at), new Vector3(reach, high, at) }, Vector3.up, wide, LidThick, Arris);
            }
            return pen.ToMesh("oak");
        }

        // ---------- the iron ----------

        private static Material Iron()
        {
            Material iron = MadeSurface.Build(IronPath, MadeModel.Folder + "/strongbox_iron", IronStamp, IronAt, IronPixels, IronPixels, Vector2.one * IronMetres, TextureWrapMode.Repeat);
            if (iron == null) return null;
            iron.SetTextureScale("_BaseColorMap", Vector2.one / IronMetres);   // its parts are laid out in metres
            EditorUtility.SetDirty(iron);
            return iron;
        }

        /// <summary>The iron at a point of its picture: forged by hand, and kept in a house, black with wax. Damp got at it only in spots.</summary>
        public static (Color32 colour, Color32 mask, float height) IronAt(float u, float v)
        {
            float hammered = RingNoise.At(21.4f, u * 22f, v * 22f, 22, 22), clouds = RingNoise.Layered(24.3f, u * 11f, v * 11f, 11, 11), grain = RingNoise.Layered(27.8f, u * 180f, v * 180f, 180, 180);
            float pit = Ramp(0.6f, 0.8f, RingNoise.Layered(31.2f, u * 75f, v * 75f, 75, 75)) * Ramp(0.42f, 0.66f, clouds);
            float rust = 0.75f * Ramp(0.56f, 0.8f, 0.62f * clouds + 0.3f * grain + 0.14f * (1f - hammered) + 0.2f * pit);
            float worn = Ramp(0.55f, 0.85f, hammered + 0.2f * (grain - 0.5f)) * (1f - rust);
            Vector3 black = Vector3.Lerp(new Vector3(0.37f, 0.355f, 0.34f), new Vector3(0.44f, 0.425f, 0.405f), worn) * (0.9f + 0.2f * grain);
            Vector3 brown = Vector3.Lerp(new Vector3(0.25f, 0.165f, 0.115f), new Vector3(0.4f, 0.26f, 0.165f), grain);
            float height = 0.0009f * hammered + 0.00008f * grain - 0.00025f * pit;
            return (Stored(Vector3.Lerp(black, brown, rust)), new Color32(Byte(1f - rust), Byte(1f - 0.5f * pit), 0, Byte(Mathf.Lerp(0.4f + 0.05f * worn, 0.2f, rust))), height);
        }

        private static Mesh BodyIron()
        {
            var pen = new MeshPen();
            int part = 100;
            float side = Wide * 0.5f, front = Deep * 0.5f, off = BandThick * 0.5f, high = High - 0.003f, low = Feet + 0.004f;
            // Two bands go round it, and over them the straps go up.
            foreach (float at in new[] { LowBand, HighBand })
            {
                From(pen, ++part);
                pen.Bar(Bent(0.006f, new Vector3(-side - off, at, -front), new Vector3(-side - off, at, front + off), new Vector3(side + off, at, front + off), new Vector3(side + off, at, -front)), Vector3.up, BandThick, Band, Filed);
                foreach (float x in new[] { -0.2975f, -0.095f, 0.095f, 0.2975f }) Nail(pen, new Vector3(x, at, front + BandThick), Vector3.forward, NailWide, ++part);
                foreach (float x in new[] { -1f, 1f }) Nail(pen, new Vector3(x * (side + BandThick), at, 0f), Vector3.right * x, NailWide, ++part);
            }
            foreach (float x in new[] { -CornerStrap, -LockStrap, LockStrap, CornerStrap })
            {
                bool corner = Mathf.Abs(x) > 0.3f;
                From(pen, ++part);
                pen.Bar(new[] { new Vector3(x, corner ? 0.012f : low, front + StrapThick * 0.5f), new Vector3(x, high, front + StrapThick * 0.5f) }, Vector3.forward, Band, StrapThick, Filed);
                foreach (float y in new[] { 0.035f, 0.135f, LowBand, 0.332f, 0.421f, 0.51f, 0.599f, HighBand })
                    if (corner || y > Feet) Nail(pen, new Vector3(x, y, front + StrapThick), Vector3.forward, NailWide, ++part);
            }
            foreach (float x in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -SideStrap, SideStrap })
                {
                    From(pen, ++part);
                    float at = x * (side + StrapThick * 0.5f);
                    pen.Bar(new[] { new Vector3(at, low, z), new Vector3(at, high, z) }, Vector3.right, Band, StrapThick, Filed);
                    foreach (float y in new[] { LowBand, 0.354f, 0.465f, 0.577f, HighBand }) Nail(pen, new Vector3(x * (side + StrapThick), y, z), Vector3.right * x, NailWide, ++part);
                }
                // The ring it is carried by, on its plate.
                From(pen, ++part);
                var ring = new Vector3(x * (side + 0.014f), 0.505f, 0f);
                Plate(pen, new Vector3(x * side, ring.y, 0f), Vector3.back * x, Vector3.up, 0.005f, Filed, new Vector2(-0.03f, -0.042f), new Vector2(0.03f, -0.042f), new Vector2(0.03f, 0.03f), new Vector2(0.018f, 0.042f), new Vector2(-0.018f, 0.042f), new Vector2(-0.03f, 0.03f));
                foreach (float z in new[] { -0.019f, 0.019f }) Nail(pen, new Vector3(x * (side + 0.005f), ring.y - 0.031f, z), Vector3.right * x, 0.013f, ++part);
                pen.Rod(new Vector3(x * side, ring.y, -0.012f), new Vector3(x * (side + 0.02f), ring.y, -0.012f), 0.0055f, 0.001f, 8);
                pen.Rod(new Vector3(x * side, ring.y, 0.012f), new Vector3(x * (side + 0.02f), ring.y, 0.012f), 0.0055f, 0.001f, 8);
                pen.Rod(new Vector3(x * (side + 0.02f), ring.y, -0.018f), new Vector3(x * (side + 0.02f), ring.y, 0.018f), 0.0055f, 0.001f, 8);
                const int round = 24;
                const float hangs = 0.05f;
                var path = Enumerable.Range(0, round + 1).Select(k => ring + new Vector3(0f, -hangs + hangs * Mathf.Cos(2f * Mathf.PI * k / round), hangs * Mathf.Sin(2f * Mathf.PI * k / round))).ToArray();
                pen.Tube(path, Enumerable.Repeat(0.0058f, round + 1).ToArray(), 8);
                // A hinge's knuckles.
                From(pen, ++part);
                float hinge = x * LockStrap;
                pen.Rod(new Vector3(hinge - 0.03f, High, -front - 0.007f), new Vector3(hinge + 0.03f, High, -front - 0.007f), 0.008f, 0.001f, 10);
                pen.Bar(new[] { new Vector3(hinge, High - 0.16f, -front - 0.002f), new Vector3(hinge, High - 0.004f, -front - 0.002f) }, Vector3.back, Band, 0.004f, Filed);
            }
            // The lock's plate, with a raised rim, held by a nail in each corner; and the lock's case behind the boards.
            From(pen, ++part);
            var middle = new Vector3(0f, DialAt.y, front);
            Vector2[] outline =
            {
                new Vector2(-0.092f, -0.15f), new Vector2(0.092f, -0.15f), new Vector2(0.136f, -0.106f), new Vector2(0.136f, 0.094f),
                new Vector2(0.092f, 0.138f), new Vector2(-0.092f, 0.138f), new Vector2(-0.136f, 0.094f), new Vector2(-0.136f, -0.106f),
            };
            Plate(pen, middle, Vector3.right, Vector3.up, PlateThick, Filed, outline);
            Vector3[] rim = Inset(outline, 0.0055f).Select(c => middle + new Vector3(c.x, c.y, PlateThick + 0.0008f)).ToArray();
            for (int i = 0; i < rim.Length; i++) pen.Bar(new[] { rim[i], rim[(i + 1) % rim.Length] }, Vector3.forward, 0.006f, 0.0036f, 0.0011f);
            foreach (float x in new[] { -1f, 1f })
            {
                Nail(pen, middle + new Vector3(x * 0.099f, 0.101f, PlateThick), Vector3.forward, 0.0165f, ++part);
                Nail(pen, middle + new Vector3(x * 0.1f, -0.112f, PlateThick), Vector3.forward, 0.0165f, ++part);
            }
            From(pen, ++part);
            Plate(pen, new Vector3(0f, DialAt.y, front - Sunk - Thick), Vector3.left, Vector3.up, 0.036f, 0.003f, new Vector2(-0.1f, -0.1f), new Vector2(0.1f, -0.1f), new Vector2(0.1f, 0.1f), new Vector2(-0.1f, 0.1f));

            // Round the dial, a ring.
            var lathe = new MeshPen();
            From(lathe, ++part);
            lathe.Turned(Vector3.zero, new[] { new Vector2(0.1005f, 0f), new Vector2(0.1005f, 0.0075f), new Vector2(0.103f, 0.0105f), new Vector2(0.1085f, 0.0105f), new Vector2(0.112f, 0.0065f), new Vector2(0.112f, 0f) }, 64);
            return With(pen.ToMesh("iron"), lathe.ToMesh("ring"), Matrix4x4.TRS(DialAt, Quaternion.Euler(90f, 0f, 0f), Vector3.one));
        }

        // What of the lock is brass and does not turn: the sockets of its pins, and the pointer on the ring.
        private static Mesh LockBrass()
        {
            // They show the plain brass between two of the dial's numbers.
            Vector2 plain = Vector2.one * 0.5f + (Vector2)(Quaternion.Euler(0f, 0f, 180f * Every / DialNumbers) * Vector3.up) * (NumbersAt / (2f * DialRadius));
            var lathe = new MeshPen { PictureFrom = plain + Vector2.left * 0.013f };
            for (int i = 0; i < Pins; i++)
                lathe.Turned(new Vector3((i - (Pins - 1) * 0.5f) * PinGap, 0f, PinsUnder), new[] { new Vector2(0.0042f, -0.001f), new Vector2(0.0042f, 0.0016f), new Vector2(0.0036f, 0.0022f), new Vector2(0.003f, 0.0016f), new Vector2(0.003f, 0.0002f), new Vector2(0.00001f, 0.0002f) }, 14);
            var pen = new MeshPen { PictureFrom = plain + Vector2.left * 0.11f };
            pen.Board(DialAt + new Vector3(0f, 0f, 0.0122f), Vector3.right, Vector3.up, 0.0036f, 0.0008f, (0.1f, -0.0009f, 0.0009f), (0.108f, -0.0062f, 0.0062f), (0.1165f, -0.0058f, 0.0058f), (0.1195f, -0.0034f, 0.0034f));
            Mesh both = With(pen.ToMesh("pointer"), lathe.ToMesh("sockets"), Matrix4x4.TRS(DialAt, Quaternion.Euler(90f, 0f, 0f), Vector3.one));
            // They were laid out in metres, and the picture covers the dial once: shrunk to that patch of it.
            both.SetUVs(0, both.uv.Select(at => plain + (at - plain) * 0.6f).ToArray());
            both.RecalculateTangents();
            return both;
        }

        private static Mesh LidIron()
        {
            var pen = new MeshPen();
            int part = 300;
            float side = Wide * 0.5f + LidOver, front = Deep + LidOver, top = LidOff + LidThick, off = BandThick * 0.5f;
            From(pen, ++part);
            pen.Bar(Bent(0.006f, new Vector3(-side - off, 0.027f, 0.002f), new Vector3(-side - off, 0.027f, front + off), new Vector3(side + off, 0.027f, front + off), new Vector3(side + off, 0.027f, 0.002f)), Vector3.up, BandThick, 0.045f, Filed);
            From(pen, ++part);
            pen.Bar(new[] { new Vector3(-side, top + 0.0015f, front * 0.5f), new Vector3(side, top + 0.0015f, front * 0.5f) }, Vector3.up, Band, 0.004f, Filed);
            foreach (float x in new[] { -0.2975f, 0f, 0.2975f }) Nail(pen, new Vector3(x, top + 0.0035f, front * 0.5f), Vector3.up, NailWide, ++part);
            foreach (float x in new[] { -CornerStrap, -LockStrap, LockStrap, CornerStrap })
            {
                From(pen, ++part);
                // From the hinge over the lid and down its front.
                float back = -0.0035f, over = top + 0.0035f, ahead = front + BandThick + 0.003f;
                pen.Bar(Bent(0.009f, new Vector3(x, 0.004f, back), new Vector3(x, over, back), new Vector3(x, over, ahead), new Vector3(x, 0.003f, ahead)), Vector3.right, 0.007f, Band, Filed);
                foreach (float z in new[] { 0.055f, 0.16f, front * 0.5f, 0.372f, 0.477f }) Nail(pen, new Vector3(x, over + 0.0035f, z), Vector3.up, NailWide, ++part);
                Nail(pen, new Vector3(x, 0.026f, ahead + 0.0035f), Vector3.forward, NailWide, ++part);
            }
            foreach (float x in new[] { -0.2975f, -0.095f, 0.095f, 0.2975f }) Nail(pen, new Vector3(x, 0.027f, front + BandThick), Vector3.forward, 0.017f, ++part);
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { 0.12f, 0.27f, 0.42f }) Nail(pen, new Vector3(x * (side + BandThick), 0.027f, z), Vector3.right * x, 0.017f, ++part);
            // The hasp that hangs from it into the lock's plate.
            From(pen, ++part);
            pen.Board(new Vector3(0f, 0f, Deep + PlateThick + 0.0045f), Vector3.right, Vector3.up, 0.006f, Filed, (-0.139f, -0.012f, 0.012f), (-0.134f, -0.02f, 0.02f), (-0.126f, -0.024f, 0.024f), (-0.02f, -0.024f, 0.024f), (LidOff, -0.034f, 0.034f));
            Nail(pen, new Vector3(0f, -0.115f, Deep + PlateThick + 0.0075f), Vector3.forward, 0.0165f, ++part);
            Nail(pen, new Vector3(0f, -0.043f, Deep + PlateThick + 0.0075f), Vector3.forward, NailWide, ++part);

            // Its lock, on the underside: the works in their case on a plate, and six bolts that shoot out to all sides.
            float middle = Deep * 0.5f;
            var under = new Vector3(0f, LidOff + 0.001f, middle);
            From(pen, ++part);
            Plate(pen, under, Vector3.right, Vector3.forward, 0.005f, Filed, new Vector2(-0.29f, -0.1f), new Vector2(-0.25f, -0.14f), new Vector2(0.25f, -0.14f), new Vector2(0.29f, -0.1f), new Vector2(0.29f, 0.1f), new Vector2(0.25f, 0.14f), new Vector2(-0.25f, 0.14f), new Vector2(-0.29f, 0.1f));
            From(pen, ++part);
            Plate(pen, under, Vector3.right, Vector3.forward, 0.019f, 0.003f, new Vector2(-0.1f, -0.045f), new Vector2(-0.08f, -0.06f), new Vector2(0.08f, -0.06f), new Vector2(0.1f, -0.045f), new Vector2(0.1f, 0.045f), new Vector2(0.08f, 0.06f), new Vector2(-0.08f, 0.06f), new Vector2(-0.1f, 0.045f));
            void Bolt(Vector3 from, Vector3 to, Vector3 across)
            {
                From(pen, ++part);
                Vector3 at = under + Vector3.down * 0.0125f, along = (to - from).normalized;
                pen.Rod(at + from, at + to, 0.0065f, 0.0015f, 10);
                foreach (float t in new[] { 0.3f, 0.72f })
                {
                    Vector3 keeper = at + Vector3.Lerp(from, to, t);
                    pen.Bar(new[] { keeper - across * 0.016f, keeper + across * 0.016f }, Vector3.up, 0.013f, 0.019f, 0.002f);
                }
            }
            foreach (float x in new[] { -1f, 1f })
            {
                Bolt(new Vector3(x * 0.09f, 0f, 0f), new Vector3(x * 0.4f, 0f, 0f), Vector3.forward);
                foreach (float z in new[] { -1f, 1f }) Bolt(new Vector3(x * 0.19f, 0f, z * 0.03f), new Vector3(x * 0.19f, 0f, z * 0.195f), Vector3.right);
                // The bars that draw them back run from the case to the bolts on either side.
                From(pen, ++part);
                pen.Bar(new[] { under + new Vector3(x * 0.075f, -0.0205f, -0.04f), under + new Vector3(x * 0.135f, -0.0205f, -0.075f), under + new Vector3(x * 0.19f, -0.0205f, -0.085f) }, Vector3.down, 0.014f, 0.004f, 0.001f);
                pen.Bar(new[] { under + new Vector3(x * 0.075f, -0.0205f, 0.04f), under + new Vector3(x * 0.135f, -0.0205f, 0.075f), under + new Vector3(x * 0.19f, -0.0205f, 0.085f) }, Vector3.down, 0.014f, 0.004f, 0.001f);
                foreach (float z in new[] { -1f, 1f }) Nail(pen, under + new Vector3(x * 0.255f, -0.005f, z * 0.105f), Vector3.down, 0.016f, ++part);
            }
            return pen.ToMesh("iron");
        }

        // The handle the dial is turned by: a hub with four arms, each with a knob at its end. It stands on its back, as on the lathe.
        private static Mesh HandleShape()
        {
            var pen = new MeshPen();
            From(pen, 400);
            pen.Turned(Vector3.zero, new[] { new Vector2(0.0225f, -0.001f), new Vector2(0.0225f, 0.006f), new Vector2(0.0195f, 0.0095f), new Vector2(0.017f, 0.0105f), new Vector2(0.0165f, 0.0235f), new Vector2(0.0145f, 0.0285f), new Vector2(0.0105f, 0.032f), new Vector2(0.0055f, 0.0338f), new Vector2(0.00001f, 0.0342f) }, 28);
            const float knob = 0.0087f, middle = HandleRadius - knob;
            float[] along = { 0.012f, 0.026f, middle - 0.0105f, middle - 0.0078f, middle - 0.0058f, middle - 0.0025f, middle + 0.0015f, middle + 0.0052f, middle + 0.0076f, middle + knob - 0.00005f };
            float[] thick = { 0.0064f, 0.0047f, 0.0046f, 0.0052f, 0.0068f, 0.0084f, 0.0086f, 0.007f, 0.0042f, 0.0004f };
            for (int arm = 0; arm < 4; arm++)
            {
                From(pen, 401 + arm);
                Vector3 way = Quaternion.Euler(0f, 90f * arm, 0f) * Vector3.right;
                pen.Tube(along.Select(a => way * a + Vector3.up * 0.0165f).ToArray(), thick, 12);
            }
            return pen.ToMesh("strongbox_handle");
        }

        /// <summary>A path whose bends are cut across once, <paramref name="by"/> from each: iron is bent there, not folded.</summary>
        private static Vector3[] Bent(float by, params Vector3[] path)
        {
            var bent = new List<Vector3> { path[0] };
            for (int i = 1; i + 1 < path.Length; i++)
            {
                bent.Add(path[i] + (path[i - 1] - path[i]).normalized * by);
                bent.Add(path[i] + ((path[i - 1] - path[i]).normalized + (path[i + 1] - path[i]).normalized) * (by * 0.3f));
                bent.Add(path[i] + (path[i + 1] - path[i]).normalized * by);
            }
            bent.Add(path[path.Length - 1]);
            return bent.ToArray();
        }

        // The head of a nail, hammered to a low point: none is quite square, and none sits as the next does.
        private static void Nail(MeshPen pen, Vector3 at, Vector3 outward, float wide, int which)
        {
            Vector3 up = Mathf.Abs(outward.y) > 0.5f ? Vector3.forward : Vector3.up, across = Vector3.Cross(up, outward).normalized;
            float turn = 45f + 26f * (Chance(which, 5) - 0.5f);
            var foot = new Vector3[4];
            for (int k = 0; k < 4; k++)
            {
                float a = (turn + 90f * k) * Mathf.Deg2Rad, far = wide * (0.62f + 0.13f * Chance(which * 5 + k, 6));
                foot[k] = at - outward * 0.0004f + (across * Mathf.Cos(a) + up * Mathf.Sin(a)) * far;
            }
            Vector3 tip = at + outward * (wide * 0.34f) + (across * (Chance(which, 7) - 0.5f) + up * (Chance(which, 8) - 0.5f)) * (wide * 0.22f);
            for (int k = 0; k < 4; k++)
            {
                Vector3 next = foot[(k + 1) % 4];
                pen.Face(outward * wide + (foot[k] + next) * 0.5f - at, foot[k], next, tip);
            }
        }

        // The corners of an outline that goes round against the clock, each moved in as far as brings its two edges in by this much.
        private static Vector2[] Inset(Vector2[] outline, float by)
        {
            int n = outline.Length;
            Vector2 Out(int i)
            {
                Vector2 along = outline[(i + 1) % n] - outline[i];
                return new Vector2(along.y, -along.x).normalized;
            }
            return outline.Select((p, i) =>
            {
                Vector2 before = Out((i + n - 1) % n), after = Out(i);
                return p - (before + after) * (by / (1f + Vector2.Dot(before, after)));
            }).ToArray();
        }

        // A flat plate with its back at "at", its front edges filed off by "cut". Its outline goes round against the clock, across and up; its front is where across x up points.
        private static void Plate(MeshPen pen, Vector3 at, Vector3 across, Vector3 up, float thick, float cut, params Vector2[] outline)
        {
            Vector3 front = Vector3.Cross(across, up).normalized;
            Vector2[] near = Inset(outline, cut);
            Vector3 Point(Vector2 p, float off) => at + across * p.x + up * p.y + front * off;
            int n = outline.Length;
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vector2 along = outline[next] - outline[i], out2 = new Vector2(along.y, -along.x).normalized;
                Vector3 aside = across * out2.x + up * out2.y;
                pen.Face(front + aside, Point(near[i], thick), Point(near[next], thick), Point(outline[next], thick - cut), Point(outline[i], thick - cut));
                pen.Face(aside, Point(outline[i], thick - cut), Point(outline[next], thick - cut), Point(outline[next], 0f), Point(outline[i], 0f));
            }
            pen.Face(front, near.Select(p => Point(p, thick)).ToArray());
        }

        // ---------- the dial ----------

        private const float DialThick = 0.0045f, DialCut = 0.0014f;
        // Where on it things are, from its middle: the marks end, its numbers stand, and the ring inside them. How high its numbers are.
        private const float MarksEnd = 0.0964f, LongMark = 0.0126f, ShortMark = 0.0066f, NumbersAt = 0.0722f, Within = 0.0605f, Letters = 0.0162f;
        private const int Every = 5;

        // A disc on its back. Its picture is laid on from above, upright as one sees it who stands before the box.
        private static Mesh DialShape()
        {
            var pen = new MeshPen();
            const int around = 64;
            (Vector3, Vector3, Vector2) At(int k, float reach, float high, float outward, float up)
            {
                float a = 2f * Mathf.PI * k / around;
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 p = way * reach + Vector3.up * high;
                return (p, way * outward + Vector3.up * up, new Vector2(0.5f - p.x / (2f * DialRadius), 0.5f - p.z / (2f * DialRadius)));
            }
            for (int k = 0; k < around; k++)
            {
                pen.Quad(At(k, DialRadius - DialCut, DialThick, 1f, 1f), At(k + 1, DialRadius - DialCut, DialThick, 1f, 1f), At(k + 1, DialRadius, DialThick - DialCut, 1f, 1f), At(k, DialRadius, DialThick - DialCut, 1f, 1f));
                pen.Quad(At(k, DialRadius, DialThick - DialCut, 1f, 0f), At(k + 1, DialRadius, DialThick - DialCut, 1f, 0f), At(k + 1, DialRadius, 0f, 1f, 0f), At(k, DialRadius, 0f, 1f, 0f));
            }
            pen.Quad(Enumerable.Range(0, around).Select(k => At(k, DialRadius - DialCut, DialThick, 0f, 1f)).ToArray());
            return pen.ToMesh("strongbox_dial");
        }

        private static Material Brass()
        {
            Material brass = MadeSurface.Build(BrassPath, MadeModel.Folder + "/strongbox_dial", DialStamp, BrassAt, DialPixels, DialPixels, Vector2.one * (2f * DialRadius), TextureWrapMode.Clamp);
            if (brass == null) return null;
            ManorArt.Tint(brass, new Color(0.72f, 0.7f, 0.68f));   // a candle burns right before it: as bright as it is painted, it stood there as a white disc
            EditorUtility.SetDirty(brass);
            return brass;
        }

        /// <summary>The dial at a point of its picture: old brass, turned on a lathe, with its marks and numbers cut in and filled with black wax.</summary>
        public static (Color32 colour, Color32 mask, float height) BrassAt(float u, float v)
        {
            float x = (u - 0.5f) * 2f * DialRadius, y = (v - 0.5f) * 2f * DialRadius, reach = Mathf.Sqrt(x * x + y * y);
            float cut = Cut(x, y, reach), beside = Cut(x + 0.0005f, y - 0.0004f, reach) + Cut(x - 0.0005f, y + 0.0004f, reach);
            float clouds = RingNoise.Layered(3.3f, u * 6f, v * 6f, 997, 997), blots = RingNoise.Layered(8.1f, u * 23f, v * 23f, 997, 997), grain = RingNoise.At(5.7f, u * 260f, v * 260f, 997, 997);
            float turned = RingNoise.At(12.4f, reach * 2600f, 0.5f, 99991, 997), scratch = Mathf.Max(0f, RingNoise.At(6.2f, (u + v * 0.35f) * 190f, (v - u * 0.35f) * 7f, 997, 997) - 0.78f) * 4f;
            // Tarnished brown in clouds and in the corners of what is cut into it, and bright where hands and the ring rub it.
            float rubbed = Ramp(0.083f, 0.099f, reach) * 0.22f + Ramp(0.06f, 0.03f, reach) * 0.1f;
            float tarnish = Ramp(0.3f, 0.72f, 0.62f * clouds + 0.3f * blots + 0.08f * grain + 0.2f * Mathf.Min(1f, beside) - rubbed);
            Vector3 brass = Vector3.Lerp(new Vector3(0.77f, 0.64f, 0.4f), new Vector3(0.5f, 0.39f, 0.24f), tarnish) * (0.9f + 0.1f * turned + 0.08f * grain) * (1f + 0.1f * scratch);
            Vector3 colour = Vector3.Lerp(brass, new Vector3(0.062f, 0.05f, 0.04f), cut);
            float smooth = Mathf.Lerp(Mathf.Lerp(0.48f, 0.28f, tarnish) + 0.06f * (turned - 0.5f), 0.22f, cut);
            float height = -0.00035f * cut + 0.000012f * turned - 0.00002f * scratch - 0.00006f * Ramp(0.6f, 0.8f, blots);
            return (Stored(colour), new Color32(Byte(1f - cut), Byte(1f - 0.45f * cut), 0, Byte(smooth)), height);
        }

        // How far a line half as wide as "half" covers a point this far from its middle, 0..1.
        private static float Line(float away, float half) => Mathf.Clamp01((half - away) / (2f * DialRadius / DialPixels) + 0.5f);

        // Whether something is cut into the dial at a point of it, 0..1.
        private static float Cut(float x, float y, float reach)
        {
            float cut = Mathf.Max(Line(Mathf.Abs(reach - MarksEnd), 0.00035f), Line(Mathf.Abs(reach - Within), 0.0004f));
            cut = Mathf.Max(cut, Line(Mathf.Abs(reach - Within + 0.0021f), 0.00022f));
            // Counted against the clock from the top: turning the dial with the clock brings the higher numbers to the pointer.
            const float step = 2f * Mathf.PI / DialNumbers;
            float turn = Mathf.Atan2(-x, y);
            if (reach > MarksEnd - LongMark - 0.001f && reach < MarksEnd + 0.001f)
            {
                int n = Mathf.RoundToInt(turn / step);
                bool large = n % Every == 0;
                float along = Mathf.Max(0f, MarksEnd - (large ? LongMark : ShortMark) - reach, reach - MarksEnd);
                cut = Mathf.Max(cut, Line(new Vector2(Mathf.Abs(turn - n * step) * reach, along).magnitude, large ? 0.00105f : 0.00055f));
            }
            if (Mathf.Abs(reach - NumbersAt) < Letters)
            {
                int n = Mathf.RoundToInt(turn / (step * Every)) * Every;
                float a = n * step;
                cut = Mathf.Max(cut, Written(Numeral((n + DialNumbers - 1) % DialNumbers + 1), (x * Mathf.Cos(a) + y * Mathf.Sin(a)) / Letters, (y * Mathf.Cos(a) - x * Mathf.Sin(a) - NumbersAt) / Letters));
            }
            // In its middle the flower that a pair of compasses draws: it keeps thieves and worse away.
            const float flower = 0.0535f;
            if (reach < flower)
                for (int k = 0; k < 6; k++)
                {
                    var from = new Vector2(Mathf.Cos(k * Mathf.PI / 3f), Mathf.Sin(k * Mathf.PI / 3f)) * flower;
                    cut = Mathf.Max(cut, 0.85f * Line(Mathf.Abs(Vector2.Distance(from, new Vector2(x, y)) - flower), 0.0003f));
                }
            return cut;
        }

        /// <summary>A number as the Romans wrote it, 1..89.</summary>
        public static string Numeral(int n)
        {
            string text = "";
            foreach ((int worth, string sign) in new[] { (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") })
                for (; n >= worth; n -= worth) text += sign;
            return text;
        }

        // How wide the letters are and the strokes they are made of, for letters one high: from, to, half as wide as the stroke is. The middle of their height is 0.
        private const float Space = 0.1f, Fat = 0.072f, Thin = 0.034f, Serif = 0.026f;
        private static readonly Dictionary<char, (float wide, Vector4[] strokes, float[] half)> Alphabet = new Dictionary<char, (float, Vector4[], float[])>
        {
            ['I'] = (0.3f, new[] { new Vector4(0.15f, -0.45f, 0.15f, 0.45f), new Vector4(0.03f, 0.47f, 0.27f, 0.47f), new Vector4(0.03f, -0.47f, 0.27f, -0.47f) }, new[] { Fat, Serif, Serif }),
            ['V'] = (0.74f, new[] { new Vector4(0.12f, 0.45f, 0.37f, -0.45f), new Vector4(0.62f, 0.45f, 0.37f, -0.45f), new Vector4(0f, 0.47f, 0.24f, 0.47f), new Vector4(0.52f, 0.47f, 0.74f, 0.47f) }, new[] { Fat, Thin, Serif, Serif }),
            ['X'] = (0.74f, new[] { new Vector4(0.12f, 0.45f, 0.62f, -0.45f), new Vector4(0.62f, 0.45f, 0.12f, -0.45f), new Vector4(0f, 0.47f, 0.24f, 0.47f), new Vector4(0.52f, 0.47f, 0.74f, 0.47f), new Vector4(0f, -0.47f, 0.22f, -0.47f), new Vector4(0.5f, -0.47f, 0.74f, -0.47f) }, new[] { Fat, Thin, Serif, Serif, Serif, Serif }),
            ['L'] = (0.56f, new[] { new Vector4(0.15f, -0.45f, 0.15f, 0.45f), new Vector4(0.03f, 0.47f, 0.27f, 0.47f), new Vector4(0.03f, -0.46f, 0.52f, -0.46f), new Vector4(0.52f, -0.46f, 0.52f, -0.3f) }, new[] { Fat, Serif, Thin, Serif }),
        };

        // Whether a word one high, with its middle at 0, covers a point, 0..1.
        private static float Written(string word, float x, float y)
        {
            if (Mathf.Abs(y) > 0.6f) return 0f;
            float at = -0.5f * (word.Sum(c => Alphabet[c].wide) + Space * (word.Length - 1)), most = 0f;
            foreach (char c in word)
            {
                (float wide, Vector4[] strokes, float[] half) = Alphabet[c];
                if (x > at - Space && x < at + wide + Space)
                    for (int i = 0; i < strokes.Length; i++)
                    {
                        Vector2 a = new Vector2(at + strokes[i].x, strokes[i].y), b = new Vector2(at + strokes[i].z, strokes[i].w), along = b - a, p = new Vector2(x, y);
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, along) / Mathf.Max(1e-6f, along.sqrMagnitude));
                        most = Mathf.Max(most, Line(Vector2.Distance(p, a + along * t) * Letters, half[i] * Letters));
                    }
                at += wide + Space;
            }
            return most;
        }
    }
}
