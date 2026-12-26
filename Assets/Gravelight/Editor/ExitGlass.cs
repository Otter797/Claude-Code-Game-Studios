using Gravelight.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The glass of the lanterns that mark a way out: old uneven panes in a lead frame with a flame burning behind them, painted here in
    /// code. (The glass was one flat colour, and only took light: in a dark corner an open exit's lanterns were black.) The pictures
    /// have no colour of their own; <see cref="Raid.ExitPoint"/> gives the exit's to the glass and makes it shine, or not.
    /// </summary>
    public static class ExitGlass
    {
        private const string Dir = "Assets/Gravelight/Textures/Vfx/", LightPath = Dir + "exit_glass_light.png", PanePath = Dir + "exit_glass_pane.png", MaskPath = Dir + "exit_glass_mask.png";
        private const string Stamp = "exit-glass-v4";
        private const int Wide = 128, Tall = 256;
        // A pane's size on the lantern, metres (see ArenaBuilder.BuildExit), and the flame's: the side of its square picture, and how high it stands.
        private const float PaneWide = 0.14f, PaneTall = 0.26f, Flame = 0.12f, FlameFoot = 0.045f;

        /// <summary>Gives the exit's glass its pictures.</summary>
        public static void Fill(Material glass)
        {
            if (glass == null) return;
            if (!ModelMaterials.IsMade(LightPath, Stamp)) ModelMaterials.SavePicture(LightPath, Paint(LightAt), Wide, Tall, true, false, TextureWrapMode.Clamp, Stamp);
            if (!ModelMaterials.IsMade(PanePath, Stamp)) ModelMaterials.SavePicture(PanePath, Paint(PaneAt), Wide, Tall, true, false, TextureWrapMode.Clamp, Stamp);
            if (!ModelMaterials.IsMade(MaskPath, Stamp)) ModelMaterials.SavePicture(MaskPath, PaintMask(), Wide, Tall, false, true, TextureWrapMode.Clamp, Stamp);
            glass.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PanePath));
            glass.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(MaskPath));
            glass.SetFloat("_SmoothnessRemapMin", 0f);
            glass.SetFloat("_SmoothnessRemapMax", 1f);
            glass.SetFloat("_AORemapMin", 0f);
            glass.SetFloat("_AORemapMax", 1f);
            // It mirrors a twentieth of what glass does. The light of a torch is a wide one (see FireHolder.Widen), and the renderer makes
            // every highlight at least as wide as its light, however smooth the thing is: the glint of the nearest torch lay over the
            // whole pane like cream paper, whatever colour burned behind it.
            glass.SetFloat("_MaterialID", 4f);   // how much it mirrors is given as a colour
            glass.SetColor("_SpecularColor", new Color(0.026f, 0.026f, 0.026f));
            glass.SetTexture("_EmissiveColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LightPath));
            glass.SetColor("_EmissiveColor", Color.black);   // lit by the exit, while it is open
            glass.SetFloat("_UseEmissiveIntensity", 0f);
            glass.SetFloat("_EmissiveExposureWeight", 0f);
            HDMaterial.ValidateMaterial(glass);
            EditorUtility.SetDirty(glass);
        }

        /// <summary>How brightly the pane shines at a point of it, 0..1; <paramref name="u"/> is -1 to 1 across it, <paramref name="v"/> 0 to 1 up it.</summary>
        public static float LightAt(float u, float v)
        {
            if (IsLead(u, v)) return 0f;
            float x = u * PaneWide * 0.5f, y = v * PaneTall;
            Color flame = FlameSheet.CandleAt(x / (Flame * 0.5f), (y - FlameFoot) / Flame, 0.3f);
            float off = new Vector2(x, (y - FlameFoot - Flame * 0.45f) * 0.75f).magnitude / 0.052f;
            float glow = (0.035f + 0.3f * Mathf.Exp(-off * off)) * (0.7f + 0.6f * Uneven(u, v));
            return Mathf.Clamp01(Mathf.Max(glow, flame.maxColorComponent * flame.a));
        }

        /// <summary>
        /// How light the pane is with no flame behind it, 0..1 (see <see cref="LightAt"/>). Glass hardly throws light back: painted as light
        /// as paper it shone cream in the light of the nearest torch, whatever colour burned behind it.
        /// </summary>
        public static float PaneAt(float u, float v) => IsLead(u, v) ? 0.04f : 0.003f + 0.004f * Uneven(u, v);

        // Smooth panes in dull lead.
        private static Color32[] PaintMask()
        {
            var texels = new Color32[Wide * Tall];
            for (int i = 0; i < texels.Length; i++)
            {
                bool lead = IsLead((i % Wide + 0.5f) / Wide * 2f - 1f, (i / Wide + 0.5f) / Tall);
                texels[i] = new Color32(0, (byte)(lead ? 120 : 38), 0, (byte)(lead ? 90 : 235));   // metal, how much light reaches it, -, how smooth
            }
            return texels;
        }

        // The frame round the pane and the bar across it.
        private static bool IsLead(float u, float v) => Mathf.Abs(u) > 0.88f || v < 0.05f || v > 0.95f || Mathf.Abs(v - 0.71f) < 0.013f;

        private static float Uneven(float u, float v) => RingNoise.Layered(u * 3f + 5f, v * 7f, 1.5f, 7, 4);

        private static Color32[] Paint(System.Func<float, float, float> light)
        {
            var texels = new Color32[Wide * Tall];
            for (int i = 0; i < texels.Length; i++)
            {
                float a = light((i % Wide + 0.5f) / Wide * 2f - 1f, (i / Wide + 0.5f) / Tall);
                texels[i] = new Color(a, a, a, 1f).gamma;
            }
            return texels;
        }
    }
}
