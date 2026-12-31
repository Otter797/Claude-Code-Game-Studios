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
            string map = SceneManager.GetActiveScene().name;
            SceneManager.CreateScene("AfterLootTry");
            yield return SceneManager.UnloadSceneAsync(map);
        }

        private static IEnumerator Load(string map)
        {
            Time.captureDeltaTime = 1f / 30f;
            yield return SceneManager.LoadSceneAsync(map, LoadSceneMode.Single);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheTrappedChest_CanBeTriedAtOnce_AndThenTheOneOfTheNextMap()
        {
            yield return Load("AshfordManorGreybox");
            var first = Object.FindFirstObjectByType<RaidSession>();
            first.UseEphemeralStash();
            _try = LootTryDirector.Try(LootKind.TrappedChest);
            yield return Ready(first, LootKind.TrappedChest, "Trapped coffer");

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

            yield return Gone(first);
            Assert.AreEqual("UndercityGreybox", SceneManager.GetActiveScene().name, "the manor has only one");
            yield return Ready(null, LootKind.TrappedChest, "Trapped coffer");
        }

        [UnityTest]
        public IEnumerator AHiddenMechanism_CanBeAskedForByName_WhicheverMapItIsIn_AndIsFoundOnesNext()
        {
            yield return Load("UndercityGreybox");
            var first = Object.FindFirstObjectByType<RaidSession>();
            _try = LootTryDirector.Try(LootKind.HiddenMechanism, "portrait");
            yield return Gone(first);
            yield return Ready(null, LootKind.HiddenMechanism, "Portrait");

            var raid = Object.FindFirstObjectByType<RaidSession>();
            var portrait = (LootInteractable)raid.Target;
            var mini = new ScriptedMinigameInput();
            raid.LootHost.SetInput(mini);
            Assert.IsTrue(raid.TryStartLoot(portrait));
            yield return null;
            var game = (LatchGame)raid.LootHost.Game;
            mini.Pointer = game.WayTo(new Vector2(game.Model.LatchAcross, game.Model.LatchUp));
            yield return null;
            mini.PressPrimary();
            for (float t = 0f; !portrait.Done; t += Time.deltaTime)
            {
                Assert.Less(t, 6f, "the portrait is open");
                yield return null;
            }
            yield return Gone(raid);
            yield return Ready(null, LootKind.HiddenMechanism, "Nailed portrait");
        }

        // How long a map takes to load is a matter of the clock on the wall.
        private static IEnumerator Gone(RaidSession raid)
        {
            for (float from = Time.realtimeSinceStartup; raid != null;)
            {
                Assert.Less(Time.realtimeSinceStartup - from, 60f, "a map is set up anew");
                yield return null;
            }
        }

        // The ranger stands before it, it is to be done, and nobody is there to disturb them.
        private static IEnumerator Ready(RaidSession raid, LootKind kind, string named)
        {
            yield return new WaitForSeconds(0.7f);
            if (raid == null) raid = Object.FindFirstObjectByType<RaidSession>();
            Assert.AreEqual(RaidSession.Phase.Raid, raid.CurrentPhase);
            Assert.AreEqual(PlayerClass.Ranger, raid.ChosenClass.Class);
            Assert.AreEqual(kind, (raid.Target as LootInteractable)?.Kind, "the player looks at it");
            Assert.AreEqual(named, ((LootInteractable)raid.Target).DisplayName);
            Assert.IsFalse(((LootInteractable)raid.Target).Done);
            Assert.IsEmpty(BanditAI.Living.Select(b => b.name), "nobody disturbs them");
        }
    }
}
