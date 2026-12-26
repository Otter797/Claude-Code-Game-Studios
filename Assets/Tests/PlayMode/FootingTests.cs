using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Core;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Skills;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// The player begins a raid at exactly the height of the floor, and the frames right after a map is loaded are long. From there
    /// one long step could take a body of the player's height right through the floor, about once in sixteen.
    /// </summary>
    public sealed class FootingTests : EffectStage
    {
        // From frames in which a step is longer than the floor is thick up to the longest the game allows, seconds.
        private static readonly float[] Frames = { 0.16f, 0.19f, 0.22f, 0.25f, 0.2676f, 0.29f, 0.31f, 0.333f };
        // A body stands a skin's width over the floor, or on it. Lower than this it is on its way down, metres.
        private const float Under = -0.1f;

        private static FighterConfig Player => AssetDatabase.LoadAssetAtPath<FighterConfig>(Config + "FighterConfig.asset");

        [TearDown]
        public void RunAtTheUsualPace() => Time.captureDeltaTime = 0f;

        // The height, the radius and the scale of everyone in the game.
        private static Dictionary<string, (float High, float Radius, float Scale)> Bodies
        {
            get
            {
                var all = new Dictionary<string, (float, float, float)>
                {
                    ["Player"] = (Player.StandingHeight, 0.35f, 1f),
                    ["PlayerCrouched"] = (Player.CrouchHeight, 0.35f, 1f),
                    ["Wolf"] = (0.9f, 0.3f, 1f),
                };
                foreach (string guid in AssetDatabase.FindAssets("t:BanditConfig", new[] { Config.TrimEnd('/') }))
                {
                    var enemy = AssetDatabase.LoadAssetAtPath<BanditConfig>(AssetDatabase.GUIDToAssetPath(guid));
                    all[enemy.name] = (enemy.BodyHeight, 0.35f, enemy.BodyScale);
                }
                return all;
            }
        }

        private static IEnumerable<string> Everyone => Bodies.Keys.OrderBy(name => name, System.StringComparer.Ordinal);

        private static void Size(CharacterController body, float height)
        {
            body.height = height;
            body.center = Vector3.up * height * 0.5f;
        }

        private static void SetDown(Component body, Vector3 at)
        {
            var cc = body.GetComponent<CharacterController>();
            cc.enabled = false;
            body.transform.position = at;
            cc.enabled = true;
        }

        private static Vector3 Spot(int i) => new Vector3(-4f + i * 0.37f % 8f, 0f, -4f + i * 0.53f % 8f);

        [UnityTest]
        public IEnumerator NobodyIsMovedThroughTheFloor([ValueSource(nameof(Everyone))] string who)
        {
            (float height, float radius, float scale) = Bodies[who];
            Build(PlayerClass.Fighter, new SkillId[0]);
            Arena.Player.gameObject.SetActive(false);
            var body = new GameObject("Body").AddComponent<CharacterController>();
            body.transform.localScale = Vector3.one * scale;
            body.radius = radius;
            body.minMoveDistance = 0f;
            Size(body, height);
            yield return null;
            int under = 0;
            const int Tries = 4000;
            for (int i = 0; i < Tries; i++)
            {
                SetDown(body, Spot(i));
                Physics.SyncTransforms();
                float rising = 0f;
                for (int f = 0; f < 5; f++) Footing.Move(body, Vector3.zero, ref rising, -20f, 0.002f + (i * 0.0171f + f * 0.093f) % 0.33f);
                if (body.transform.position.y < Under) under++;
            }
            Assert.AreEqual(0, under, $"of {Tries} set down, how many fell through the floor");
        }

        [UnityTest]
        public IEnumerator ThePlayerAndTheWolf_StayOnTheFloor_InLongFrames()
        {
            Build(PlayerClass.Ranger, new SkillId[0]);
            Arena.Player.Config.StandingHeight = Player.StandingHeight;
            var tuning = Make<RangerSkillsConfig>();
            tuning.WolfDuration = 1e6f;
            WolfCompanion wolf = WolfCompanion.Summon(Arena.Player, tuning);
            Size(wolf.GetComponent<CharacterController>(), Player.StandingHeight);
            for (float until = Time.time + 0.5f; Time.time < until;) yield return null;   // it grows to its height
            int player = 0, companion = 0;
            const int Tries = 200;
            for (int i = 0; i < Tries; i++)
            {
                Time.captureDeltaTime = Frames[i % Frames.Length];
                SetDown(Arena.Player, Spot(i));
                SetDown(wolf, Spot(i) + Vector3.right * 1.2f);
                Physics.SyncTransforms();
                for (int f = 0; f < 4; f++) yield return null;
                if (Arena.Player.transform.position.y < Under) player++;
                if (wolf.transform.position.y < Under) companion++;
            }
            Assert.AreEqual((0, 0), (player, companion), $"of {Tries} times, how often the player and the wolf fell through the floor");
        }

        [UnityTest]
        public IEnumerator Enemies_StayOnTheFloor_InLongFrames()
        {
            Vector3[] posts = Enumerable.Range(0, 64).Select(i => new Vector3(-7f + i % 8 * 2f, 0f, -7f + i / 8 * 2f)).ToArray();
            Build(PlayerClass.Fighter, new SkillId[0], posts);
            BanditAI[] enemies = Object.FindObjectsByType<BanditAI>(FindObjectsSortMode.None);
            Assert.AreEqual(posts.Length, enemies.Length);
            foreach (BanditAI e in enemies) Size(e.GetComponent<CharacterController>(), Player.StandingHeight);   // at which the feet come out a hair low
            int under = 0;
            foreach (float frame in Frames)
            {
                Time.captureDeltaTime = frame;
                for (int i = 0; i < posts.Length; i++) SetDown(enemies[i], posts[i]);
                Physics.SyncTransforms();
                for (int i = 0; i < 5; i++) yield return null;
                under += enemies.Count(e => e.transform.position.y < Under);
            }
            Assert.AreEqual(0, under, $"of {posts.Length * Frames.Length} set down, how many fell through the floor");
        }

        [UnityTest]
        public IEnumerator ALongFrame_GoesAsFarAsItsSecondsSay()
        {
            Build(PlayerClass.Fighter, new SkillId[0]);
            yield return null;
            Arena.Player.enabled = false;
            var body = Arena.Player.GetComponent<CharacterController>();
            float rising = 0f;
            SetDown(body, new Vector3(-2f, 0.08f, 0f));
            Physics.SyncTransforms();
            Footing.Move(body, Vector3.right * 4f, ref rising, -20f, 0.31f);
            Assert.AreEqual(-2f + 4f * 0.31f, body.transform.position.x, 0.005f, "over the ground, metres");
            // High over it, it falls as a stone does.
            SetDown(body, new Vector3(0f, 3f, 0f));
            Physics.SyncTransforms();
            rising = 0f;
            Footing.Move(body, Vector3.zero, ref rising, -20f, 0.3f);
            Assert.AreEqual(-6f, rising, 0.001f, "metres a second after 0.3 s");
        }
    }
}
