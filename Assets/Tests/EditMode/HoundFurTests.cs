using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.EditorTools;
using Gravelight.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The dire wolf's fur is a shell of cards, each showing one painted tuft of strands. The download has no
    /// cut-out for them, so every card drew as a solid grey plate and the hound looked shingled (audit of
    /// 2026-12-25). The game shows the fur through a cut picture instead: each card clear but for its tuft.
    /// </summary>
    public sealed class HoundFurTests
    {
        private const string RosterPath = "Assets/Gravelight/Config/EnemyRoster.asset";
        private const string RangerPath = "Assets/Gravelight/Config/RangerSkillsConfig.asset";
        // The model's fur mesh is called SKM_Wolf.001_MI_Wolf Fur_0; its body mesh has no "Fur" in its name.
        private const string FurMesh = "Fur";
        // A cut-out draws a texel only where the picture's cover is at least its cutoff: 0 draws every texel.
        private const float LeastCutoff = 0.25f;

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
                if (made != null) Object.DestroyImmediate(made);
            _made.Clear();
        }

        private static string DrawsWholeCards(Material fur) => CutOutCheck.DrawsWholeCards(fur, LeastCutoff);

        [Test]
        public void TheHoundsFur_IsCutIntoTufts_NotDrawnAsWholeCards()
        {
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>(RosterPath);
            Assert.IsNotNull(roster, "no enemy roster at " + RosterPath);
            BanditConfig hound = null;
            foreach (BanditConfig c in roster.Configs)
                if (c != null && c.Kind == EnemyKind.Hound) hound = c;
            Assert.IsNotNull(hound, "the roster has no hound");
            if (hound.Model == null) Assert.Ignore("the hound has no model in this copy of the project (greybox shapes)");

            var root = new GameObject("HoundFurTest");
            _made.Add(root);
            GameObject model = EnemyModel.Place(hound, root.transform);
            int furs = 0;
            var wrong = new List<string>();
            foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.sharedMesh == null || !r.sharedMesh.name.Contains(FurMesh)) continue;
                furs++;
                foreach (Material m in r.sharedMaterials)
                {
                    string fault = DrawsWholeCards(m);
                    if (fault != null) wrong.Add(fault);
                }
            }
            Assert.Greater(furs, 0, "the hound's model has no fur mesh: has the model changed?");
            Assert.IsEmpty(wrong, "the hound's fur would draw as solid plates:\n" + string.Join("\n", wrong));
        }

        [Test]
        public void TheRangersWolf_WearsTheSameCutFur()
        {
            var ranger = AssetDatabase.LoadAssetAtPath<RangerSkillsConfig>(RangerPath);
            Assert.IsNotNull(ranger, "no ranger skills at " + RangerPath);
            if (ranger.WolfModel == null) Assert.Ignore("the wolf has no model in this copy of the project (greybox shapes)");

            var root = new GameObject("WolfFurTest");
            _made.Add(root);
            GameObject model = Object.Instantiate(ranger.WolfModel, root.transform);
            Assert.Greater(Gravelight.Game.ModelFit.Swap(model, ranger.WolfModelSwaps), 0, "the wolf's swaps replace none of its materials");
            foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMesh != null && r.sharedMesh.name.Contains(FurMesh))
                    foreach (Material m in r.sharedMaterials) Assert.IsNull(DrawsWholeCards(m), "the ranger's wolf");
        }

        [Test]
        public void TheFur_IsLitAsItFacesOutward_WhicheverSideOfACardIsSeen()
        {
            var fur = AssetDatabase.LoadAssetAtPath<Material>(HoundFur.CutMaterial);
            if (fur == null) Assert.Ignore("no cut fur in this copy of the project (the wolf model is not here)");
            // What the shader multiplies a normal by on a card seen from behind: -1 turns it into the wolf, and the card black.
            Vector4 behind = fur.GetVector("_DoubleSidedConstants");
            Assert.AreEqual(Vector3.one, new Vector3(behind.x, behind.y, behind.z), "cards seen from behind are lit as if they faced into the wolf: black specks along its back");
        }

        [Test]
        public void TheCutPicture_KeepsItsTuftsAtADistance()
        {
            var importer = AssetImporter.GetAtPath(HoundFur.CutPicture) as TextureImporter;
            if (importer == null) Assert.Ignore("no cut fur picture in this copy of the project (the wolf model is not here)");
            Assert.IsTrue(importer.DoesSourceTextureHaveAlpha(), "the cut picture has no cover to cut by");
            Assert.IsTrue(importer.mipMapsPreserveCoverage, "smaller copies of the picture thin the tufts out: the fur would vanish as the wolf gets farther off");
            Assert.AreEqual(HoundFur.Cutoff, importer.alphaTestReferenceValue, 0.001f, "the smaller copies keep their cover for another cutoff than the material's");
            Assert.AreEqual(TextureWrapMode.Repeat, importer.wrapMode, "some cards lie one picture to the right");
        }

        // ---------------------------------------------------------------- the cutting itself, on made-up cards

        private const int Size = 64;

        /// <summary>Adds a card: two triangles over the box (u0, v0)..(u1, v1) of the picture.</summary>
        private static void Card(List<Vector2> uv, List<int> triangles, float u0, float v0, float u1, float v1)
        {
            int first = uv.Count;
            uv.AddRange(new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) });
            triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        [Test]
        public void Cards_GivesEachSeparatePieceItsBox_TheCommonestFirst()
        {
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            Card(uv, triangles, 0.5f, 0f, 1f, 0.5f);
            Card(uv, triangles, 0.125f, 0.25f, 0.375f, 0.75f);
            Card(uv, triangles, 0.125f, 0.25f, 0.375f, 0.75f);

            List<(RectInt box, int count)> cards = HoundFur.Cards(uv.ToArray(), triangles.ToArray(), Size, Size);

            Assert.AreEqual(2, cards.Count, "two of the three cards show the same box");
            Assert.AreEqual((new RectInt(8, 16, 16, 32), 2), cards[0]);
            Assert.AreEqual((new RectInt(32, 0, 32, 32), 1), cards[1]);
        }

        [Test]
        public void Cards_ACardOnARepeatOfThePicture_IsBroughtBackOntoIt()
        {
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            Card(uv, triangles, 1.25f, 0.5f, 1.75f, 1f);

            List<(RectInt box, int count)> cards = HoundFur.Cards(uv.ToArray(), triangles.ToArray(), Size, Size);

            Assert.AreEqual(1, cards.Count);
            Assert.AreEqual(new RectInt(16, 32, 32, 32), cards[0].box);
        }

        [Test]
        public void Tufts_CardsMuchAlikeShowOneTuft_KeptWhereNearlyAllOfThemReach()
        {
            var cards = new List<(RectInt box, int count)>
            {
                (new RectInt(0, 0, 40, 40), 80),     // the commonest box: the tuft's
                (new RectInt(6, 0, 34, 40), 20),     // a fifth of the cards start 6 texels in: the tuft is kept from there
                (new RectInt(0, 0, 40, 38), 1),      // one card stops 2 short at the top: too few to move the line
                (new RectInt(0, 0, 14, 40), 5),      // shows only a strip of the tuft: starts none of its own
                (new RectInt(44, 44, 20, 20), 3),    // another tuft
            };

            List<HoundFur.Tuft> tufts = HoundFur.Tufts(cards, Size, Size);

            Assert.AreEqual(2, tufts.Count);
            Assert.AreEqual(new RectInt(0, 0, 40, 40), tufts[0].Box);
            Assert.AreEqual(new RectInt(6, 0, 34, 40), tufts[0].Inner);
            Assert.AreEqual(101, tufts[0].Cards);
            Assert.AreEqual(new RectInt(44, 44, 20, 20), tufts[1].Box);
            Assert.AreEqual(3, tufts[1].Cards);
        }

        /// <summary>A grey card with a bundle of light strands up its middle, at columns <paramref name="from"/> to <paramref name="to"/>.</summary>
        private static Color32[] Strands(int from, int to)
        {
            var picture = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    bool strand = x >= from && x <= to && (x - from) % 3 == 0 && y >= 2 && y < Size - 2;
                    byte v = strand ? (byte)210 : (byte)110;
                    picture[y * Size + x] = new Color32(v, v, v, 255);
                }
            return picture;
        }

        private static List<HoundFur.Tuft> WholePicture() => new List<HoundFur.Tuft> { new HoundFur.Tuft(new RectInt(0, 0, Size, Size), new RectInt(0, 0, Size, Size), 1) };

        [Test]
        public void Cover_KeepsWhereTheStrandsLieThick_AndClearsTheBareCardAndItsRim()
        {
            float[] cover = HoundFur.Cover(Strands(22, 40), Size, Size, WholePicture(), new List<(RectInt box, int count)>());

            Assert.GreaterOrEqual(cover[32 * Size + 31], HoundFur.Cutoff, "the middle of the bundle");
            Assert.GreaterOrEqual(cover[32 * Size + 32], HoundFur.Cutoff, "between two strands of the bundle: a tuft, not bare threads");
            Assert.Less(cover[32 * Size + 4], HoundFur.Cutoff, "bare card far from any strand");
            Assert.Less(cover[32 * Size + 60], HoundFur.Cutoff, "bare card far from any strand");
            Assert.Less(cover[0 * Size + 31], HoundFur.Cutoff, "the card's rim");
            Assert.Less(cover[(Size - 1) * Size + 31], HoundFur.Cutoff, "the card's rim");
        }

        [Test]
        public void Cover_WhereACardOverhangsThePicturesEdge_ClearsTheFarSideItWouldShow()
        {
            Color32[] picture = Strands(46, 56);
            var none = new List<(RectInt box, int count)>();
            var overhanging = new List<(RectInt box, int count)> { (new RectInt(-12, 20, 40, 20), 1) };   // shows columns 52..63 past the left edge

            float[] plain = HoundFur.Cover(picture, Size, Size, WholePicture(), none);
            float[] cleared = HoundFur.Cover(picture, Size, Size, WholePicture(), overhanging);

            Assert.GreaterOrEqual(plain[30 * Size + 54], HoundFur.Cutoff, "the strands stay when no card overhangs");
            Assert.AreEqual(0f, cleared[30 * Size + 54], "a row the overhanging card shows");
            Assert.GreaterOrEqual(cleared[50 * Size + 54], HoundFur.Cutoff, "a row it does not show");
            Assert.GreaterOrEqual(cleared[30 * Size + 49], HoundFur.Cutoff, "a column it does not reach");
        }
    }
}
