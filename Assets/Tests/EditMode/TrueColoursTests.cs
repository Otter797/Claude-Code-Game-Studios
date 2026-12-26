using Gravelight.Config;
using Gravelight.EditorTools;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// Treasures named for what they are made of are made of it (model pass, 2026-12-25): the bronze bell was painted as
    /// blue-grey iron, the silver goblet brown and stored as no metal at all, the golden idol was an old bronze, half green,
    /// and the bone die grey as plastic.
    /// </summary>
    public sealed class TrueColoursTests
    {
        private const string RaidPath = "Assets/Gravelight/Config/RaidConfig.asset";
        // Paint of the kinds in the files, as stored.
        private static readonly Color32 Iron = new Color32(93, 101, 110, 255), Wood = new Color32(108, 60, 22, 255), Brass = new Color32(214, 168, 84, 255);
        private static readonly Color32 OldBronze = new Color32(128, 78, 44, 255), Green = new Color32(52, 58, 40, 255), CutLine = new Color32(40, 26, 16, 255);
        private static readonly Color32 Purple = new Color32(126, 74, 160, 255), DarkPurple = new Color32(44, 28, 54, 255), Cork = new Color32(120, 86, 60, 255), Label = new Color32(196, 190, 160, 255);

        // What is seen of a treasure, over every corner of its surface: the colour of its metal (or of all of it), and how much of it is metal.
        private static (Color colour, float metal) Seen(string id, bool all = false)
        {
            var raid = AssetDatabase.LoadAssetAtPath<RaidConfig>(RaidPath);
            Assert.IsNotNull(raid, "no raid config at " + RaidPath);
            TreasureItem item = raid.LooseTreasure(id).Value;
            if (item.Model == null) Assert.Ignore($"the {id} has no model in this copy of the project");
            var root = new GameObject("TrueColoursTest");
            try
            {
                Color sum = Color.clear;
                float metal = 0f, counted = 0f;
                int points = 0;
                foreach (MeshFilter part in ManorBuilder.PlaceTreasure(item, root.transform).GetComponentsInChildren<MeshFilter>(false))
                {
                    Material mat = part.GetComponent<Renderer>().sharedMaterial;
                    var paint = (Texture2D)mat.GetTexture("baseColorTexture");
                    var shine = mat.GetTexture("metallicRoughnessTexture") as Texture2D;
                    Color32[] paints = ModelMaterials.Texels(paint), shines = shine != null ? ModelMaterials.Texels(shine) : null;
                    Color tint = mat.HasProperty("baseColorFactor") ? mat.GetColor("baseColorFactor") : Color.white;
                    foreach (Vector2 uv in part.sharedMesh.uv)
                    {
                        float m = mat.GetFloat("metallicFactor") * (shines != null ? ((Color)At(shines, shine.width, shine.height, uv)).b : 1f);
                        float counts = all ? 1f : m;
                        metal += m;
                        counted += counts;
                        sum += (Color)At(paints, paint.width, paint.height, uv) * tint * counts;
                        points++;
                    }
                }
                Assert.Greater(points, 0, "it is drawn");
                return (sum / Mathf.Max(counted, 0.001f), metal / points);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Color32 At(Color32[] texels, int width, int height, Vector2 uv) =>
            texels[Mathf.Clamp((int)(Mathf.Repeat(uv.y, 1f) * height), 0, height - 1) * width + Mathf.Clamp((int)(Mathf.Repeat(uv.x, 1f) * width), 0, width - 1)];

        [Test]
        public void TheBronzeBell_IsBronze()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics card to read pictures through");
            (Color colour, float metal) = Seen("bronze_bell");
            Assert.Greater(metal, 0.4f, "how much of it is metal: all but its handle and its ring");
            Assert.Greater(colour.r, colour.g * 1.15f, "bronze is redder than it is green");
            Assert.Greater(colour.g, colour.b * 1.25f, "and greener than it is blue");
        }

        [Test]
        public void TheSilverGoblet_IsSilver()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics card to read pictures through");
            (Color colour, float metal) = Seen("silver_goblet");
            Assert.Greater(metal, 0.95f, "how much of it is metal");
            Assert.Greater(colour.maxColorComponent, 0.5f, "silver gives back most of the light that falls on it");
            Assert.Less(colour.maxColorComponent - Mathf.Min(colour.r, Mathf.Min(colour.g, colour.b)), 0.08f, "and is of no colour of its own");
        }

        [Test]
        public void TheGoldenIdol_IsGold()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics card to read pictures through");
            (Color colour, float metal) = Seen("golden_idol");
            Assert.Greater(metal, 0.95f, "how much of it is metal: gold does not go green");
            Assert.Greater(colour.r, 0.6f, "gold gives back most of the red that falls on it");
            Assert.Greater(colour.r, colour.g * 1.15f);
            Assert.Less(colour.b, colour.r * 0.5f, "and little of the blue");
        }

        [Test]
        public void TheBoneDie_IsTheColourOfBone()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics card to read pictures through");
            (Color colour, float metal) = Seen("bone_dice", all: true);
            Assert.Less(metal, 0.05f, "bone is no metal");
            Assert.Greater(colour.r, colour.b * 1.15f, "bone is warmer than grey");
            Assert.Greater(colour.g, colour.b);
        }

        [Test]
        public void TheIdolsBronze_IsGold_DullWhereItWasGreen_AndItsCutLinesStayDark()
        {
            Color[] now = System.Array.ConvertAll(TrueColours.Gilded(new[] { OldBronze, Green, CutLine }), c => (Color)c);
            Assert.Greater(now[0].r, 0.75f, "bronze is bright gold");
            Assert.Greater(now[1].r, now[1].g * 1.2f, "what was green is no greener than old gold");
            Assert.Less(now[1].r, now[0].r * 0.7f, "and duller than the rest");
            Assert.Less(now[2].r, now[0].r * 0.65f, "the cut lines can still be seen");
        }

        [Test]
        public void TheBellsIron_IsCastInBronze_AndItsWoodAndBrassAreLeft()
        {
            Color32[] was = { Iron, Wood, Brass }, now = TrueColours.Bronzed(was), shine = TrueColours.BronzeShine(was, 0.3f);
            Assert.Greater(now[0].r, now[0].b + 60, "the iron is bronze");
            Assert.AreEqual(Wood, now[1]);
            Assert.AreEqual(Brass, now[2]);
            Assert.AreEqual(255, shine[0].b, "bronze is metal");
            Assert.AreEqual(0, shine[1].b, "wood is not");
            Assert.AreEqual(0.3f, shine[1].g / 255f, 0.01f, "and is as rough as it was");
        }

        [Test]
        public void TheFlasksPurple_IsClearWater_AndItsCorkAndLabelAreLeft()
        {
            Color32[] was = { Purple, DarkPurple, Cork, Label }, now = TrueColours.Cleared(was);
            var mirror = new Color32(255, 0, 255, 255);
            Color32[] shine = TrueColours.ClearShine(was, new[] { mirror, mirror, mirror, mirror });
            Assert.Greater(now[0].b, now[0].r, "water is bluer than it is red");
            Assert.Greater(now[0].g, now[0].r, "and nothing of the purple is left in it");
            Assert.Less(TrueColours.IsPurple(now[1]), 0.1f, "nor of its darkest edge");
            Assert.AreEqual(Cork, now[2]);
            Assert.AreEqual(Label, now[3]);
            Assert.AreEqual(0, shine[0].b, "glass is no mirror");
            Assert.AreEqual(255, shine[2].b, "what was not purple keeps its own");
        }
    }
}
