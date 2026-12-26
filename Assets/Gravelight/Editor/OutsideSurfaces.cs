using Gravelight.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// What things are made of outside the manor's gates (see <see cref="WaysOut"/>): the churchyard's earth and withered grass,
    /// the bark of its trees, a hemp rope, and the linen of shrouds and of a washing line. The earth is a scan and the bark is
    /// the chopping block's; the rest is painted here.
    /// </summary>
    internal static class OutsideSurfaces
    {
        private const string Materials = "Assets/Gravelight/Materials/Decor/", Pictures = MadeModel.Folder + "/yard_";
        // Raised whenever a recipe below changes, so its pictures are painted again.
        private const string GrassStamp = "yard-grass-v2", RopeStamp = "yard-rope-v1", LinenStamp = "yard-linen-v2";
        // How much a picture of the linen covers, metres.
        private const float LinenMetres = 0.36f;
        private const int LinenSize = 1024;

        /// <summary>Fills in what the scenes outside are made of.</summary>
        internal static void Fill(ref ArenaMaterials m)
        {
            m.Earth = Step1GreyboxMenu.MaterialAsset("Yard_Earth", Color.white, 0f, 0.15f);
            ManorArt.ApplyScanned(m.Earth, "dirt_floor", 3f, 1.4f);
            ManorArt.Tint(m.Earth, new Color(0.5f, 0.57f, 0.6f));   // redder than it was scanned by torchlight, as the undercity's is
            m.Bark = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Block_Bark.mat");
            m.Grass = Grass();
            m.Rope = MadeSurface.Build(Materials + "Yard_Rope.mat", Pictures + "rope", RopeStamp, RopeAt, 64, 64, Vector2.one * 0.069f, TextureWrapMode.Repeat);
            m.Linen = MadeSurface.Build(Materials + "Yard_Linen.mat", Pictures + "linen", LinenStamp, LinenAt, LinenSize, LinenSize, Vector2.one * LinenMetres, TextureWrapMode.Repeat);
            if (m.Linen == null) return;
            m.Linen.SetTextureScale("_BaseColorMap", Vector2.one / LinenMetres);   // it is measured in metres
            EditorUtility.SetDirty(m.Linen);
        }

        // Seen from both sides, and lit alike on both: as the ground is that it stands on.
        private static Material Grass()
        {
            Material grass = MadeSurface.Build(Materials + "Yard_Grass.mat", Pictures + "grass", GrassStamp, GrassAt, 64, 64, Vector2.one, TextureWrapMode.Clamp, twoSided: true, maps: MadeSurface.Maps.None);
            if (grass == null) return null;
            grass.SetFloat("_DoubleSidedNormalMode", 2f);   // 2 = the far side keeps its own facing
            grass.SetFloat("_Smoothness", 0.22f);
            HDMaterial.ValidateMaterial(grass);
            EditorUtility.SetDirty(grass);
            return grass;
        }

        // Blades side by side, each of its own colour: most are withered to straw, some are green still. Dark at the root.
        private static (Color32, Color32, float) GrassAt(float u, float v)
        {
            int blade = Mathf.FloorToInt(u * 16f);
            float green = MadeSurface.Ramp(0.62f, 0.8f, RingNoise.At(3f, blade, 1f, 16, 16)), pale = RingNoise.At(5f, blade, 2f, 16, 16);
            Vector3 straw = Vector3.Lerp(new Vector3(0.29f, 0.27f, 0.19f), new Vector3(0.43f, 0.4f, 0.28f), pale), fresh = Vector3.Lerp(new Vector3(0.2f, 0.26f, 0.15f), new Vector3(0.3f, 0.35f, 0.2f), pale);
            Vector3 c = Vector3.Lerp(straw, fresh, green * (1f - 0.5f * v)) * Mathf.Lerp(0.42f, 1f, MadeSurface.Ramp(0f, 0.6f, v));
            return (MadeSurface.Stored(c), default, 0f);
        }

        // Three strands laid round each other; the picture goes once round the rope.
        private static (Color32, Color32, float) RopeAt(float u, float v)
        {
            float across = Mathf.Repeat(3f * (u + v), 1f) * 2f - 1f, round = Mathf.Sqrt(Mathf.Max(0f, 1f - across * across));
            float fibre = RingNoise.At(5f, (u + v) * 24f, (u - v) * 5f + 5f, 24, 5), worn = RingNoise.At(9f, u * 3f, v * 3f, 3, 3);
            Vector3 c = Vector3.Lerp(new Vector3(0.44f, 0.36f, 0.25f), new Vector3(0.6f, 0.51f, 0.37f), 0.65f * fibre + 0.35f * worn) * Mathf.Lerp(0.4f, 1f, round);
            return (MadeSurface.Stored(c), new Color32(0, MadeSurface.Byte(0.4f + 0.6f * round), 0, MadeSurface.Byte(0.16f)), 0.0032f * round + 0.0005f * fibre);
        }

        // Coarse linen that has been washed often, or lain long: a plain weave, thicker threads here and there, and stains.
        private static (Color32, Color32, float) LinenAt(float u, float v)
        {
            float weft = 0.5f + 0.5f * Mathf.Sin(v * LinenSize * Mathf.PI * 0.5f), warp = 0.5f + 0.5f * Mathf.Sin(u * LinenSize * Mathf.PI * 0.5f);
            float over = Mathf.Repeat(Mathf.Floor(u * LinenSize / 4f) + Mathf.Floor(v * LinenSize / 4f), 2f) < 0.5f ? weft : warp;
            float thick = 0.5f * RingNoise.At(12f, u * 6f, v * 256f, 6, 256) + 0.5f * RingNoise.At(15f, u * 256f, v * 6f, 256, 6);
            float stain = RingNoise.Layered(18.4f, u * 3f, v * 3f, 3, 3), dirt = MadeSurface.Ramp(0.45f, 0.9f, stain);
            Vector3 c = Vector3.Lerp(new Vector3(0.7f, 0.66f, 0.57f), new Vector3(0.78f, 0.75f, 0.67f), thick) * Mathf.Lerp(0.86f, 1f, over);
            c = Vector3.Lerp(c, Vector3.Scale(c, new Vector3(0.8f, 0.72f, 0.6f)), dirt * 0.45f);
            return (MadeSurface.Stored(c), new Color32(0, MadeSurface.Byte(0.7f + 0.3f * over), 0, MadeSurface.Byte(0.12f)), 0.0002f * over + 0.0002f * thick);
        }
    }
}
