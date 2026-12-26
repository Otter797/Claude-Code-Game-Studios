using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Pours ale into the loose tankard. Its maker left the drink's surface one flat violet, a stand-in for a liquid
    /// of the viewer's own, which drew as a pink disc. This paints ale with a collar of foam over that disc in copies
    /// of the model's colour and roughness pictures, and gives a material that shows them; the downloaded file is
    /// untouched. (CC-BY: see CREDITS.md.)
    /// </summary>
    public static class TankardAle
    {
        private const string Made = "Assets/Gravelight/Models/Treasures/Made/";
        private const string ColourFile = Made + "pewter_tankard_colour.jpg", RoughFile = Made + "pewter_tankard_rough.jpg";
        private const string MaterialFile = "Assets/Gravelight/Materials/Treasures/pewter_tankard_Ale.mat";
        // Raised whenever the recipe below changes, so the pictures are painted again.
        private const string Stamp = "ale-v1";

        /// <summary>The model's one material.</summary>
        public const string MaterialName = "Tankard";

        /// <summary>True for the stand-in violet, and for the mixtures of it round the disc's rim: nothing else of the tankard is bluer than it is red or green.</summary>
        public static bool IsStandIn(Color32 texel) => texel.b - Mathf.Max(texel.r, texel.g) > 12;

        /// <summary>
        /// The tankard's material with ale in it, painted when missing or out of date. Null when
        /// <paramref name="tankard"/> is not the model this knows (the caller then uses it as it is).
        /// </summary>
        public static Material Ale(GameObject tankard)
        {
            Material from = ModelMaterials.Named(tankard, MaterialName);
            var colour = from != null && from.HasProperty("baseColorTexture") ? from.GetTexture("baseColorTexture") as Texture2D : null;
            var rough = from != null && from.HasProperty("metallicRoughnessTexture") ? from.GetTexture("metallicRoughnessTexture") as Texture2D : null;
            if (colour == null || rough == null) return null;
            if (!ModelMaterials.IsMade(ColourFile, Stamp) || !ModelMaterials.IsMade(RoughFile, Stamp))
            {
                Color32[] colours = ModelMaterials.Texels(colour), roughs = ModelMaterials.Texels(rough);
                if (!Pour(colours, colour.width, colour.height, roughs, rough.width, rough.height))
                {
                    Debug.LogError("[Gravelight] The tankard's picture has no stand-in drink to paint over (has the model changed?); it is left as it was.");
                    return null;
                }
                ModelMaterials.SavePicture(ColourFile, colours, colour.width, colour.height, true, false, colour.wrapMode, Stamp);
                ModelMaterials.SavePicture(RoughFile, roughs, rough.width, rough.height, false, false, rough.wrapMode, Stamp);
            }
            Material ale = ModelMaterials.Copy(from, MaterialFile);
            ale.SetTexture("baseColorTexture", AssetDatabase.LoadAssetAtPath<Texture2D>(ColourFile));
            ale.SetTexture("metallicRoughnessTexture", AssetDatabase.LoadAssetAtPath<Texture2D>(RoughFile));
            EditorUtility.SetDirty(ale);
            return ale;
        }

        /// <summary>
        /// Paints the drink over the stand-in disc in both pictures (texels from the bottom left; roughness in green).
        /// False, with nothing painted, when there is no such disc.
        /// </summary>
        public static bool Pour(Color32[] colours, int width, int height, Color32[] roughs, int roughWidth, int roughHeight)
        {
            int left = width, right = -1, low = height, high = -1;
            for (int i = 0; i < colours.Length; i++)
            {
                if (!IsStandIn(colours[i])) continue;
                int x = i % width, y = i / width;
                left = Mathf.Min(left, x);
                right = Mathf.Max(right, x);
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }
            if (right <= left || high <= low) return false;
            var middle = new Vector2((left + right + 1) * 0.5f / width, (low + high + 1) * 0.5f / height);
            var radius = new Vector2((right - left + 1) * 0.5f / width, (high - low + 1) * 0.5f / height);
            Vector2 FromMiddle(int i, int w, int h) => new Vector2(((i % w + 0.5f) / w - middle.x) / radius.x, ((i / w + 0.5f) / h - middle.y) / radius.y);

            for (int i = 0; i < colours.Length; i++)
                if (IsStandIn(colours[i])) colours[i] = Drink(FromMiddle(i, width, height)).colour;
            for (int i = 0; i < roughs.Length; i++)
            {
                Vector2 at = FromMiddle(i, roughWidth, roughHeight);
                if (at.sqrMagnitude <= 1f) roughs[i].g = Drink(at).roughness;
            }
            return true;
        }

        // Ale at a place on its surface (0 = the middle, 1 long = the rim): brown and smooth, with foam round the rim and in a few islands.
        private static (Color32 colour, byte roughness) Drink(Vector2 at)
        {
            float r = at.magnitude;
            float collar = 0.74f + 0.32f * (Mathf.PerlinNoise(at.x * 3f + 5f, at.y * 3f + 9f) - 0.5f);
            float islands = Mathf.PerlinNoise(at.x * 4.5f + 20f, at.y * 4.5f + 31f);
            float foam = Mathf.Max(Step(collar - 0.04f, collar + 0.02f, r), Step(0.7f, 0.76f, islands));
            float bubbles = 0.65f * Mathf.PerlinNoise(at.x * 13f + 40f, at.y * 13f + 77f) + 0.35f * Mathf.PerlinNoise(at.x * 29f + 11f, at.y * 29f + 3f);
            float streaks = Mathf.PerlinNoise(at.x * 7f + 60f, at.y * 2.2f + 15f) - 0.5f;
            Color ale = Color.Lerp(new Color32(98, 52, 16, 255), new Color32(60, 28, 7, 255), r * r) * (1f + 0.25f * streaks);
            Color head = Color.Lerp(new Color32(158, 126, 80, 255), new Color32(226, 206, 166, 255), 0.2f + 0.8f * bubbles);
            Color drawn = Color.Lerp(ale, head, foam);
            drawn.a = 1f;
            return (drawn, (byte)Mathf.RoundToInt(255f * Mathf.Lerp(0.14f, 0.75f, foam)));
        }

        private static float Step(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));
    }
}
