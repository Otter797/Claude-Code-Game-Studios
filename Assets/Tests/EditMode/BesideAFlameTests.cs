using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.EditorTools;
using Gravelight.Game;
using Gravelight.Loot;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The manor's walls and timbers are painted dark, and its flames are as bright as they need. What stands right beside one and
    /// is painted light, or polished, burns white in it: a painting by a torch did, and behind their candles the relic's
    /// altar and the dial of the safe (model pass, 2026-12-25).
    /// </summary>
    public sealed class BesideAFlameTests
    {
        // How much of the light that falls on it such a thing gives back, at most: on the whole, and where it is lightest.
        private const float MostOnTheWhole = 0.2f, MostAnywhere = 0.2f;
        // How rough its paint and its steel are, at least, 0..1: a flame in smooth steel is as wide as the steel and white all over.
        private const float RoughPaint = 0.6f, RoughSteel = 0.55f;
        // How much of it clean glass gives back, at most.
        private const float Mist = 0.001f;
        // How brightly a treasure's glint lights the ground under it, lux: enough to find it by, and not a pool of white. And how much
        // of that a pale treasure may give back.
        private const float Findable = 10f, Pool = 60f, PlainWhite = 20f;
        private static readonly Color Luminance = new Color(0.2126f, 0.7152f, 0.0722f);

        private GameObject _parent;

        [SetUp]
        public void SetUp()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics card to read pictures through");
            _parent = new GameObject("BesideAFlameTest");
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_parent);

        private Transform Loot(LootKind kind, string name)
        {
            var game = AssetDatabase.LoadAssetAtPath<LootConfig>("Assets/Gravelight/Config/LootConfig.asset");
            Assume.That(game != null, "the game has a loot config");
            LootBuilder.Build(_parent.transform, new[] { new LootSpot(kind, name, Vector3.zero, 0f, false, Vector3.forward * 3f) }, game, null, Vector3.zero, 4f, true);
            return _parent.transform.Find(name).Find("Visual");
        }

        private static Color At(Color32[] texels, Texture picture, Vector2 uv) =>
            texels[Mathf.Clamp((int)(Mathf.Repeat(uv.y, 1f) * picture.height), 0, picture.height - 1) * picture.width + Mathf.Clamp((int)(Mathf.Repeat(uv.x, 1f) * picture.width), 0, picture.width - 1)];

        // The materials drawn on a thing, each with where on its pictures the corners of its faces lie.
        private static IEnumerable<(Material mat, List<Vector2> uv)> Painted(Transform thing)
        {
            foreach (MeshFilter part in thing.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = part.GetComponent<Renderer>();
                if (renderer == null || !renderer.enabled) continue;
                Vector2[] uv = part.sharedMesh.uv;
                Material[] mats = renderer.sharedMaterials;
                for (int m = 0; m < mats.Length && m < part.sharedMesh.subMeshCount; m++)
                {
                    var on = new List<Vector2>();
                    foreach (int i in part.sharedMesh.GetTriangles(m)) on.Add(uv[i]);
                    yield return (mats[m], on);
                }
            }
        }

        private static float GivenBack(Color paint, Color tint)
        {
            Color light = paint.linear * tint.linear * Luminance;
            return light.r + light.g + light.b;
        }

        [Test]
        public void TheRelicsAltar_IsOldMarble_NotWhite()
        {
            Transform visual = Loot(LootKind.CursedRelic, "Cursed relic");
            Object.DestroyImmediate(visual.Find("Relic").gameObject);
            float sum = 0f;
            int corners = 0;
            foreach ((Material mat, List<Vector2> uv) in Painted(visual))
            {
                if (!(mat.GetTexture("baseColorTexture") is Texture2D paint)) continue;
                Color32[] texels = ModelMaterials.Texels(paint);
                foreach (Vector2 at in uv) sum += GivenBack(At(texels, paint, at), mat.GetColor("baseColorFactor"));
                corners += uv.Count;
            }
            Assert.Greater(corners, 0, "the altar is drawn");
            Assert.Less(sum / corners, MostOnTheWhole, "how much of its candle's light the altar gives back");
        }

        [Test]
        public void TheSafe_IsWornDull_AndIsNoMirrorForItsCandle()
        {
            float paint = 0f, steel = 0f;
            int painted = 0, bare = 0;
            foreach ((Material mat, List<Vector2> uv) in Painted(Loot(LootKind.Safe, "Strongbox")))
            {
                if (!(mat.GetTexture("metallicRoughnessTexture") is Texture2D shine)) continue;
                Color32[] texels = ModelMaterials.Texels(shine);
                foreach (Vector2 at in uv)
                {
                    Color c = At(texels, shine, at);
                    float rough = c.g * mat.GetFloat("roughnessFactor");
                    if (c.b * mat.GetFloat("metallicFactor") > 0.5f)
                    {
                        steel += rough;
                        bare++;
                    }
                    else
                    {
                        paint += rough;
                        painted++;
                    }
                }
            }
            Assert.Greater(bare, 0, "it has a steel dial");
            Assert.Greater(painted, 0, "and painted plates");
            Assert.Greater(steel / bare, RoughSteel, "how rough its dial, handle and hinges are");
            Assert.Greater(paint / painted, RoughPaint, "how rough its paint is");
        }

        // Its glint hangs close over a treasure. How bright it is where it is brightest: right under it, on what the treasure lies on.
        private float Lux(RaidConfig raid, TreasureItem item)
        {
            Light glint = ManorBuilder.Glint(raid, item, _parent.transform);
            if (glint == null) return 0f;
            float high = glint.transform.localPosition.y;
            return glint.intensity / (high * high);
        }

        [Test]
        public void ATreasuresGlint_IsEnoughToFindItBy_AndLaysNoPoolOfWhiteUnderIt()
        {
            var raid = AssetDatabase.LoadAssetAtPath<RaidConfig>("Assets/Gravelight/Config/RaidConfig.asset");
            Assume.That(raid != null && raid.LooseTreasures != null && raid.LooseTreasures.Length > 0, "the game has treasures");
            var wrong = new List<string>();
            foreach (TreasureItem item in raid.LooseTreasures)
            {
                float lux = Lux(raid, item);
                if (lux < Findable || lux > Pool) wrong.Add($"{item.ItemId}: {lux:0.0} lux");
            }
            CollectionAssert.IsEmpty(wrong, $"the ground under each is lit by {Findable} to {Pool} lux");
        }

        [TestCase("bone_dice")]
        [TestCase("pearl_necklace")]
        public void APaleTreasure_IsNotDrawnPlainWhiteByItsGlint(string id)
        {
            var raid = AssetDatabase.LoadAssetAtPath<RaidConfig>("Assets/Gravelight/Config/RaidConfig.asset");
            Assume.That(raid != null && raid.LooseTreasure(id).HasValue, "the game has the treasure");
            TreasureItem item = raid.LooseTreasure(id).Value;
            float most = 0f;
            foreach ((Material mat, List<Vector2> uv) in Painted(ManorBuilder.PlaceTreasure(item, _parent.transform).transform))
            {
                if (!(mat.GetTexture("baseColorTexture") is Texture2D paint) || uv.Count == 0) continue;
                Color32[] texels = ModelMaterials.Texels(paint);
                float sum = 0f;
                foreach (Vector2 at in uv) sum += GivenBack(At(texels, paint, at), mat.GetColor("baseColorFactor"));
                most = Mathf.Max(most, sum / uv.Count);
            }
            Assert.Greater(most, 0.2f, "it is pale");
            Assert.Less(most * Lux(raid, item), PlainWhite, $"how much of its glint's {Lux(raid, item):0.0} lux it gives back, at {most:0.00} of the light");
        }

        // A pane that is white, however thin, gives light back wherever light falls on it: a mist over what hangs behind it.
        [TestCase("frame_tall")]
        [TestCase("frame_wide")]
        [TestCase("frame_small")]
        public void TheGlassOverAPainting_LaysNoMistOnIt(string id)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DecorCatalog>("Assets/Gravelight/Config/DecorCatalog.asset");
            Assume.That(catalog != null, "the game has its decor");
            Assume.That(catalog.TryFind(id, out DecorEntry entry) && entry.Model != null, "the game has the frame");
            GameObject frame = Object.Instantiate(entry.Model, _parent.transform);
            ModelFit.Swap(frame, entry.Swaps);
            int panes = 0;
            foreach ((Material mat, List<Vector2> _) in Painted(frame.transform))
            {
                if (!ModelFit.IsSeeThrough(mat)) continue;
                panes++;
                Color tint = mat.GetColor("_BaseColor");
                Assert.Less(GivenBack(Color.white, tint) * tint.a, Mist, mat.name + " gives back this much of the light that falls on it");
            }
            Assert.Greater(panes, 0, "the frame has a pane of glass");
        }

        [Test]
        public void ThePaintingThatHangsByATorch_IsDarkWithVarnish()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DecorCatalog>("Assets/Gravelight/Config/DecorCatalog.asset");
            Assume.That(catalog != null && catalog.TryFind("frame_wide", out DecorEntry entry) && entry.Model != null, "the game has the painting");
            catalog.TryFind("frame_wide", out entry);
            GameObject frame = Object.Instantiate(entry.Model, _parent.transform);
            ModelFit.Swap(frame, entry.Swaps);
            float most = 0f;
            foreach ((Material mat, List<Vector2> uv) in Painted(frame.transform))
            {
                if (!mat.name.StartsWith("Painting") || !(mat.GetTexture("_BaseColorMap") is Texture2D paint)) continue;
                Color32[] texels = ModelMaterials.Texels(paint);
                Vector2 scale = mat.GetTextureScale("_BaseColorMap"), offset = mat.GetTextureOffset("_BaseColorMap");
                Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
                foreach (Vector2 at in uv)
                {
                    low = Vector2.Min(low, at);
                    high = Vector2.Max(high, at);
                }
                // All over the canvas: it is one flat face, and what is painted on it lies between its corners.
                for (float x = 0.02f; x < 1f; x += 0.04f)
                    for (float y = 0.02f; y < 1f; y += 0.04f)
                        most = Mathf.Max(most, GivenBack(At(texels, paint, Vector2.Scale(new Vector2(Mathf.Lerp(low.x, high.x, x), Mathf.Lerp(low.y, high.y, y)), scale) + offset), mat.GetColor("_BaseColor")));
            }
            Assert.Greater(most, 0f, "there is a painting in the frame");
            Assert.Less(most, MostAnywhere, "how much of the torch's light its sky gives back");
        }
    }
}
