using System.Collections;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.DebugTools;
using Gravelight.Enemies;
using Gravelight.Loot;
using Gravelight.Player;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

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
            first.TakesAllAtOnce = true;      // nobody is here to close the page with the finds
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
            raid.TakesAllAtOnce = true;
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

        // It takes a relic, and there is only one of those in a stash.
        [UnityTest]
        public IEnumerator TheWardedVault_CanBeTried_InEitherMap([Values("AshfordManorGreybox", "UndercityGreybox")] string map)
        {
            yield return Load(map);
            var raid = Object.FindFirstObjectByType<RaidSession>();
            _try = LootTryDirector.Try(LootKind.RuneVault);
            yield return Ready(raid, LootKind.RuneVault, "Warded vault", PlayerClass.Fighter);
            Text room = Resources.FindObjectsOfTypeAll<Text>().Single(t => t.name == "RoomName" && t.gameObject.scene.isLoaded);
            if (map.StartsWith("Ashford")) Assert.IsTrue(room.enabled, "whoever has just come in reads the room's name");
            Assert.IsTrue(raid.TryStartLoot((LootInteractable)raid.Target), "there is a relic to open it with");
            yield return null;
            Assert.IsInstanceOf<RuneVaultGame>(raid.LootHost.Game);
            Assert.IsFalse(room.enabled, "but it does not stay before the ward");
        }

        // What is played on the thing itself and where there is one, who can do it, and what is heard of it in its first moments when they click: one of these.
        private const string House = "AshfordManorGreybox", Catacombs = "UndercityGreybox";
        private static readonly (LootKind kind, string map)[] OnTheThing = { (LootKind.RitualSkulls, House), (LootKind.RitualSkulls, Catacombs), (LootKind.Winch, House), (LootKind.PuzzleBox, House), (LootKind.PuzzleBox, Catacombs), (LootKind.AlchemistSeal, House), (LootKind.AlchemistSeal, Catacombs), (LootKind.CursedRelic, House), (LootKind.CursedRelic, Catacombs), (LootKind.Pickpocket, House), (LootKind.Pickpocket, Catacombs) };

        private static (PlayerClass who, AudioClip[] heard) Of(LootKind kind)
        {
            var audio = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioConfig>("Assets/Gravelight/Config/AudioConfig.asset");
            switch (kind)
            {
                case LootKind.RitualSkulls: return (PlayerClass.Wizard, new[] { audio.SkullWhispers[0] });
                case LootKind.PuzzleBox: return (PlayerClass.Fighter, new[] { audio.BoxTurns });
                case LootKind.Winch: return (PlayerClass.Fighter, new[] { audio.WinchHauls, audio.WinchSlips });
                case LootKind.AlchemistSeal: return (PlayerClass.Wizard, new[] { audio.JarPours });
                case LootKind.Pickpocket: return (PlayerClass.Rogue, new[] { audio.PurseMissed, audio.PurseCaught });
                case LootKind.CursedRelic: return (PlayerClass.Fighter, new[] { audio.RelicWakes, audio.RelicBeats });
                default: throw new System.ArgumentException(kind.ToString());
            }
        }

        [UnityTest]
        public IEnumerator EachIsPlayedOnTheThingItself_InEitherMap_AndIsHeard([ValueSource(nameof(OnTheThing))] (LootKind kind, string map) place)
        {
            (LootKind kind, string map) = place;
            (PlayerClass who, AudioClip[] heard) = Of(kind);
            yield return Load(map);
            var raid = Object.FindFirstObjectByType<RaidSession>();
            _try = LootTryDirector.Try(kind);
            yield return Ready(raid, kind, null, who);
            var mini = new ScriptedMinigameInput();
            raid.LootHost.SetInput(mini);
            Assert.IsTrue(raid.TryStartLoot((LootInteractable)raid.Target), "it can be tried");
            CloseUp eyes = CloseUp.Of(Object.FindFirstObjectByType<FighterController>());
            for (float t = 0f; !eyes.Arrived; t += Time.deltaTime)
            {
                Assert.Less(t, 2f, "the eyes go up to it");
                yield return null;
            }
            for (float t = 0f; !Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(s => s.clip != null && heard.Contains(s.clip)); t += Time.deltaTime)
            {
                Assert.Less(t, 3f, $"{heard[0].name} is heard");
                mini.PressPrimary();
                yield return null;
            }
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

        // Whoever can do it stands before it, it is to be done, and nobody is there to disturb them.
        private static IEnumerator Ready(RaidSession raid, LootKind kind, string named, PlayerClass who = PlayerClass.Ranger)
        {
            yield return new WaitForSeconds(0.7f);
            if (raid == null) raid = Object.FindFirstObjectByType<RaidSession>();
            Assert.AreEqual(RaidSession.Phase.Raid, raid.CurrentPhase);
            Assert.AreEqual(who, raid.ChosenClass.Class);
            Assert.AreEqual(kind, (raid.Target as LootInteractable)?.Kind, "the player looks at it");
            if (named != null) Assert.AreEqual(named, ((LootInteractable)raid.Target).DisplayName);
            Assert.IsFalse(((LootInteractable)raid.Target).Done);
            Assert.IsEmpty(BanditAI.Living.Where(b => b != ((LootInteractable)raid.Target).Victim).Select(b => b.name), "nobody disturbs them");
        }
    }
}
