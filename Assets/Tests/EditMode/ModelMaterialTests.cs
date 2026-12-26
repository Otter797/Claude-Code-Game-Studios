using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Gravelight.Config;
using Gravelight.EditorTools;
using Gravelight.Enemies;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// Faults the model audit of 2026-12-25 found in how materials came out of the model files: the bandit's
    /// hair, beard and moustache drew as solid plates (told to cut out, on a shader with no cut-out) and its
    /// lashes as dark slabs, its eyes as blank mirrors (stored as reflective as polished silver), and ten decor
    /// pieces and a ring were drawn with the glass though nothing of them is clear, or only their torn edges are.
    /// </summary>
    public sealed class ModelMaterialTests
    {
        private const string RosterPath = "Assets/Gravelight/Config/EnemyRoster.asset";
        private const string PropsPath = "Assets/Gravelight/Config/PropModels.asset";
        private const string RaidPath = "Assets/Gravelight/Config/RaidConfig.asset";
        // The bandit model's own names: its hair, beard and moustache meshes, its body mesh (whose lashes are cards too),
        // and the material of its skin, eyes, teeth and lashes.
        private static readonly string[] CardMeshes = { "Hair", "Beard", "Moustache", "Body" };
        private const string SkinMaterial = "Body";
        // A cut-out draws a texel only where the picture's cover is at least its cutoff: 0 draws every texel.
        private const float LeastCutoff = 0.25f;
        // What is rightly drawn see-through, each looked at from every side in the audit: a crystal ball and the mist in
        // it, candle flames, cobwebs, glass, a cut gem.
        private static readonly string[] SeeThrough =
        {
            "01_-_Default", "07_-_Default", "fire", "fire_Lit", "brass_candleholders_flame_Clear", "Candle_Flame", "Web1", "Web2", "Web6", "Hourglass_Glass", "Lantern_Glass", "lambert2",
        };

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
                if (made != null) Object.DestroyImmediate(made);
            _made.Clear();
        }

        private GameObject Placed(BanditConfig config)
        {
            var root = new GameObject("ModelMaterialTest");
            _made.Add(root);
            return EnemyModel.Place(config, root.transform);
        }

        private static BanditConfig Enemy(EnemyKind kind)
        {
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>(RosterPath);
            Assert.IsNotNull(roster, "no enemy roster at " + RosterPath);
            foreach (BanditConfig c in roster.Configs)
                if (c != null && c.Kind == kind) return c;
            Assert.Fail("the roster has no " + kind);
            return null;
        }

        private static DecorCatalog Catalog()
        {
            var props = AssetDatabase.LoadAssetAtPath<PropModels>(PropsPath);
            Assert.IsNotNull(props, "no prop models at " + PropsPath);
            Assert.IsNotNull(props.Decor, "the prop models have no decor catalogue");
            return props.Decor;
        }

        [Test]
        public void NoEnemyMaterial_IsToldToCutOut_OnAShaderThatCannot()
        {
            var roster = AssetDatabase.LoadAssetAtPath<EnemyRoster>(RosterPath);
            Assert.IsNotNull(roster, "no enemy roster at " + RosterPath);
            int looked = 0;
            var wrong = new List<string>();
            foreach (BanditConfig c in roster.Configs)
            {
                if (c == null || c.Model == null) continue;
                foreach (Renderer r in Placed(c).GetComponentsInChildren<Renderer>(true))
                    foreach (Material m in r.sharedMaterials)
                    {
                        looked++;
                        if (ModelMaterials.CutIsLost(m)) wrong.Add($"{c.Kind}: material '{m.name}' on {r.name} (shader {m.shader.name})");
                    }
            }
            if (looked == 0) Assert.Ignore("no enemy has a model in this copy of the project (greybox shapes)");
            Assert.IsEmpty(wrong, "these would draw their cards as solid plates:\n" + string.Join("\n", wrong));
        }

        [Test]
        public void NoDecorMaterial_IsToldToCutOut_OnAShaderThatCannot()
        {
            DecorCatalog catalog = Catalog();
            var wrong = new List<string>();
            foreach (DecorEntry e in catalog.Entries)
            {
                if (e.Model == null) continue;
                foreach (Renderer r in e.Model.GetComponentsInChildren<Renderer>(true))
                    foreach (Material m in r.sharedMaterials)
                        if (ModelMaterials.CutIsLost(m)) wrong.Add($"{e.Id}: material '{m.name}' on {r.name} (shader {m.shader.name})");
            }
            Assert.IsEmpty(wrong, "these would draw their cards as solid plates:\n" + string.Join("\n", wrong));
        }

        [Test]
        public void TheBanditsHairBeardMoustacheAndLashes_AreCutOutByTheirPictures()
        {
            BanditConfig bandit = Enemy(EnemyKind.Bandit);
            if (bandit.Model == null) Assert.Ignore("the bandit has no model in this copy of the project (greybox shapes)");
            int cards = 0;
            var wrong = new List<string>();
            foreach (SkinnedMeshRenderer r in Placed(bandit).GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.sharedMesh == null || !System.Array.Exists(CardMeshes, part => r.sharedMesh.name.Contains(part))) continue;
                cards++;
                foreach (Material m in r.sharedMaterials)
                {
                    string fault = CutOutCheck.DrawsWholeCards(m, LeastCutoff);
                    if (fault != null) wrong.Add($"{r.sharedMesh.name}: {fault}");
                }
            }
            Assert.AreEqual(CardMeshes.Length, cards, "the bandit's model no longer has one hair, one beard, one moustache and one body mesh: has the model changed?");
            Assert.IsEmpty(wrong, "the bandit's hair or lashes would draw as solid plates:\n" + string.Join("\n", wrong));
        }

        [Test]
        public void TheBanditsEyes_AreNoMirrors()
        {
            BanditConfig bandit = Enemy(EnemyKind.Bandit);
            if (bandit.Model == null) Assert.Ignore("the bandit has no model in this copy of the project (greybox shapes)");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics card to read the picture through");
            int skins = 0;
            foreach (Renderer r in Placed(bandit).GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || !m.name.Contains(SkinMaterial)) continue;
                    skins++;
                    Assert.LessOrEqual(ModelMaterials.MostReflective(m), ModelMaterials.WetEye,
                        $"material '{m.name}' has texels as reflective as metal: the eyes it holds draw as blank mirrors");
                    if (m.HasProperty("metallicFactor")) Assert.AreEqual(0f, m.GetFloat("metallicFactor"), $"material '{m.name}' is metal: skin and eyes are not");
                }
            Assert.Greater(skins, 0, "the bandit has no material named for its " + SkinMaterial + ": has the model changed?");
        }

        [Test]
        public void DecorMarkedSeeThroughForNothing_IsDrawnSolid()
        {
            DecorCatalog catalog = Catalog();
            var wrong = new List<string>();
            foreach ((string id, string material) in ModelMaterials.DecorDrawnSolid)
                foreach ((Renderer r, Material m) in ShownBy(catalog, id, material))
                    if (ModelMaterials.IsSeeThrough(m)) wrong.Add($"{id}: material '{m.name}' on {r.name}");
            Assert.IsEmpty(wrong, "these are drawn with the glass though nothing of them is clear:\n" + string.Join("\n", wrong));
        }

        // A flame painted on black, with nothing in the picture to say that the black is not there: its maker meant it to be
        // added to what is behind it. Drawn as it is, each flame stands on a black card.
        [TestCase("candleholders", "brass_candleholders_flame")]
        public void AFlamePaintedOnBlack_ShowsNoneOfTheBlack(string id, string material)
        {
            const byte black = 24, hidden = 26;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics card to read the picture through");
            foreach ((Renderer r, Material m) in ShownBy(Catalog(), id, material))
            {
                Assert.IsTrue(ModelMaterials.IsSeeThrough(m), $"material '{m.name}' on {r.name} is drawn solid, black and all");
                Color32[] texels = ModelMaterials.Texels((Texture2D)m.GetTexture("baseColorTexture"));
                int shown = System.Array.FindAll(texels, t => t.r < black && t.g < black && t.b < black && t.a > hidden).Length;
                Assert.AreEqual(0, shown, $"black texels of '{m.name}' that are drawn, of {texels.Length}");
                Assert.Greater(System.Array.FindAll(texels, t => t.a > 200).Length, 0, "and the flame itself is there");
            }
        }

        [Test]
        public void DecorWithTornEdges_IsCutOut_NotDrawnWithTheGlass()
        {
            DecorCatalog catalog = Catalog();
            var wrong = new List<string>();
            foreach ((string id, string material, float _) in ModelMaterials.DecorCutOut)
                foreach ((Renderer r, Material m) in ShownBy(catalog, id, material))
                {
                    string fault = ModelMaterials.IsSeeThrough(m) ? $"material '{m.name}' is drawn with the glass"
                        : CutOutCheck.DrawsWholeCards(m, LeastCutoff)
                        ?? (m.GetShaderPassEnabled("DepthOnly") ? null : $"material '{m.name}' draws no depth, so nothing of it shows");
                    if (fault != null) wrong.Add($"{id}, {r.name}: {fault}");
                }
            Assert.IsEmpty(wrong, "torn cloth and the like is not cut out by its picture:\n" + string.Join("\n", wrong));
        }

        [Test]
        public void NothingElseInTheCatalogue_IsDrawnWithTheGlass()
        {
            DecorCatalog catalog = Catalog();
            var wrong = new List<string>();
            foreach (DecorEntry entry in catalog.Entries)
            {
                if (entry.Model == null) continue;
                foreach ((Renderer r, Material m) in ShownBy(catalog, entry.Id, ""))
                    if (ModelMaterials.IsSeeThrough(m) && System.Array.IndexOf(SeeThrough, m.name) < 0) wrong.Add($"{entry.Id}: material '{m.name}' on {r.name}");
            }
            Assert.IsEmpty(wrong, "these are drawn with the glass and nobody has looked whether they should be (if they should, add them to SeeThrough):\n"
                + string.Join("\n", wrong));
        }

        [Test]
        public void ALooseTreasure_IsDrawnSolid_ButForAGem()
        {
            var raid = AssetDatabase.LoadAssetAtPath<RaidConfig>(RaidPath);
            Assert.IsNotNull(raid, "no raid config at " + RaidPath);
            foreach ((string id, string _) in ModelMaterials.TreasureDrawnSolid)
                Assert.IsNotNull(raid.LooseTreasure(id), "there is no loose treasure called " + id);
            var wrong = new List<string>();
            foreach (TreasureItem item in raid.LooseTreasures)
            {
                if (item.Model == null) continue;
                var root = new GameObject("TreasureSolidTest");
                _made.Add(root);
                GameObject placed = ManorBuilder.PlaceTreasure(item, root.transform);
                foreach (Renderer r in placed.GetComponentsInChildren<Renderer>(false))
                    foreach (Material m in r.sharedMaterials)
                        if (ModelMaterials.IsSeeThrough(m) && System.Array.IndexOf(SeeThrough, m.name) < 0) wrong.Add($"{item.ItemId}: material '{m.name}' on {r.name}");
            }
            Assert.IsEmpty(wrong, "these are drawn with the glass though nothing of them is clear:\n" + string.Join("\n", wrong));
        }

        // The materials called "named" (all of them when it is empty) that the catalogue's piece "id" shows once it is placed.
        private List<(Renderer renderer, Material material)> ShownBy(DecorCatalog catalog, string id, string named)
        {
            var shown = new List<(Renderer, Material)>();
            int at = System.Array.FindIndex(catalog.Entries, e => e.Id == id);
            Assert.GreaterOrEqual(at, 0, "the catalogue has no piece called " + id);
            if (catalog.Entries[at].Model == null) return shown;
            var root = new GameObject("DecorMaterialTest");
            _made.Add(root);
            DecorBuilder.Build(root.transform, new[] { new DecorSpot(id, 0f, 0f, 0f) }, catalog);
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
                foreach (Material m in r.sharedMaterials)
                    if (m != null && m.name.Contains(named)) shown.Add((r, m));
            Assert.IsNotEmpty(shown, $"{id} shows no material called '{named}': has the model changed?");
            return shown;
        }

        // ---------------------------------------------------------------- setting a material up in a run that has drawn nothing yet

        // A run of the editor from the command line builds the maps before any frame is drawn. Until the first
        // frame no render pipeline is named, and a model's shader then answers for its built-in part, not HDRP's.
        private static Material BeforeTheFirstFrame(System.Func<Material, Material> change)
        {
            Shader shader = Shader.Find(ModelMaterials.CuttingShader);
            if (shader == null) Assert.Ignore("the model importer's shader is not in this copy of the project");
            string pipeline = Shader.globalRenderPipeline;
            try
            {
                Shader.globalRenderPipeline = "";
                return change(new Material(shader));
            }
            finally
            {
                Shader.globalRenderPipeline = pipeline;
            }
        }

        // Stone and wood tinted after HDRP had copied their colour were written with the old copy, and the next run mended their files:
        // 36 of them changed on disk with every other run (2026-12-26). The editor mends a material as it loads it, so this reads the files.
        [Test]
        public void OurMaterialsFiles_HoldTheColourAndPictureTheyShow_TwiceTheSame()
        {
            var old = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Gravelight/Materials", "Assets/Gravelight/Resources" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid), file = File.ReadAllText(path);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                string shown = material.HasProperty("_BaseColor") ? "_BaseColor" : "_UnlitColor";
                if (!material.HasProperty(shown) || !material.HasProperty("_Color")) continue;
                if ((StoredColour(file, shown) - StoredColour(file, "_Color")).magnitude > 0.001f) old.Add($"{material.name}: colour");
                if (material.HasProperty("_MainTex") && StoredPicture(file, shown + "Map") != StoredPicture(file, "_MainTex")) old.Add($"{material.name}: picture");
            }
            Assert.IsEmpty(old, "old copies:\n" + string.Join("\n", old));
        }

        private static Vector4 StoredColour(string file, string name)
        {
            Match m = Regex.Match(file, $@"- {name}: \{{r: ([^,]+), g: ([^,]+), b: ([^,]+), a: ([^}}]+)\}}");
            Assert.IsTrue(m.Success, name + " is in the file");
            float Part(int i) => float.Parse(m.Groups[i].Value, System.Globalization.CultureInfo.InvariantCulture);
            return new Vector4(Part(1), Part(2), Part(3), Part(4));
        }

        private static string StoredPicture(string file, string name) => Regex.Match(file, $@"- {name}:\s+m_Texture: (\{{[^}}]+\}})").Groups[1].Value;

        [Test]
        public void Validate_SwitchesTheCutOutOn_InARunThatHasDrawnNothingYet()
        {
            Material mat = BeforeTheFirstFrame(m =>
            {
                m.SetFloat("_AlphaCutoffEnable", 1f);
                ModelMaterials.Validate(m);
                return m;
            });

            try
            {
                Assert.IsTrue(mat.IsKeywordEnabled("_ALPHATEST_ON"), "the cut-out stayed off: every card of the material would draw whole");
            }
            finally
            {
                Object.DestroyImmediate(mat);
            }
        }

        [Test]
        public void MakeSolid_LeavesNothingOfTheGlass_InARunThatHasDrawnNothingYet()
        {
            Material mat = BeforeTheFirstFrame(m =>
            {
                // As the importer hands over a material its maker marked see-through.
                m.SetFloat("_SurfaceType", 1f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
                ModelMaterials.MakeSolid(m);
                return m;
            });

            try
            {
                Assert.IsFalse(ModelMaterials.IsSeeThrough(mat), "it is still drawn with the glass");
                Assert.Less(mat.renderQueue, (int)RenderQueue.Transparent, "it still waits its turn among the see-through things");
            }
            finally
            {
                Object.DestroyImmediate(mat);
            }
        }

        // A new material of the importer's shader, marked see-through the way the importer marks one: it also switches
        // off the pass that draws depth, which nothing see-through uses.
        private static Material AsImportedSeeThrough()
        {
            Shader shader = Shader.Find(ModelMaterials.CuttingShader);
            if (shader == null) Assert.Ignore("the model importer's shader is not in this copy of the project");
            var mat = new Material(shader);
            mat.SetFloat("_SurfaceType", 1f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetShaderPassEnabled("DepthOnly", false);
            return mat;
        }

        [Test]
        public void MakeSolid_SwitchesTheDepthPassBackOn()
        {
            Material mat = AsImportedSeeThrough();

            try
            {
                ModelMaterials.MakeSolid(mat);

                Assert.IsTrue(mat.GetShaderPassEnabled("DepthOnly"), "nothing solid can be drawn in front-to-back order without its depth");
            }
            finally
            {
                Object.DestroyImmediate(mat);
            }
        }

        [Test]
        public void MakeCutOut_CutsByThePicture_AndDrawsItsDepth()
        {
            Material mat = AsImportedSeeThrough();

            try
            {
                ModelMaterials.MakeCutOut(mat, 0.4f);

                Assert.IsFalse(ModelMaterials.IsSeeThrough(mat), "it is still drawn with the glass");
                Assert.IsTrue(mat.IsKeywordEnabled("_ALPHATEST_ON"), "its cut-out is switched off");
                Assert.AreEqual(0.4f, mat.GetFloat("alphaCutoff"), 0.0001f);
                // HDRP cuts in the depth pass alone and then draws only what that pass left: without it, nothing shows.
                Assert.IsTrue(mat.GetShaderPassEnabled("DepthOnly"), "a cut-out without its depth pass is not drawn at all");
            }
            finally
            {
                Object.DestroyImmediate(mat);
            }
        }

        [Test]
        public void Validate_AShaderHdrpCannotSetUp_IsRefusedAloud()
        {
            // A shader of the editor's own that is no HDRP shader: setting it up must not pass in silence.
            var mat = new Material(Shader.Find("Hidden/InternalErrorShader"));

            try
            {
                Assert.Throws<System.InvalidOperationException>(() => ModelMaterials.Validate(mat));
            }
            finally
            {
                Object.DestroyImmediate(mat);
            }
        }

        // ---------------------------------------------------------------- gloss into roughness, on made-up texels

        [Test]
        public void RoughnessOf_IsWhatGlossIsNot_AndNoMetal()
        {
            var wetEye = new Color32(230, 250, 255, 217);   // stored as a mirror, and glossy
            var dryCheek = new Color32(0, 26, 43, 64);

            Color32[] rough = ModelMaterials.RoughnessOf(new[] { wetEye, dryCheek });

            Assert.AreEqual(38, rough[0].g, "a glossy texel is a little rough");
            Assert.AreEqual(191, rough[1].g, "a dull texel is very rough");
            Assert.AreEqual(0, rough[0].b, "how reflective a texel was stored does not make it metal");
            Assert.AreEqual(0, rough[1].b);
        }

        [Test]
        public void RoughnessOf_GivesNewTexels_AndLeavesTheOnesItWasGiven()
        {
            var given = new[] { new Color32(10, 20, 30, 40) };

            Color32[] rough = ModelMaterials.RoughnessOf(given);

            Assert.AreEqual(new Color32(10, 20, 30, 40), given[0]);
            Assert.AreEqual(new Color32(255, 215, 0, 255), rough[0]);
        }
    }
}
