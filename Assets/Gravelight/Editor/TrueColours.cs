using Gravelight.Config;
using UnityEditor;
using UnityEngine;

namespace Gravelight.EditorTools
{
    /// <summary>
    /// Things whose model is not of the stuff they are called by, put right out of the model's own pictures. The bronze
    /// bell was painted as blue-grey iron; the silver goblet dull brown, and stored as no metal at all; the golden idol is an
    /// old bronze, half green; the bone die grey as plastic; the holy water purple, in a flask as reflective as a mirror; the
    /// golden relic one flat orange, like clay. The first four stand about the maps, so theirs are materials of the project.
    /// The other two are seen only in their inventory pictures, so theirs are made for the photograph and kept nowhere. The
    /// strongbox is an old iron safe with the paint and the steel of a new one: it is worn dull (<see cref="Worn"/>). The
    /// downloaded files are untouched.
    /// (CC-BY: see CREDITS.md.)
    /// <example><code>
    /// treasure.Swaps = TrueColours.Swaps("bronze_bell", bellModel);
    /// </code></example>
    /// </summary>
    public static class TrueColours
    {
        private const string Made = "Assets/Gravelight/Models/Treasures/Made/", Materials = "Assets/Gravelight/Materials/Treasures/";
        private const string Bell = "bronze_bell", Goblet = "silver_goblet", Idol = "golden_idol", Die = "bone_dice", Water = "holy_water", Relic = "legendary_relic";
        private const string Paint = "baseColorTexture", PaintTint = "baseColorFactor", Shine = "metallicRoughnessTexture", Metal = "metallicFactor", Rough = "roughnessFactor";
        // Raised whenever a recipe below changes, so the pictures are painted again.
        private const string Stamp = "true-colours-v2";

        // How bright the bell's iron is painted in the middle of its range, the goblet's brown at its brightest, the idol's bronze
        // and the water's purple in the middle of theirs: measured in the files, as stored, 0..1.
        private const float IronMiddle = 0.39f, BrownBrightest = 0.25f, IdolMiddle = 0.3f, PurpleMiddle = 0.35f;
        // Cast bronze as handled for years; silver, clean and dark with tarnish; water in thick glass; gold, bright and dull with age.
        private static readonly Color Bronze = new Color(0.8f, 0.585f, 0.345f), Silver = new Color(0.9f, 0.885f, 0.855f), Tarnish = new Color(0.36f, 0.345f, 0.32f);
        private static readonly Color Clear = new Color(0.66f, 0.8f, 0.86f), Gold = new Color(0.94f, 0.72f, 0.3f), OldGold = new Color(0.6f, 0.43f, 0.18f);
        // What the die's grey is multiplied by to be bone.
        private static readonly Color Bone = new Color(1.22f, 1.13f, 0.96f);
        // How rough each is, 0..1; the idol is this share of what its file says.
        private const float BronzeRough = 0.36f, GlassRough = 0.06f, GoldRough = 0.3f, IdolRough = 0.6f;
        // How much rougher than in its file the safe's paint and its steel are. (In a dial as smooth as that one's, the candle before
        // the safe was as wide as the dial: it stood there as a white lamp.)
        private const float PaintWorn = 0.18f, SteelWorn = 0.33f;
        private const string WornPicture = MadeModel.Folder + "/safe_worn.png", WornMaterial = "Assets/Gravelight/Materials/Decor/Safe_Worn.mat", WornStamp = "safe-worn-v1";
        // The same for the weapon rack's spears, and what their colours are multiplied by.
        private const string SpearPicture = MadeModel.Folder + "/spears_worn.png", SpearMaterial = "Assets/Gravelight/Materials/Decor/Spears_Worn.mat", SpearStamp = "spears-worn-v1";
        private static readonly Color SpearTint = new Color(0.72f, 0.71f, 0.69f);

