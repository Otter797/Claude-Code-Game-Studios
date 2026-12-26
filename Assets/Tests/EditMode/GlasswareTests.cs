using System.Collections.Generic;
using System.Linq;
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
    /// Glass that drew as something else (model audit, 2026-12-25): the wooden lantern's panes were black boards that hid
    /// the candle inside, and the hourglass's bulbs were black marble.
    /// </summary>
    public sealed class GlasswareTests
    {
        private const string PropsPath = "Assets/Gravelight/Config/PropModels.asset";
        private const string HourglassPiece = "hourglass";
        // What of a clean pane may be hidden at most, how much of a pane at least must be that clean, and how much dust hides at least.
        private const byte Clean = 26;
        private const float LeastClean = 0.25f, LeastDust = 0.4f;

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
                if (made != null) Object.DestroyImmediate(made);
            _made.Clear();
        }

        private T Made<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
        }

        private static PropModels Props()
        {
            var props = AssetDatabase.LoadAssetAtPath<PropModels>(PropsPath);
            Assert.IsNotNull(props, "no prop models at " + PropsPath);
            return props;
        }

        // What is wrong with a pane made of "m" that would hide what is behind it, or null when most of it can be seen through.
        private static string Hides(Material m)
        {
            if (!ModelMaterials.IsSeeThrough(m)) return $"'{m.name}' is solid";
            string slot = m.HasProperty("_BaseColorMap") ? "_BaseColorMap" : "baseColorTexture", tint = m.HasProperty("_BaseColor") ? "_BaseColor" : "baseColorFactor";
            float share = m.GetColor(tint).a;
            var picture = m.GetTexture(slot) as Texture2D;
            if (picture == null) return share * 255f <= Clean ? null : $"'{m.name}' hides {share:P0} of what is behind it";
            int clean = 0;
            Color32[] texels = ModelMaterials.Texels(picture);
            foreach (Color32 t in texels)
                if (t.a * share <= Clean) clean++;
            return clean >= texels.Length * LeastClean ? null : $"'{m.name}' is clear over only {(float)clean / texels.Length:P0} of its picture '{picture.name}'";
        }

        private static List<Material> Panes(GameObject under)
        {
            var panes = new List<Material>();
            foreach (Renderer r in under.GetComponentsInChildren<Renderer>(false))
                foreach (Material m in r.sharedMaterials)
                    if (m != null && m.name.IndexOf("glass", System.StringComparison.OrdinalIgnoreCase) >= 0) panes.Add(m);
            return panes;
        }

        private GameObject Placed(string piece)
        {
            DecorCatalog catalog = Props().Decor;
            Assert.IsNotNull(catalog, "the prop models have no decor catalogue");
            int at = System.Array.FindIndex(catalog.Entries, e => e.Id == piece);
            Assert.GreaterOrEqual(at, 0, "the catalogue has no piece called " + piece);
            if (catalog.Entries[at].Model == null) Assert.Ignore($"the {piece} has no model in this copy of the project");
            var root = Made(new GameObject("GlassTest"));
            DecorBuilder.Build(root.transform, new[] { new DecorSpot(piece, 0f, 0f, 0f) }, catalog);
            return root;
        }

        private GameObject LitLantern(PropModels props, int index)
        {
            if (props.Lantern == null) Assert.Ignore("the lantern has no model in this copy of the project");
            var root = Made(new GameObject("LanternTest"));
            var flame = Made(new Material(Shader.Find("HDRP/Lit")) { name = "TestFlame" });
            ManorLighting.BuildLantern(root.transform, Vector3.zero, Made(ScriptableObject.CreateInstance<AtmosphereConfig>()), props, new ArenaMaterials { Flame = flame }, index);
            return root;
        }

        private static void NeedsGraphics()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics card to read pictures through");
        }

        // ---------------------------------------------------------------- the lanterns

        [Test]
        public void ALitLantern_HasPanesYouCanSeeThrough()
        {
            NeedsGraphics();
            List<Material> panes = Panes(LitLantern(Props(), 0));

            Assert.IsNotEmpty(panes, "the lantern shows no pane of glass: has the model changed?");
            foreach (Material m in panes) Assert.IsNull(Hides(m), "the candle in the lantern cannot be seen: a pane of " + Hides(m));
        }

        [TestCase("lantern_wood")]
        [TestCase("lantern_lit")]
        public void ALanternInTheDecor_HasPanesYouCanSeeThrough(string piece)
        {
            NeedsGraphics();
            List<Material> panes = Panes(Placed(piece));

            Assert.IsNotEmpty(panes, "the lantern shows no pane of glass: has the model changed?");
            foreach (Material m in panes) Assert.IsNull(Hides(m), "the candle in the lantern cannot be seen: a pane of " + Hides(m));
        }

        [Test]
        public void ALanternsFlame_BeginsOnTheWick_WhateverStandsRoundIt()
        {
            // A box a metre high, a candle in its middle whose wick ends at 0.4, a post at the side and the ring on its roof.
            var points = new[] { new Vector3(-0.2f, 0f, -0.2f), new Vector3(0.2f, 0f, 0.2f), new Vector3(-0.2f, 0.55f, -0.2f), new Vector3(0f, 1f, 0f), new Vector3(0.03f, 0.35f, 0f), new Vector3(0f, 0.4f, 0.01f) };
            Assert.IsTrue(CandleFlames.InLantern(points, out CandleFlames.Flame flame));
            Assert.Less(flame.Foot.y, 0.4f, "it begins below the wick's end");
            Assert.Greater(flame.Foot.y + flame.Tall, 0.4f, "and rises over it");
            Assert.AreEqual(0.01f, flame.Foot.z, 1e-5f);

            Assert.IsFalse(CandleFlames.InLantern(points.Take(4).ToArray(), out _), "nothing stands in this one");
        }

        [TestCase(0)]
        [TestCase(5)]
        public void ALitLantern_HasItsFlameOnTheWickOfItsCandle(int index)
        {
            PropModels props = Props();
            GameObject root = LitLantern(props, index);
            Transform flame = null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>())
                if (t.name == "Flame") flame = t;
            Assert.IsNotNull(flame, "the lantern gives light and shows no flame");

            // The candle is what stands on the lantern's middle line under its roof: its highest point is its wick.
            float height = props.LanternHeight;
            Vector3 wick = Vector3.negativeInfinity;
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>())
            {
                if (f.transform == flame) continue;
                foreach (Vector3 p in f.sharedMesh.vertices)
                {
                    Vector3 at = f.transform.TransformPoint(p);
                    if (new Vector2(at.x, at.z).magnitude < height * 0.05f && at.y < height * 0.6f && at.y > wick.y) wick = at;
                }
            }
            Bounds b = flame.GetComponent<Renderer>().bounds;
            Assert.Less(b.min.y, wick.y, "the flame hangs above the candle");
            Assert.Greater(b.max.y, wick.y + height * 0.03f, "the flame is down in the wax");
            Assert.Less(new Vector2(b.center.x - wick.x, b.center.z - wick.z).magnitude, height * 0.02f, "the flame is beside the wick");
            Assert.AreEqual("TestFlame", flame.GetComponent<Renderer>().sharedMaterial.name, "the flame is not made of flame");
            Assert.AreEqual(ShadowCastingMode.Off, flame.GetComponent<Renderer>().shadowCastingMode, "a flame casts no shadow");
            Assert.IsNull(flame.GetComponent<Collider>(), "a flame is nothing to walk into");
        }

        [Test]
        public void Panes_AreClearWhereThePictureIsBlack_AndDustyWhereItIsGrey()
        {
            var black = new Color32(20, 20, 20, 255);
            var smear = new Color32(45, 45, 45, 255);
            var dust = new Color32(75, 70, 65, 255);

            Color32[] panes = Glassware.Panes(new[] { black, smear, dust });

            Assert.LessOrEqual(panes[0].a, Clean, "clean glass hides next to nothing");
            Assert.Greater(panes[0].a, 0, "but it is still there");
            Assert.Greater(panes[1].a, panes[0].a);
            Assert.Less(panes[1].a, (panes[0].a + panes[2].a) / 2, "a smear half as bright as dust hides less than half as much");
            Assert.GreaterOrEqual(panes[2].a, LeastDust * 255f, "dust hides what is behind it");
            Assert.Less(panes[2].a, 255, "but not all of it");
            Assert.Greater(panes[0].r, black.r * 3, "what little of a clean pane shows is dust, not black");
        }

        // ---------------------------------------------------------------- the hourglass

        [Test]
        public void TheHourglass_HasBulbsYouCanSeeThrough_InASolidFrame()
        {
            NeedsGraphics();
            int solid = 0, clear = 0;
            foreach (Renderer r in Placed(HourglassPiece).GetComponentsInChildren<Renderer>(false))
            {
                Mesh mesh = r.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(mesh.subMeshCount, r.sharedMaterials.Length, "every part has a material and every material a part");
                for (int i = 0; i < mesh.subMeshCount; i++)
                {
                    int faces = (int)mesh.GetIndexCount(i) / 3;
                    if (ModelMaterials.IsSeeThrough(r.sharedMaterials[i])) clear += faces;
                    else solid += faces;
                }
            }
            Assert.Greater(clear, 0, "the hourglass has no glass: its bulbs draw as black marble");
            Assert.Greater(solid, clear, "its frame is solid");
        }

        // A mesh of flat squares side by side, each with its own four corners; square i's picture is at "uv[i]" (its two faces' both).
        private Mesh Squares(params Vector2[] uv)
        {
            var points = new List<Vector3>();
            var pictures = new List<Vector2>();
            var corners = new List<int>();
            for (int i = 0; i < uv.Length; i++)
            {
                int at = points.Count;
                foreach (Vector2 c in new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up })
                {
                    points.Add(new Vector3(i * 3f + c.x, c.y, 0f));
                    pictures.Add(uv[i]);
                }
                corners.AddRange(new[] { at, at + 1, at + 2, at, at + 2, at + 3 });
            }
            var mesh = Made(new Mesh());
            mesh.SetVertices(points);
            mesh.SetUVs(0, pictures);
            mesh.SetTriangles(corners, 0);
            return mesh;
        }

        private static bool LeftHalf(Vector2 uv) => uv.x < 0.5f;

        [Test]
        public void PartGlass_PutsTheClearPiecesLast_AndLosesNothing()
        {
            Mesh source = Squares(new Vector2(0.9f, 0.5f), new Vector2(0.1f, 0.5f), new Vector2(0.8f, 0.5f));

            Mesh parted = Made(Glassware.PartGlass(source, LeftHalf));

            Assert.AreEqual(2, parted.subMeshCount);
            Assert.AreEqual(source.vertexCount, parted.vertexCount);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 0, 2, 3, 8, 9, 10, 8, 10, 11 }, parted.GetTriangles(0), "the solid squares, first and third");
            CollectionAssert.AreEqual(new[] { 4, 5, 6, 4, 6, 7 }, parted.GetTriangles(1), "the clear one");
            CollectionAssert.AreEqual(source.uv, parted.uv, "each keeps its place in the picture");
        }

        [Test]
        public void PartGlass_TakesABulbWhole_WithTheSandPaintedOnItsRim()
        {
            // Two clear squares and one that is not, corner to corner: points of their own where they meet, as at a seam.
            Mesh source = Squares(new Vector2(0.1f, 0.5f), new Vector2(0.1f, 0.5f), new Vector2(0.9f, 0.5f), new Vector2(0.9f, 0.5f));
            Vector3[] points = source.vertices;
            for (int i = 0; i < 12; i++) points[i].x -= i / 4 * 2f;   // squares 0, 1 and 2 now touch; 3 stands apart
            source.vertices = points;
            source.RecalculateBounds();

            Mesh parted = Made(Glassware.PartGlass(source, LeftHalf));

            Assert.AreEqual(3 * 6, parted.GetTriangles(1).Length, "the bulb goes whole: a shard of it left behind would hang in the air");
            Assert.AreEqual(6, parted.GetTriangles(0).Length);
        }

        [Test]
        public void PartGlass_OfAMeshWithNoGlass_IsNothing()
        {
            Assert.IsNull(Glassware.PartGlass(Squares(new Vector2(0.9f, 0.5f), new Vector2(0.8f, 0.5f)), LeftHalf));
        }
    }
}
