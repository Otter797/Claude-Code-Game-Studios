using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// What the menus between raids show of the maps as they are built. At the first place chosen in the manor a marble bust stood right
    /// before the camera, and in the Catacombs a ghoul (2026-12-31).
    /// </summary>
    public sealed class MenuPlacesTests
    {
        private const string Raid = "Assets/Gravelight/Config/RaidConfig.asset", Classes = "Assets/Gravelight/Config/ClassRoster.asset";
        // From how far off and how high the menus look at the figure, metres (HubStage).
        private const float Off = 4.3f, High = 1.15f;
        // What is wider than this is part of the house, whose box says nothing of where one can see through it: there rays must do, metres.
        private const float Furniture = 3.2f;

        private Scene _scene;

        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        [TestCase("AshfordManorGreybox")]
        [TestCase("UndercityGreybox")]
        public void NothingStands_BetweenTheMenusAndTheFigure(string map)
        {
            MapEntry entry = AssetDatabase.LoadAssetAtPath<RaidConfig>(Raid).Maps.First(m => m.SceneName == map);
            Assert.AreEqual(1f, entry.FigureFaces.magnitude, 0.01f, "it has a place for the figure");
            _scene = EditorSceneManager.OpenScene($"Assets/Gravelight/Scenes/{map}.unity", OpenSceneMode.Additive);
            Physics.SyncTransforms();
            List<Renderer> furniture = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>())
                .Where(r => r.enabled && !OfSomeone(r) && r.bounds.size.x < Furniture && r.bounds.size.z < Furniture).ToList();
            Assert.Greater(furniture.Count, 100, "things looked at");

            Vector3 at = entry.FigureAt, side = Vector3.Cross(Vector3.up, entry.FigureFaces), eye = at + entry.FigureFaces * Off + Vector3.up * High;
            var wrong = new HashSet<string>();
            foreach (float high in new[] { 0.3f, 0.7f, 1.1f, 1.5f, 1.9f })
                foreach (float wide in new[] { -0.45f, 0f, 0.45f })
                {
                    Vector3 way = at + side * wide + Vector3.up * high - eye;
                    foreach (RaycastHit hit in Physics.RaycastAll(eye, way, way.magnitude, ~0, QueryTriggerInteraction.Ignore))
                        if (!OfSomeone(hit.collider)) wrong.Add(hit.collider.name);
                    foreach (Renderer thing in furniture)
                        if (thing.bounds.IntersectRay(new Ray(eye, way), out float far) && far < way.magnitude) wrong.Add(thing.name);
                }
            Assert.IsEmpty(wrong, "in the way: " + string.Join(", ", wrong));

            Assert.IsTrue(Physics.Raycast(at + Vector3.up, Vector3.down, out RaycastHit floor, 1.5f, ~0, QueryTriggerInteraction.Ignore), "there is a floor");
            Assert.AreEqual(at.y, floor.point.y, 0.03f, "and the figure stands on it");
        }

        // The menus hide the enemies, and the player has no body.
        private static bool OfSomeone(Component part) => part.GetComponentInParent<BanditAI>() != null || part.GetComponentInParent<FighterController>() != null;

        [Test]
        public void EveryMap_HasItsPicture_AndEveryClassItsFigure()
        {
            foreach (MapEntry map in AssetDatabase.LoadAssetAtPath<RaidConfig>(Raid).Maps)
            {
                Assert.IsNotNull(map.Picture, map.DisplayName);
                Assert.IsNotEmpty(map.Line, map.DisplayName);
            }
            foreach (ClassConfig cls in AssetDatabase.LoadAssetAtPath<ClassRoster>(Classes).Classes)
            {
                Assert.IsNotNull(cls.Figure, cls.DisplayName);
                if (cls.Class == PlayerClass.Rogue) Assert.AreEqual(cls.WeaponItemId, cls.FigureWeapon, "he has a dagger in each hand");
            }
        }
    }
}
