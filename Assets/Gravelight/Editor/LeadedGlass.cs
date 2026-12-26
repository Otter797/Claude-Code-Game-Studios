using Gravelight.Config;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// The windows of the city's houses: small lozenges of old glass in lead, held by two iron bars, painted here in code. No pane lies
    /// quite flat, so each catches the light another way, and no two let the same light through. A picture covers a whole window, with
    /// the bar in its middle, whatever its size. (They were one flat colour: from the lane a lit window was a blank sheet, 2026-12-26.)
    /// </summary>
    internal static class LeadedGlass
    {
        private const string Pictures = "Assets/Gravelight/Textures/City_Window", GlowPath = Pictures + "_glow.png";
        private const string Stamp = "leaded-glass-v1";
        private const int Side = 512;
        // How large a common window is, metres, and how many lozenges it has across and up.
        private const float Wide = 0.9f, High = 1.1f;
        private const int Across = 8, Up = 7;
        private const float Lead = 0.0045f, Bar = 0.006f;       // half the width of the leads and of the iron bars, metres
        private const float Middle = 0.025f;                    // half the width of the timber in the middle, metres (see CityBuilder.Window)

        /// <summary>A window with nobody up behind it. Null outside HDRP.</summary>
        internal static Material Dark() => MadeSurface.Build("Assets/Gravelight/Materials/City_WindowDark.mat", Pictures, Stamp, PaneAt, Side, Side, new Vector2(Wide, High), TextureWrapMode.Clamp);

        /// <summary>A window with a candle behind it, as bright and as warm as the city says. Null when there is no city.</summary>
        internal static Material Lit(CityConfig city)
        {
            if (city == null) return null;
            Material glass = MadeSurface.Build("Assets/Gravelight/Materials/City_WindowLit.mat", Pictures, Stamp, PaneAt, Side, Side, new Vector2(Wide, High), TextureWrapMode.Clamp);
            if (glass == null) return null;
            if (!ModelMaterials.IsMade(GlowPath, Stamp))
            {
                var texels = new Color32[Side * Side];
                for (int i = 0; i < texels.Length; i++) texels[i] = GlowAt((i % Side + 0.5f) / Side, (i / Side + 0.5f) / Side).gamma;
                ModelMaterials.SavePicture(GlowPath, texels, Side, Side, true, false, TextureWrapMode.Clamp, Stamp);
            }
            glass.SetTexture("_EmissiveColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(GlowPath));
            glass.SetFloat("_UseEmissiveIntensity", 0f);
            glass.SetColor("_EmissiveColor", city.WindowColor.linear * city.WindowNits);
            if (glass.HasProperty("_EmissiveColorLDR")) glass.SetColor("_EmissiveColorLDR", city.WindowColor);
            if (glass.HasProperty("_EmissiveIntensity")) glass.SetFloat("_EmissiveIntensity", city.WindowNits);
            HDMaterial.ValidateMaterial(glass);
            EditorUtility.SetDirty(glass);
            return glass;
        }

        // How far a point is from the nearest lead and from the nearest iron bar, metres (below 0 inside them); which lozenge it lies in, and where in it (metres from its middle).
        private static (float lead, float bar, int a, int b, Vector2 within) Where(float u, float v)
        {
            float x = u * Wide, y = v * High;
            float a = u * Across + v * Up, b = u * Across - v * Up, steep = Mathf.Sqrt(Across * Across / (Wide * Wide) + Up * Up / (High * High));
            float lead = Mathf.Min(Mathf.Abs(a - Mathf.Round(a)), Mathf.Abs(b - Mathf.Round(b))) / steep;
            // Each half has a lead all round it.
            float edge = Mathf.Min(Mathf.Min(x, Wide - x), Mathf.Min(Mathf.Min(y, High - y), Mathf.Abs(x - Wide * 0.5f) - Middle)) - Lead;
            lead = Mathf.Min(lead, edge) - Lead;
            float bar = Mathf.Min(Mathf.Abs(v - 0.33f), Mathf.Abs(v - 0.67f)) * High - Bar;
            int ia = Mathf.FloorToInt(a), ib = Mathf.FloorToInt(b);
            float middleU = (ia + ib + 1f) * 0.5f / Across, middleV = (ia - ib) * 0.5f / Up;
            return (lead, bar, ia, ib, new Vector2((u - middleU) * Wide, (v - middleV) * High));
        }

        private static float Chance(int a, int b, int what) => RingNoise.At(what * 3f + 0.5f, a + 40, b + 40, 997, 997);

        private static (Color32, Color32, float) PaneAt(float u, float v)
        {
            (float lead, float bar, int a, int b, Vector2 within) = Where(u, v);
            float grain = RingNoise.Layered(u * 40f + 3f, v * 60f, 2.5f, 60, 7);
            if (bar < 0f) return (MadeSurface.Stored(Vector3.one * (0.2f + 0.1f * grain)), new Color32(0, 255, 0, 90), 0.012f - 0.004f * Mathf.Pow(1f + bar / Bar, 2f));
            if (lead < 0f) return (MadeSurface.Stored(new Vector3(0.36f, 0.36f, 0.37f) * (0.8f + 0.4f * grain)), new Color32(0, 255, 0, 110), 0.003f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(1f + Mathf.Max(lead, -Lead) / Lead, 2f))));
            // Dust lies along the leads. The panes are blown: a little hollow or bulging, with ripples in them.
            float dust = Mathf.Exp(-Mathf.Min(lead, bar) / 0.008f) * (0.4f + 0.6f * grain);
            Vector3 colour = Vector3.Lerp(new Vector3(0.12f, 0.14f, 0.13f), new Vector3(0.32f, 0.3f, 0.27f), dust * 0.8f);
            var lean = new Vector2(Chance(a, b, 1) - 0.5f, Chance(a, b, 2) - 0.5f) * 0.09f;
            float bulge = (Chance(a, b, 3) - 0.5f) * 0.5f * within.sqrMagnitude, ripple = 0.00025f * RingNoise.At(u * 22f, v * 26f, a * 0.37f + 9f, 999, 999);
            float smooth = Mathf.Lerp(0.93f - 0.1f * Chance(a, b, 4), 0.45f, dust);
            return (MadeSurface.Stored(colour), new Color32(0, 255, 0, MadeSurface.Byte(smooth)), Vector2.Dot(lean, within) + bulge + ripple);
        }

        // The light that comes through, a share of the brightest. A cube's front shows a picture upside down: the candle stands low in the room.
        private static Color GlowAt(float u, float v)
        {
            (float lead, float bar, int a, int b, Vector2 _) = Where(u, v);
            if (lead < 0f || bar < 0f) return new Color(0.012f, 0.01f, 0.008f);
            float x = (u - 0.5f) / 0.5f, y = (v - 0.6f) / 0.48f;
            float light = 0.16f + 0.84f * Mathf.Exp(-(x * x + y * y));
            light *= Mathf.Lerp(0.55f, 1f, Mathf.Sqrt(Chance(a, b, 5))) * (0.88f + 0.24f * RingNoise.Layered(u * 9f + 7f, v * 11f, 4.5f, 11, 9));
            light *= 1f - 0.45f * Mathf.Exp(-Mathf.Min(lead, bar) / 0.006f);
            float green = Mathf.Lerp(0.9f, 1.08f, Chance(a, b, 6)), blue = Mathf.Lerp(0.75f, 1.25f, Chance(a, b, 7));
            return new Color(Mathf.Clamp01(light), Mathf.Clamp01(light * green), Mathf.Clamp01(light * blue));
        }
    }
}
