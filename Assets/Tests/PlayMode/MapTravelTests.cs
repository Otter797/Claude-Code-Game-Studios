using System.Collections;
using Gravelight.Core;
using Gravelight.Game;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>Travelling between the built maps from the stash screen, and raiding the undercity.</summary>
    public class MapTravelTests
    {
        private const string ManorScene = "AshfordManorGreybox";
        private const string UndercityScene = "UndercityGreybox";
        private const string UndercityName = "The Catacombs";

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // A journey that a failed test has only just begun arrives first.
            for (int frame = 0; frame < 4; frame++) yield return null;
            // Leave an empty scene behind: a loaded map would pause time on its stash screen and
            // add a second player to every test that runs after this one.
            Scene empty = SceneManager.CreateScene("AfterMapTravel" + _runs++);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            }
            Time.timeScale = 1f;
        }

        private static int _runs;

        private static RaidSession Session()
        {
            var raid = Object.FindFirstObjectByType<RaidSession>();
            Assert.IsNotNull(raid, "the scene has a raid session");
            raid.UseEphemeralStash();
            return raid;
        }

        [UnityTest]
        public IEnumerator TravelFromTheManorStash_LoadsTheUndercity_AndARaidStartsThere()
        {
            // Arrange
            yield return SceneManager.LoadSceneAsync(ManorScene, LoadSceneMode.Single);
            yield return null;
            RaidSession manor = Session();
            Assert.AreEqual("Ashford Manor", manor.CurrentMapName);
            Assert.AreEqual(UndercityScene, manor.NextMap?.SceneName);

            // Act
            Assert.IsTrue(manor.TravelToNextMap());
            for (int frame = 0; frame < 30 && SceneManager.GetActiveScene().name != UndercityScene; frame++) yield return null;     // the screen goes black first
            yield return null;

            // Assert
            Assert.AreEqual(UndercityScene, SceneManager.GetActiveScene().name);
            RaidSession undercity = Session();
            Assert.AreEqual(UndercityName, undercity.CurrentMapName);
            Assert.AreEqual(ManorScene, undercity.NextMap?.SceneName, "the way back is offered");
            foreach (Gravelight.Enemies.BanditAI enemy in Object.FindObjectsByType<Gravelight.Enemies.BanditAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Vector3 at = enemy.transform.position;
                foreach (Collider c in Physics.OverlapCapsule(at + Vector3.up * 1.2f, at + Vector3.up * 1.6f, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    Assert.IsTrue(c.GetComponentInParent<Gravelight.Enemies.BanditAI>() != null || c.GetComponentInParent<Gravelight.Player.FighterController>() != null,
                        $"{enemy.name} at {at} stands in or against {c.name}");
            }
            Assert.Greater(undercity.Barrels.Count, 0, "the saved scene keeps its searchable barrels");
            Assert.Greater(undercity.Pickups.Count, 0, "the saved scene keeps its loose treasure");
            Assert.IsTrue(undercity.BeginEphemeralRaid(PlayerClass.Fighter));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(RaidSession.Phase.Raid, undercity.CurrentPhase);
            var nav = Object.FindFirstObjectByType<ManorNavigator>();
            var player = Object.FindFirstObjectByType<Gravelight.Player.FighterController>();
            Assert.AreEqual("Sewer Gate", nav.RoomName(player.transform.position), "the raid starts at the sewer gate");
            Assert.Greater(player.transform.position.y, -0.5f, "the kit floor holds the player up");
        }

        [UnityTest]
        public IEnumerator Travel_IsRefused_DuringARaid()
        {
            // Arrange
            yield return SceneManager.LoadSceneAsync(ManorScene, LoadSceneMode.Single);
            yield return null;
            RaidSession manor = Session();
            Assert.IsTrue(manor.BeginEphemeralRaid(PlayerClass.Fighter));
            yield return null;

            // Act
            bool travelled = manor.TravelToNextMap();
            yield return null;

            // Assert
            Assert.IsFalse(travelled);
            Assert.AreEqual(ManorScene, SceneManager.GetActiveScene().name);
        }
    }
}
