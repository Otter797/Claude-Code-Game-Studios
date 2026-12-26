using System.Linq;
using Gravelight.Config;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The reflection each roofed room gets, so polished metal indoors has a room to reflect.</summary>
    public class ManorReflectionsTests
    {
        private ManorConfig _layout;
        private AtmosphereConfig _atmosphere;
        private Transform _root;

        [SetUp]
        public void SetUp()
        {
            _layout = ScriptableObject.CreateInstance<ManorConfig>();
            _layout.Rooms = new[]
            {
                new ManorRoom("Hall", new Vector2(2f, -6f), new Vector2(12f, 8f)),
                new ManorRoom("Yard", new Vector2(20f, 0f), new Vector2(6f, 6f)),
                new ManorRoom("Cellar", new Vector2(-14f, 3f), new Vector2(4f, 10f)),
            };
            _atmosphere = ScriptableObject.CreateInstance<AtmosphereConfig>();
            _atmosphere.OpenRooms = new[] { "Yard" };
            _root = new GameObject("Root").transform;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root.gameObject);
            Object.DestroyImmediate(_layout);
            Object.DestroyImmediate(_atmosphere);
        }

        [Test]
        public void EveryRoofedRoom_GetsOne_AtItsMiddle()
        {
            Transform reflections = ManorReflections.Build(_root, _layout, _atmosphere);
            Assert.AreEqual(2, reflections.childCount, "the yard is open to the sky and reflects that");
            Transform hall = reflections.Find("Reflection_Hall");
            Assert.IsNotNull(hall);
            Assert.IsNotNull(hall.GetComponent<ReflectionProbe>());
            Assert.AreEqual(new Vector3(2f, _layout.WallHeight * 0.5f, -6f), hall.localPosition);
            Assert.IsNotNull(reflections.Find("Reflection_Cellar"));
            Assert.IsNull(reflections.Find("Reflection_Yard"));
        }

        [Test]
        public void TurnedOff_BuildsNothing()
        {
            _atmosphere.RoomReflections = false;
            Assert.IsNull(ManorReflections.Build(_root, _layout, _atmosphere));
            Assert.AreEqual(0, _root.childCount);
        }

        [Test]
        public void NoMoreThanTheMostAllowed_AreBuilt()
        {
            _atmosphere.MaxReflections = 1;
            Assert.AreEqual(1, ManorReflections.Build(_root, _layout, _atmosphere).childCount);
        }

        [Test]
        public void ItsBox_IsTheRoomAndALittlePastIt()
        {
            Vector3 size = ManorReflections.Size(_layout.Rooms[0], 4.5f);
            Assert.That(size.y, Is.InRange(4.7f, 5.5f), "past the floor and the ceiling");
            Assert.Greater(size.x, 12f, "it reaches into the doorways, so two rooms' reflections meet");
            Assert.Less(size.x, 14f);
            Assert.AreEqual(size.x - 12f, size.z - 8f, 0.0001f, "the same reach past every wall");
        }

        [Test]
        public void AVaultedRooms_ReachesUpToItsCrown()
        {
            _layout.Ceilings = new[] { new RoomCeiling("Cellar", CeilingStyle.Barrel, 2f, 1f) };
            Transform reflections = ManorReflections.Build(_root, _layout, _atmosphere);
            foreach ((string room, float top) in new[] { ("Hall", _layout.WallHeight), ("Cellar", _layout.WallHeight + 2f) })
            {
                var probe = reflections.Find("Reflection_" + room).GetComponent<HDAdditionalReflectionData>();
                Vector3 middle = probe.transform.position;
                Assert.AreEqual(1f, Strength(probe, new Vector3(middle.x, top, middle.z)), 0.001f, room);
                Assert.AreEqual(0f, Strength(probe, new Vector3(middle.x, top + 1f, middle.z)), 0.001f, "the yard over the roof of the " + room);
            }
        }

        // On its very edge a box gives nothing. These ended in the floor: indoors every floor reflected the night sky instead
        // of its room, and the moon lay on the great hall's boards as a grey patch (2026-12-26).
        [TestCase("AshfordManorGreybox", "ManorConfig", 7)]
        [TestCase("UndercityGreybox", "UndercityLayout", 9)]
        public void AFloor_AndTheCeilingOverIt_ReflectTheirRoom_AndNotTheSky(string map, string config, int atLeast)
        {
            var layout = AssetDatabase.LoadAssetAtPath<ManorConfig>($"Assets/Gravelight/Config/{config}.asset");
            Scene scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            try
            {
                HDAdditionalReflectionData[] probes = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HDAdditionalReflectionData>()).ToArray();
                Assert.GreaterOrEqual(probes.Length, atLeast, "rooms with a reflection");
                foreach (HDAdditionalReflectionData probe in probes)
                {
                    Vector3 at = probe.transform.position;
                    ManorRoom room = layout.Rooms.First(r => probe.name == "Reflection_" + r.Name && Mathf.Abs(r.Center.x - at.x) < 0.01f && Mathf.Abs(r.Center.y - at.z) < 0.01f);
                    foreach (float high in new[] { 0f, 0.01f, 1.5f, ManorCeilings.Top(layout, room) })
                        Assert.AreEqual(1f, Strength(probe, new Vector3(at.x + 1f, high, at.z - 1f)), 0.001f, $"{room.Name}, {high:0.00} m up");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // The renderer draws a sky of its own for every box, however alike they are, and keeps it: HDRP 17.3 tells skies apart by its
        // clouds too, used or not, and by the number of the object that holds them. At 1024 pixels a side those copies alone filled six
        // gigabytes of the graphics card in the Undercity (2026-12-26). The sky one sees is not drawn from them, only what shines back of it.
        [Test]
        public void TheSkiesOfAllBoxes_TakeLittleRoom([Values("AshfordManorGreybox", "UndercityGreybox")] string map, [Values("High Fidelity", "Balanced", "Performant")] string quality)
        {
            var renderer = QualitySettings.GetRenderPipelineAssetAt(System.Array.IndexOf(QualitySettings.names, quality)) as HDRenderPipelineAsset;
            Assert.IsNotNull(renderer, "the game is drawn by HDRP");
            double side = (int)renderer.currentPlatformRenderPipelineSettings.lightLoopSettings.skyReflectionSize;
            Scene scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            try
            {
                int boxes = scene.GetRootGameObjects().Sum(g => g.GetComponentsInChildren<HDAdditionalReflectionData>().Length);
                Assert.Greater(boxes, 0, "rooms with a reflection");
                // Six sides of eight bytes a pixel, a third more for its smaller pictures, and all that once more for what is rough. A box is
                // drawn one side a frame, and what a side was drawn with is kept for three; one more is for the player's own eyes.
                double megabytes = (boxes * 3 + 1) * 2 * 6 * side * side * 8 * 4 / 3 / 1048576;
                Assert.LessOrEqual(megabytes, 512, $"megabytes of sky, for {boxes} boxes at {side} pixels a side");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // How much of its reflection a box gives a place, as the renderer reckons it (InfluenceBoxWeight in its VolumeProjection.hlsl):
        // how far inside the nearest side the place is, as a share of the way over which that side fades in.
        private static float Strength(HDAdditionalReflectionData probe, Vector3 at)
        {
            InfluenceVolume box = probe.influenceVolume;
            Vector3 half = box.boxSize * 0.5f, from = at - probe.transform.position, low = half + from, high = half - from;
            Vector3 fadeLow = box.boxBlendDistanceNegative, fadeHigh = box.boxBlendDistancePositive;
            return Mathf.Clamp01(Mathf.Min(low.x / fadeLow.x, low.y / fadeLow.y, low.z / fadeLow.z, high.x / fadeHigh.x, high.y / fadeHigh.y, high.z / fadeHigh.z));
        }
    }
}
