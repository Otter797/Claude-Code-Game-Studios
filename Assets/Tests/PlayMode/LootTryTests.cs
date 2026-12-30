using System.Collections;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.DebugTools;
using Gravelight.Enemies;
using Gravelight.Loot;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>Trying a loot spot's minigame by hand: the player is put before it in the real map, and again when it is over.</summary>
    public class LootTryTests
    {
        private LootTryDirector _try;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_try != null) Object.Destroy(_try.gameObject);
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            SceneManager.CreateScene("AfterLootTry");
            yield return SceneManager.UnloadSceneAsync("AshfordManorGreybox");
        }

        [UnityTest]
        public IEnumerator TheTrappedChest_CanBeTriedAtOnce_AndAgainWhenItIsOver()
        {
            Time.captureDeltaTime = 1f / 30f;
            yield return SceneManager.LoadSceneAsync("AshfordManorGreybox", LoadSceneMode.Single);
            yield return null;
            var first = Object.FindFirstObjectByType<RaidSession>();
            first.UseEphemeralStash();
            _try = LootTryDirector.Try(LootKind.TrappedChest);
            yield return Ready(first);

            var mini = new ScriptedMinigameInput();
            first.LootHost.SetInput(mini);
            var coffer = (LootInteractable)first.Target;
            Assert.IsTrue(first.TryStartLoot(coffer), "the chest can be tried");
            yield return null;
            var game = (WireTrapGame)first.LootHost.Game;
            mini.PressNumber(game.Model.Slack + 1);
            yield return null;
            mini.PressAlternate();
            for (float t = 0f; !coffer.Done; t += Time.deltaTime)
            {
                Assert.Less(t, 5f, "the chest is open");
                yield return null;
            }

            // How long a map takes to load is a matter of the clock on the wall.
            for (float from = Time.realtimeSinceStartup; first != null;)
            {
                Assert.Less(Time.realtimeSinceStartup - from, 60f, "the map is set up anew");
                yield return null;
            }
            yield return Ready(null);
        }

        // The ranger stands before the chest, it is to be done, and nobody is there to disturb them.
        private static IEnumerator Ready(RaidSession raid)
        {
            yield return new WaitForSeconds(0.7f);
            if (raid == null) raid = Object.FindFirstObjectByType<RaidSession>();
            Assert.AreEqual(RaidSession.Phase.Raid, raid.CurrentPhase);
            Assert.AreEqual(PlayerClass.Ranger, raid.ChosenClass.Class);
            Assert.AreEqual(LootKind.TrappedChest, (raid.Target as LootInteractable)?.Kind, "the player looks at the chest");
            Assert.IsFalse(((LootInteractable)raid.Target).Done);
            Assert.IsEmpty(BanditAI.Living.Select(b => b.name), "nobody disturbs them");
        }
    }
}
