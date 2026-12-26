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
    /// The loose tankard (model audit, 2026-12-25): its drink was a flat violet stand-in that drew as a pink disc, and the
    /// glint over it drew its wood plain white.
    /// </summary>
    public sealed class TankardAleTests
    {
        private const string RaidPath = "Assets/Gravelight/Config/RaidConfig.asset", Tankard = "pewter_tankard";
        private const int Size = 64, DiscRadius = 20;
        private static readonly Vector2 Disc = new Vector2(34f, 26f);
        private static readonly Color32 Wood = new Color32(99, 82, 86, 255), StandIn = new Color32(116, 75, 255, 255), Rough = new Color32(255, 128, 0, 255);

        private static RaidConfig Raid()
        {
            var raid = AssetDatabase.LoadAssetAtPath<RaidConfig>(RaidPath);
            Assert.IsNotNull(raid, "no raid config at " + RaidPath);
            return raid;
        }

        private static bool InDisc(int i) => (new Vector2(i % Size + 0.5f, i / Size + 0.5f) - Disc).magnitude <= DiscRadius;

        private static Color32[] Picture(Color32 ground, Color32 disc)
        {
            var texels = new Color32[Size * Size];
            for (int i = 0; i < texels.Length; i++) texels[i] = InDisc(i) ? disc : ground;
            return texels;
        }

        [Test]
        public void TheTankard_IsCalledWhatItIs() => Assert.AreEqual("Iron-bound tankard", Raid().LooseTreasure(Tankard)?.DisplayName, "it is a wooden mug with bands of iron");

        [Test]
        public void TheTankard_HoldsADrink_NotItsStandIn()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics card to read pictures through");
            TreasureItem item = Raid().LooseTreasure(Tankard).Value;
            if (item.Model == null) Assert.Ignore("the tankard has no model in this copy of the project");
            var root = new GameObject("TankardTest");
            try
            {
                foreach (Renderer r in ManorBuilder.PlaceTreasure(item, root.transform).GetComponentsInChildren<Renderer>(false))
                {
                    int standIn = 0;
                    Color32[] texels = ModelMaterials.Texels((Texture2D)r.sharedMaterial.GetTexture("baseColorTexture"));
                    foreach (Color32 t in texels)
                        if (TankardAle.IsStandIn(t)) standIn++;
                    Assert.Less(standIn, texels.Length / 10000, $"'{r.sharedMaterial.name}' still shows the violet its maker left for a drink");
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Pour_PaintsTheStandIn_AndNothingElse()
        {
            Color32[] colours = Picture(Wood, StandIn), roughs = Picture(Rough, Rough);

            Assert.IsTrue(TankardAle.Pour(colours, Size, Size, roughs, Size, Size));

            byte smoothest = 255, roughest = 0;
            for (int i = 0; i < colours.Length; i++)
            {
                if (!InDisc(i))
                {
                    Assert.AreEqual(Wood, colours[i], $"the wood at {i % Size}, {i / Size} was painted over");
                    continue;
                }
                Assert.IsFalse(TankardAle.IsStandIn(colours[i]), $"stand-in left at {i % Size}, {i / Size}");
                Assert.Greater(colours[i].r, colours[i].b, "ale and foam are both warmer than they are blue");
                Assert.AreEqual(Rough.b, roughs[i].b, "a drink is no metal");
                if (roughs[i].g < smoothest) smoothest = roughs[i].g;
                if (roughs[i].g > roughest) roughest = roughs[i].g;
            }
            Assert.Less(smoothest, 60, "there is ale, and it is smooth");
            Assert.Greater(roughest, 170, "there is foam, and it is not");
            Assert.AreEqual(Rough, roughs[0], "the corner of the roughness picture is as it was");
        }

        [Test]
        public void Pour_IntoAPictureWithNoStandIn_ChangesNothing()
        {
            Color32[] colours = Picture(Wood, Wood), roughs = Picture(Rough, Rough);

            Assert.IsFalse(TankardAle.Pour(colours, Size, Size, roughs, Size, Size));

            CollectionAssert.AreEqual(Picture(Wood, Wood), colours);
            CollectionAssert.AreEqual(Picture(Rough, Rough), roughs);
        }

        [Test]
        public void TheGlint_IsDimmedOverWhatItDrawsWhite_AndWholeOverMetal()
        {
            RaidConfig raid = Raid();
            Assert.Greater(raid.TreasureGlintLumens, 0f);

            foreach (string pale in new[] { Tankard, "bone_dice", "pearl_necklace" })
                Assert.Less(ManorBuilder.GlintLumens(raid, raid.LooseTreasure(pale).Value), raid.TreasureGlintLumens * 0.4f, "the full glint draws white the " + pale);
            foreach (string metal in new[] { "gold_candlestick", "silver_goblet", "golden_idol" })
                Assert.AreEqual(raid.TreasureGlintLumens, ManorBuilder.GlintLumens(raid, raid.LooseTreasure(metal).Value), 0.0001f, metal + " needs the glint to shine");
        }
    }
}