        /// <summary>
        /// The swaps that put the treasure <paramref name="id"/>'s <paramref name="model"/> right, their pictures painted when
        /// missing or out of date. Empty for a treasure that is what it is called, and for a model this does not know.
        /// </summary>
        public static MaterialSwap[] Swaps(string id, GameObject model)
        {
            string named = id == Bell ? "Material" : id == Goblet ? "DecoratedCup" : id == Idol ? "antique_idol_bronze_01" : id == Die ? "dice_MTL" : null;
            Material from = named != null ? ModelMaterials.Named(model, named) : null;
            var paint = from != null && from.HasProperty(Paint) ? from.GetTexture(Paint) as Texture2D : null;
            var shine = from != null && from.HasProperty(Shine) ? from.GetTexture(Shine) as Texture2D : null;
            if (paint == null || (id != Bell && shine == null)) return new MaterialSwap[0];

            if (id == Die)
            {
                Material bone = ModelMaterials.Copy(from, $"{Materials}{id}_True.mat");
                bone.SetColor(PaintTint, Bone);
                ModelMaterials.Validate(bone);
                EditorUtility.SetDirty(bone);
                return new[] { new MaterialSwap { Named = from.name, With = bone } };
            }

            string colourFile = $"{Made}{id}_colour.jpg", shineFile = $"{Made}{id}_metal.png";
            if (!ModelMaterials.IsMade(colourFile, Stamp) || !ModelMaterials.IsMade(shineFile, Stamp))
            {
                Color32[] painted = ModelMaterials.Texels(paint);
                float rough = from.HasProperty(Rough) ? from.GetFloat(Rough) : 1f;
                if (id == Bell)
                {
                    ModelMaterials.SavePicture(shineFile, BronzeShine(painted, rough), paint.width, paint.height, false, false, paint.wrapMode, Stamp);
                    ModelMaterials.SavePicture(colourFile, Bronzed(painted), paint.width, paint.height, true, false, paint.wrapMode, Stamp);
                }
                else
                {
                    ModelMaterials.SavePicture(shineFile, AllMetal(ModelMaterials.Texels(shine), id == Idol ? IdolRough : 1f), shine.width, shine.height, false, false, shine.wrapMode, Stamp);
                    ModelMaterials.SavePicture(colourFile, id == Idol ? Gilded(painted) : Silvered(painted), paint.width, paint.height, true, false, paint.wrapMode, Stamp);
                }
            }
            Material mat = ModelMaterials.Copy(from, $"{Materials}{id}_True.mat");
            mat.SetTexture(Paint, AssetDatabase.LoadAssetAtPath<Texture2D>(colourFile));
            mat.SetTexture(Shine, AssetDatabase.LoadAssetAtPath<Texture2D>(shineFile));
            mat.SetFloat(Metal, 1f);
            if (id == Bell) mat.SetFloat(Rough, 1f);   // the picture says how rough
            ModelMaterials.Validate(mat);
            EditorUtility.SetDirty(mat);
            return new[] { new MaterialSwap { Named = from.name, With = mat } };
        }

        /// <summary>The swaps that wear the <paramref name="safe"/>'s paint and steel dull. Empty for a model that is not that safe.</summary>
        public static MaterialSwap[] Worn(GameObject safe) => Worn(safe, SafeLining.MaterialName, WornPicture, WornStamp, WornMaterial, Color.white);

        /// <summary>
        /// The swaps that wear the spears of a weapon <paramref name="rack"/> dull: as smooth as mirrors, their blades stood under a
        /// torch like five lit candles. Empty for a model that is not that rack.
        /// </summary>
        public static MaterialSwap[] Spears(GameObject rack) => Worn(rack, "Spears", SpearPicture, SpearStamp, SpearMaterial, SpearTint);

        private static MaterialSwap[] Worn(GameObject model, string named, string picture, string stamp, string material, Color tint)
        {
            Material from = ModelMaterials.Named(model, named);
            var shine = from != null && from.HasProperty(Shine) ? from.GetTexture(Shine) as Texture2D : null;
            if (shine == null) return new MaterialSwap[0];
            if (!ModelMaterials.IsMade(picture, stamp))
                ModelMaterials.SavePicture(picture, WornDown(ModelMaterials.Texels(shine)), shine.width, shine.height, false, false, shine.wrapMode, stamp);
            Material mat = ModelMaterials.Copy(from, material);
            mat.SetTexture(Shine, AssetDatabase.LoadAssetAtPath<Texture2D>(picture));
            if (from.HasProperty(PaintTint)) mat.SetColor(PaintTint, from.GetColor(PaintTint) * tint);
            ModelMaterials.Validate(mat);
            EditorUtility.SetDirty(mat);
            return new[] { new MaterialSwap { Named = from.name, With = mat } };
        }

        /// <summary>The safe's picture of how rough (green) and how much metal (blue) it is, worn: its steel more than its paint.</summary>
        public static Color32[] WornDown(Color32[] shine) => Each(shine, c => new Color(c.r, Mathf.Clamp01(c.g + Mathf.Lerp(PaintWorn, SteelWorn, c.b)), c.b));

