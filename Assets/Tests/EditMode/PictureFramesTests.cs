using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.EditorTools;
using Gravelight.Game;
using Gravelight.Loot;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The pictures of the house. All of them were cuts of one landscape, in frames of today with a pane of glass, and even what
    /// the game calls a portrait showed no one. These are the frames as they are made, and the manor as it is built.
    /// </summary>
    public sealed class PictureFramesTests
    {
        private const string Map = "Assets/Gravelight/Scenes/AshfordManorGreybox.unity", Gallery = "Portrait Gallery";
        // How much a painting may be out of its own proportions, as a share: less than anyone sees.
        private const float Stretched = 0.01f;

        private Scene _scene;

        [TearDown]
        public void Close()
        {
            if (_scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
            _scene = default;
        }

        private static bool Shows(Material m, string kind) => m != null && m.name.StartsWith(kind, System.StringComparison.Ordinal);

        private static MeshFilter CanvasOf(string id)
        {
            var frame = AssetDatabase.LoadAssetAtPath<GameObject>(PictureFrames.PathOf(id));
            Assert.IsNotNull(frame, id + " is made by the map builder");
            return frame.GetComponentsInChildren<MeshFilter>(true).Single(f =>
                Shows(f.GetComponent<Renderer>().sharedMaterial, PictureFrames.PortraitName) || Shows(f.GetComponent<Renderer>().sharedMaterial, PictureFrames.PaintingName));
        }

        [TestCaseSource(typeof(PictureFrames), nameof(PictureFrames.Ids))]
        public void APainting_IsAsWideForItsHeight_AsItWasPainted(string id)
        {
            MeshFilter canvas = CanvasOf(id);
            Texture picture = canvas.GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseColorMap");
            // The file's own measure: the import can squeeze a picture without a word.
            ((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(picture))).GetSourceTextureWidthAndHeight(out int wide, out int high);
            Vector2[] shown = canvas.sharedMesh.uv;
            float across = (shown.Max(p => p.x) - shown.Min(p => p.x)) * wide, up = (shown.Max(p => p.y) - shown.Min(p => p.y)) * high;
            Vector3 size = canvas.sharedMesh.bounds.size;

            Assert.AreEqual(1f, size.x / size.y / (across / up), Stretched, $"{size.x:0.000} x {size.y:0.000} m show {across:0} x {up:0} dots of the picture");
        }

        [TestCaseSource(typeof(PictureFrames), nameof(PictureFrames.People))]
        public void APortrait_IsShownWhole_AndInAllItsDetail(string id)
        {
            MeshFilter canvas = CanvasOf(id);
            var picture = (Texture2D)canvas.GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseColorMap");
            ((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(picture))).GetSourceTextureWidthAndHeight(out int wide, out int high);
            Vector2[] shown = canvas.sharedMesh.uv;

            Assert.AreEqual((wide, high), (picture.width, picture.height), "dots, as it was cut");
            Assert.AreEqual((0f, 1f, 0f, 1f), (shown.Min(p => p.x), shown.Max(p => p.x), shown.Min(p => p.y), shown.Max(p => p.y)), "the part of it that is shown");
        }

        // Turned round, a face still looks like a face: only one who knows the picture sees it. The front looks along +Z, so that +x is on one's left.
        [TestCaseSource(typeof(PictureFrames), nameof(PictureFrames.Ids))]
        public void APainting_IsNotShownInAMirror(string id)
        {
            Mesh mesh = CanvasOf(id).sharedMesh;
            Vector3[] points = mesh.vertices;
            Vector2[] shown = mesh.uv;
            int left = System.Array.FindIndex(points, p => p.x == points.Max(q => q.x)), low = System.Array.FindIndex(points, p => p.y == points.Min(q => q.y));

            Assert.AreEqual(shown.Min(p => p.x), shown[left].x, 1e-5f, "its left edge is on one's left");
            Assert.AreEqual(shown.Min(p => p.y), shown[low].y, 1e-5f, "and its lower edge is below");
            Assert.Greater(mesh.normals[0].z, 0.99f, "it looks out of its frame");
        }

        // A pane shows the torches of the room instead of what is painted behind it, and nobody had one over a picture.
        [Test]
        public void NoPicture_HangsBehindGlass()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DecorCatalog>("Assets/Gravelight/Config/DecorCatalog.asset");
            Assume.That(catalog, Is.Not.Null, "the game has its decor");
            List<DecorEntry> frames = catalog.Entries.Where(e => e.Id.StartsWith("frame_")).ToList();
            Assert.GreaterOrEqual(frames.Count, PictureFrames.Decor.Length);
            foreach (DecorEntry entry in frames)
            {
                GameObject frame = Object.Instantiate(entry.Model);
                try
                {
                    ModelFit.Swap(frame, entry.Swaps);
                    foreach (Renderer r in frame.GetComponentsInChildren<Renderer>(true))
                        foreach (Material m in r.sharedMaterials) Assert.IsFalse(ModelFit.IsSeeThrough(m), $"{entry.Id} has {m.name}");
                }
                finally
                {
                    Object.DestroyImmediate(frame);
                }
            }
        }

        // What each thing of the manor shows that is a picture: a painting of ours, or the canvas of the gilt frame.
        private List<(Renderer on, string picture)> Pictures()
        {
            _scene = EditorSceneManager.OpenScene(Map, OpenSceneMode.Additive);
            var all = new List<(Renderer, string)>();
            foreach (Renderer r in _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>()))
                foreach (Material m in r.sharedMaterials)
                    if (Shows(m, PictureFrames.PortraitName) || Shows(m, PictureFrames.PaintingName) || (m != null && m.name.EndsWith("_canvas"))) all.Add((r, m.name));
            return all;
        }

        [Test]
        public void ThePortraitGallery_ShowsFourPeople_AndNoPictureTwice()
        {
            var layout = ScriptableObject.CreateInstance<ManorConfig>();
            try
            {
                List<string> pictures = Pictures().Where(p => LootRules.RoomAt(layout, p.on.bounds.center) == Gallery).Select(p => p.picture).ToList();
                string all = string.Join(", ", pictures);
                Assert.AreEqual(pictures.Distinct().Count(), pictures.Count, "each once: " + all);
                Assert.GreaterOrEqual(pictures.Count(p => p.StartsWith(PictureFrames.PortraitName)), 4, "people: " + all);
            }
            finally
            {
                Object.DestroyImmediate(layout);
            }
        }

        [Test]
        public void TheMechanismsCalledPortraits_ShowPeople_EachSomeoneElse_AndTheNailedOneItsIron()
        {
            List<(Renderer on, string picture)> pictures = Pictures();
            string Shown(string called, out LootInteractable piece)
            {
                piece = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<LootInteractable>()).Single(l => l.DisplayName == called);
                Transform at = piece.transform;
                return pictures.Where(p => p.on.transform.IsChildOf(at)).Select(p => p.picture).Single();
            }
            string free = Shown("Portrait", out LootInteractable hinged), fast = Shown("Nailed portrait", out LootInteractable nailed);
            bool Banded(LootInteractable piece) => piece.GetComponentsInChildren<MeshRenderer>().Any(r => r.name == PictureFrames.BandsName);

            StringAssert.StartsWith(PictureFrames.PortraitName, free);
            StringAssert.StartsWith(PictureFrames.PortraitName, fast);
            Assert.AreNotEqual(free, fast);
            Assert.IsTrue(Banded(nailed), "one sees why it takes a pry bar");
            Assert.IsFalse(Banded(hinged), "and that the other needs none");
        }
    }
}
