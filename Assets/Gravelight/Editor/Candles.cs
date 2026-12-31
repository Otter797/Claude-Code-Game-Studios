using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Candles that burn, made entirely here: one in a brass stick for tables, stubs grown together in their own wax for
    /// tombs, altars and the floor, and one in a turned wooden stick, which stands by whatever a raid may find. (Of the scanned
    /// ones the loose candles have no flames; the wooden candlestick alone had more triangles than all else in its room, and a
    /// candle of so dark a red that it looked black by its own light.) They stand on y = 0.
    /// </summary>
    public static class Candles
    {
        /// <summary>The pieces' ids in the decor catalogue.</summary>
        public const string Stick = "table_candle", Cluster = "candle_cluster";
        /// <summary>Both of them.</summary>
        public static readonly string[] Ids = { Stick, Cluster };
        /// <summary>The one that is not furniture (see <see cref="Gravelight.Config.PropModels.Candlestick"/>). It has no flame of its own: the map gives it one.</summary>
        public const string Wooden = "wood_candle";
        /// <summary>The candle that is offered to the ritual skulls, without a flame of its own either. It does not stand on y = 0: the fist that holds it is there.</summary>
        public const string Ritual = "ritual_candle";
        // How far below the fist its foot is, how high it is over that, and half its thickness, metres.
        private const float RitualFoot = 0.056f, RitualHigh = 0.176f, RitualRadius = 0.0122f;

        // Raised whenever a shape or a material below changes, so that they are made again.
        private const string Stamp = "candles-v6";
        private const string Materials = "Assets/Gravelight/Materials/Decor/", Glow = MadeModel.Folder + "/candle_glow.png";
        // How far below its rim a burning candle still glows more than the rest of it, metres; how bright the rim is (1 = white);
        // and the share of that which all of its wax has. Its own flame lights a candle's sides from straight above, which is
        // hardly at all: without this they were black in a dark room.
        private const float GlowDeep = 0.12f, GlowBright = 0.68f, GlowLeast = 0.36f;
        private const float CardWide = 0.62f;

        // The stubs: where each stands, how thick and how high it is, metres. The first is the tallest, in the middle.
        private static readonly (float x, float z, float radius, float high)[] Stubs =
        {
            (0.005f, 0.012f, 0.034f, 0.205f), (0.079f, 0.03f, 0.029f, 0.128f), (-0.07f, 0.044f, 0.031f, 0.156f), (0.04f, -0.062f, 0.027f, 0.098f),
            (-0.042f, -0.05f, 0.025f, 0.08f), (0.128f, -0.028f, 0.022f, 0.05f), (-0.135f, -0.006f, 0.024f, 0.062f),
        };

        /// <summary>Where a piece is saved.</summary>
        public static string PathOf(string id) => $"{MadeModel.Folder}/{id}.prefab";

        /// <summary>The piece called <paramref name="id"/>, made when missing or out of date. Null outside HDRP.</summary>
        public static GameObject Build(string id, bool force = false)
        {
            Material flame = DecorAssets.Flame(Materials + "Candle_Flame.mat", FlameSheet.Still(), DecorAssets.StandGlow), wax = Wax(), brass = Brass();
            if (flame == null || wax == null || brass == null) return null;
            if (!force && MadeModel.IsMade(PathOf(id), Stamp, out GameObject made)) return made;
            var flames = new List<CandleFlames.Flame>();
            var parts = new List<MadeModel.Part>();
            void Part(string name, Mesh mesh, Material of) =>
                parts.Add(new MadeModel.Part(name, MadeModel.Save(mesh, $"{MadeModel.Folder}/{id}_{name.ToLowerInvariant()}.asset"), new[] { of }, Vector3.zero, Quaternion.identity, Vector3.one));
            if (id == Stick) Part("Brass", StickShape(), brass);
            if (id == Wooden) Part("Wood", WoodShape(), Wood());
            Part("Wax", WaxShape(id, flames), wax);
            if (id != Wooden && id != Ritual) Part("Flames", CandleFlames.Cards(flames), flame);
            return MadeModel.SavePrefab(PathOf(id), Stamp, parts.ToArray());
        }

        // A turned stick: a dish for a foot, a stem with three knops, and a pan that catches the wax.
        private static Mesh StickShape()
        {
            var pen = new MeshPen();
            pen.Turned(Vector3.zero, new[]
            {
                new Vector2(0f, 0f), new Vector2(0.06f, 0f), new Vector2(0.066f, 0.003f), new Vector2(0.067f, 0.008f), new Vector2(0.063f, 0.011f), new Vector2(0.05f, 0.012f), new Vector2(0.034f, 0.017f), new Vector2(0.021f, 0.026f),
                new Vector2(0.0125f, 0.037f), new Vector2(0.011f, 0.05f), new Vector2(0.015f, 0.055f), new Vector2(0.0185f, 0.061f), new Vector2(0.0185f, 0.066f), new Vector2(0.015f, 0.072f), new Vector2(0.0095f, 0.077f),
                new Vector2(0.0085f, 0.1f), new Vector2(0.0095f, 0.118f), new Vector2(0.0135f, 0.122f), new Vector2(0.0135f, 0.128f), new Vector2(0.0095f, 0.132f), new Vector2(0.012f, 0.138f), new Vector2(0.026f, 0.143f),
                new Vector2(0.037f, 0.15f), new Vector2(0.0385f, 0.154f), new Vector2(0.036f, 0.1545f), new Vector2(0.026f, 0.149f), new Vector2(0.013f, 0.147f),
            }, 28);
            return pen.ToMesh("candlestick");
        }

        // Turned from one piece of oak: a broad foot, a stem that swells like a pear, and a cup for the candle.
        private static Mesh WoodShape()
        {
            var pen = new MeshPen();
            pen.Turned(Vector3.zero, new[]
            {
                new Vector2(0f, 0f), new Vector2(0.054f, 0f), new Vector2(0.0575f, 0.003f), new Vector2(0.058f, 0.009f), new Vector2(0.054f, 0.0145f), new Vector2(0.043f, 0.018f), new Vector2(0.03f, 0.021f), new Vector2(0.0235f, 0.026f),
                new Vector2(0.0255f, 0.031f), new Vector2(0.0245f, 0.036f), new Vector2(0.0165f, 0.041f), new Vector2(0.0135f, 0.049f), new Vector2(0.0155f, 0.06f), new Vector2(0.0205f, 0.075f), new Vector2(0.0235f, 0.09f),
                new Vector2(0.0225f, 0.104f), new Vector2(0.0175f, 0.117f), new Vector2(0.0125f, 0.127f), new Vector2(0.0115f, 0.133f), new Vector2(0.0155f, 0.138f), new Vector2(0.0235f, 0.145f), new Vector2(0.0275f, 0.155f),
                new Vector2(0.0285f, 0.168f), new Vector2(0.0295f, 0.179f), new Vector2(0.0285f, 0.182f), new Vector2(0.0245f, 0.1825f), new Vector2(0.0205f, 0.18f), new Vector2(0.0125f, 0.179f),
            }, 24);
            return pen.ToMesh("wood_candlestick");
        }

        private static Material Wood()
        {
            Material wood = OakFurniture.LitAt(Materials + "Candle_Wood.mat");
            if (wood != null) ManorArt.Oak(wood, new Color(0.86f, 0.66f, 0.5f));
            return wood;
        }

        private static Mesh WaxShape(string id, List<CandleFlames.Flame> flames)
        {
            var pen = new MeshPen();
            if (id == Wooden) Candle(pen, flames, new Vector3(0f, 0.1775f, 0f), 0.0135f, 0.115f, 12, false, 0.04f);
            else if (id == Ritual) Candle(pen, flames, Vector3.down * RitualFoot, RitualRadius, RitualHigh, 4, true, 0.045f);
            else if (id == Stick) Candle(pen, flames, new Vector3(0f, 0.146f, 0f), 0.0112f, 0.15f, 1, false, 0.043f);
            else
            {
                Pool(pen);
                for (int i = 0; i < Stubs.Length; i++) Candle(pen, flames, new Vector3(Stubs[i].x, 0.002f, Stubs[i].z), Stubs[i].radius, Stubs[i].high, 2 + i, true, 0.034f + 0.3f * (Stubs[i].radius - 0.02f) + 0.008f * Chance(i, 9));
            }
            return pen.ToMesh(id + "_wax");
        }

        private static float Chance(int candle, int what) => RingNoise.At(candle * 3f + 0.5f, what * 7f + 0.5f, 9.5f, 997, 997);

        private static void Candle(MeshPen pen, List<CandleFlames.Flame> flames, Vector3 foot, float radius, float high, int number, bool stuck, float flame)
        {
            var line = new List<Vector2>();
            // One that is stuck in its own wax spreads at its foot.
            if (stuck) line.AddRange(new[] { new Vector2(radius * 1.5f, 0f), new Vector2(radius * 1.28f, 0.006f), new Vector2(radius * 1.1f, 0.015f), new Vector2(radius * 1.02f, 0.03f) });
            else line.Add(new Vector2(radius, 0f));
            for (int i = 1; i <= 3; i++) line.Add(new Vector2(radius * (0.96f + 0.06f * Chance(number, i)), Mathf.Lerp(stuck ? 0.03f : 0f, high - 0.007f, i / 4f)));
            line.Add(new Vector2(radius * 0.99f, high - 0.007f));
            line.Add(new Vector2(radius * 0.95f, high - 0.0018f));
            line.Add(new Vector2(radius * 0.86f, high));
            line.Add(new Vector2(radius * 0.72f, high - 0.0028f));
            line.Add(new Vector2(radius * 0.4f, high - 0.0075f));
            line.Add(new Vector2(0f, high - 0.009f));
            // On its picture the rim lies at 0: what is below it glows less and less.
            float up = 0f;
            for (int i = 1; i < line.Count - 3; i++) up += (line[i] - line[i - 1]).magnitude;
            pen.PictureFrom = new Vector2(Chance(number, 5), -up);
            pen.Turned(foot, line, stuck ? 14 : 12);

            pen.PictureFrom = new Vector2(Chance(number, 5), -(foot.y + high));
            int drips = stuck ? 4 : 3;
            for (int i = 0; i < drips; i++)
            {
                float a = 2f * Mathf.PI * (i + 0.7f * Chance(number, 20 + i)) / drips, length = Mathf.Max(0.016f, high * Mathf.Lerp(0.15f, 0.72f, Chance(number, 30 + i))), thick = radius * Mathf.Lerp(0.13f, 0.2f, Chance(number, 40 + i));
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 At(float down, float off) => foot + way * (radius * 0.97f + off) + Vector3.up * (high - down);
                pen.Tube(new[] { At(0.0005f, -thick), At(0.004f, 0f), At(length * 0.5f, thick * 0.1f), At(length - thick * 1.1f, thick * 0.25f), At(length - thick * 0.3f, thick * 0.2f), At(length, thick * 0.1f) },
                    new[] { thick * 0.5f, thick * 0.85f, thick * 0.8f, thick * 1.15f, thick * 1.05f, thick * 0.3f }, 6);
            }
            Vector3 wick = foot + Vector3.up * (high - 0.01f);
            pen.Tube(new[] { wick, wick + Vector3.up * 0.011f, wick + new Vector3(0.0012f, 0.017f, 0.0006f) }, new[] { 0.0013f, 0.0012f, 0.0007f }, 5);
            flames.Add(new CandleFlames.Flame(wick + Vector3.up * 0.0085f, flame, flame * CardWide));
        }

        // What ran down and set round their feet: a flat cake with a ragged rim.
        private static void Pool(MeshPen pen)
        {
            const int around = 40;
            pen.PictureFrom = new Vector2(0f, -1f);
            var rings = new[] { (0f, 0.0095f), (0.6f, 0.0085f), (0.86f, 0.0068f), (0.96f, 0.0042f), (1f, 0f) };
            Vector3 At(int k, (float off, float high) ring)
            {
                float turn = (float)(k % around) / around, a = turn * 2f * Mathf.PI, far = 0.75f + 0.62f * RingNoise.Layered(4.4f, turn * 7f, 0.5f, 7, 997);
                return new Vector3(Mathf.Cos(a) * 0.178f * far * ring.off, ring.high, Mathf.Sin(a) * 0.112f * far * ring.off);
            }
            for (int i = 0; i + 1 < rings.Length; i++)
                for (int k = 0; k < around; k++)
                {
                    Vector3 a = At(k, rings[i]), b = At(k + 1, rings[i]), c = At(k + 1, rings[i + 1]), d = At(k, rings[i + 1]);
                    Vector3 Facing(Vector3 p, int ring) => Vector3.up + new Vector3(p.x, 0f, p.z).normalized * (ring == 0 ? 0f : ring == rings.Length - 1 ? 2.4f : 0.25f * ring);
                    pen.Quad((a, Facing(a, i), new Vector2(a.x, a.z)), (b, Facing(b, i), new Vector2(b.x, b.z)), (c, Facing(c, i + 1), new Vector2(c.x, c.z)), (d, Facing(d, i + 1), new Vector2(d.x, d.z)));
                }
        }

        // Yellow wax, lit through from its own flame: brightest at the rim.
        private static Material Wax()
        {
            if (!ModelMaterials.IsMade(Glow, Stamp))
            {
                const int wide = 4, tall = 128;
                var texels = new Color32[wide * tall];
                for (int i = 0; i < texels.Length; i++)
                {
                    float share = (i / wide + 0.5f) / tall, light = Mathf.Lerp(GlowLeast, 1f, Mathf.Pow(share, 1.7f));
                    texels[i] = new Color(light, light * Mathf.Lerp(0.56f, 0.66f, share), light * Mathf.Lerp(0.26f, 0.33f, share)).gamma;
                }
                ModelMaterials.SavePicture(Glow, texels, wide, tall, true, false, TextureWrapMode.Clamp, Stamp);
            }
            Material wax = OakFurniture.LitAt(Materials + "Candle_Wax.mat");
            if (wax == null) return null;
            wax.SetColor("_BaseColor", new Color(0.83f, 0.74f, 0.56f));
            wax.SetFloat("_Metallic", 0f);
            wax.SetFloat("_Smoothness", 0.52f);
            wax.SetTexture("_EmissiveColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Glow));
            wax.SetTextureScale("_EmissiveColorMap", new Vector2(1f, 1f / GlowDeep));
            wax.SetTextureOffset("_EmissiveColorMap", new Vector2(0f, 1f));
            wax.SetColor("_EmissiveColor", Color.white * GlowBright);
            wax.SetFloat("_EmissiveExposureWeight", 0f);
            HDMaterial.ValidateMaterial(wax);
            EditorUtility.SetDirty(wax);
            return wax;
        }

        private static Material Brass()
        {
            Material brass = OakFurniture.LitAt(Materials + "Candle_Brass.mat");
            if (brass == null) return null;
            brass.SetColor("_BaseColor", new Color(0.66f, 0.5f, 0.27f));
            brass.SetFloat("_Metallic", 1f);
            brass.SetFloat("_Smoothness", 0.56f);
            HDMaterial.ValidateMaterial(brass);
            EditorUtility.SetDirty(brass);
            return brass;
        }
    }
}