        /// <summary>
        /// The swaps that put the gear item <paramref name="id"/>'s <paramref name="model"/> right for its photograph: materials
        /// and pictures in memory only. Empty for an item that is what it is called.
        /// </summary>
        public static MaterialSwap[] ForThePhotograph(string id, GameObject model)
        {
            if (id != Water && id != Relic) return new MaterialSwap[0];
            Material from = id == Water ? ModelMaterials.Named(model, "flask") : ModelMaterials.Named(model, "FrontColor");
            if (from == null) return new MaterialSwap[0];
            var mat = new Material(from) { name = from.name };
            if (id == Relic)
            {
                mat.SetTexture(Paint, null);
                mat.SetColor(PaintTint, Gold);
                mat.SetFloat(Metal, 1f);
                mat.SetFloat(Rough, GoldRough);
            }
            else
            {
                var paint = (Texture2D)from.GetTexture(Paint);
                var shine = (Texture2D)from.GetTexture(Shine);
                Color32[] painted = ModelMaterials.Texels(paint);
                mat.SetTexture(Paint, InMemory(Cleared(painted), paint.width, paint.height, true));
                if (shine.width == paint.width && shine.height == paint.height)
                    mat.SetTexture(Shine, InMemory(ClearShine(painted, ModelMaterials.Texels(shine)), shine.width, shine.height, false));
            }
            ModelMaterials.Validate(mat);
            return new[] { new MaterialSwap { Named = from.name, With = mat } };
        }

        private static Texture2D InMemory(Color32[] texels, int width, int height, bool colour)
        {
            var made = new Texture2D(width, height, TextureFormat.RGBA32, true, !colour);
            made.SetPixels32(texels);
            made.Apply(true);
            return made;
        }

        /// <summary>How much of the bell's painted iron a texel is, 0..1: it is bluer than it is red. (Its handle is wood, its ring brass, and rust is red.)</summary>
        public static float IsIron(Color texel) => Step(-0.1f, -0.02f, texel.b - texel.r) * Step(0.06f, 0.16f, texel.maxColorComponent);

        /// <summary>How much of the green that old bronze goes a texel is, 0..1: greener than it is red.</summary>
        public static float IsPatina(Color texel) => Step(-0.05f, 0.02f, texel.g - texel.r);

        /// <summary>How much of the painted purple a texel is, 0..1, however dark it is painted.</summary>
        public static float IsPurple(Color texel) => Step(0.1f, 0.25f, ((texel.r + texel.b) * 0.5f - texel.g) / Mathf.Max(texel.maxColorComponent, 0.1f));

        /// <summary>The bell's paint with its iron cast in bronze, as light and dark as it was; its rust stays as patina, its wood and brass as they are.</summary>
        public static Color32[] Bronzed(Color32[] paint) => Each(paint, c => Color.Lerp(c, Bronze * (0.35f + 0.65f * Bright(c) / IronMiddle), IsIron(c)));

        /// <summary>What goes with <see cref="Bronzed"/>: metal where it was iron (blue), and how rough all of it is (green); <paramref name="rough"/> is the rest's.</summary>
        public static Color32[] BronzeShine(Color32[] paint, float rough) => Each(paint, c => new Color(1f, Mathf.Lerp(rough, BronzeRough, IsIron(c)), IsIron(c)));

        /// <summary>The goblet's paint in silver: clean where it was brightest, dark with tarnish where it was dark.</summary>
        public static Color32[] Silvered(Color32[] paint) => Each(paint, c => Color.Lerp(Tarnish, Silver, Mathf.Pow(Mathf.Clamp01(Bright(c) / BrownBrightest), 0.75f)));

        /// <summary>The idol's paint in gold, its cut lines as dark as they were: bright where it was bronze, dull where it had gone green.</summary>
        public static Color32[] Gilded(Color32[] paint) => Each(paint, c => Color.Lerp(Gold, OldGold, IsPatina(c)) * Mathf.Min(1.05f, 0.3f + 0.7f * Bright(c) / IdolMiddle));

        /// <summary>A roughness and metal picture with all of it metal, and <paramref name="rough"/> times as rough as it was.</summary>
        public static Color32[] AllMetal(Color32[] shine, float rough = 1f) => Each(shine, c => new Color(c.r, c.g * rough, 1f));

        /// <summary>The flask's paint with clear water in it for the purple; its iron, cork and label stay as they are.</summary>
        public static Color32[] Cleared(Color32[] paint) => Each(paint, c => Color.Lerp(c, Clear * (0.5f + 0.5f * Bright(c) / PurpleMiddle), IsPurple(c)));

        /// <summary>What goes with <see cref="Cleared"/>: where <paramref name="paint"/> was purple it is smooth glass, and no mirror.</summary>
        public static Color32[] ClearShine(Color32[] paint, Color32[] shine)
        {
            var texels = new Color32[shine.Length];
            for (int i = 0; i < texels.Length; i++)
            {
                float glass = IsPurple(paint[i]);
                Color was = shine[i];
                texels[i] = new Color(was.r, Mathf.Lerp(was.g, GlassRough, glass), Mathf.Lerp(was.b, 0f, glass));
            }
            return texels;
        }

        private static float Bright(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        private static float Step(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        private static Color32[] Each(Color32[] texels, System.Func<Color, Color> paint)
        {
            var made = new Color32[texels.Length];
            for (int i = 0; i < made.Length; i++)
            {
                Color c = paint(texels[i]);
                c.a = 1f;
                made[i] = c;
            }
            return made;
        }
    }
}
