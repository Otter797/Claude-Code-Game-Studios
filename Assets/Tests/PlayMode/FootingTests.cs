using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravelight.Combat;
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
    /// one long step could take a body of the player's height right through the floor, about once in sixteen. And whoever stands or
    /// walks has their feet on it, not over it.
    /// </summary>
    public sealed class FootingTests : EffectStage
    {
        // From frames in which a step is longer than the floor is thick up to the longest the game allows, seconds.
        private static readonly float[] Frames = { 0.16f, 0.19f, 0.22f, 0.25f, 0.2676f, 0.29f, 0.31f, 0.333f };
        // A body stands a skin's width over the floor, or on it. Lower than this it is on its way down, metres.
        private const float Under = -0.1f;
        // How far off the floor the feet of whoever stands or walks may be, metres.
        private const float OnTheFloor = 0.005f;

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
        private static IEnumerable<string> Enemies => Everyone.Where(name => name.EndsWith("Config"));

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

        // Found on 2026-12-29: all of them hovered 8 cm over it, as far as physics keeps a capsule off what it stands on.
        [UnityTest]
        public IEnumerator EveryEnemy_HasItsFeetOnTheFloor([ValueSource(nameof(Enemies))] string who, [Values(false, true)] bool fromAnOlderMap)
        {
            Time.captureDeltaTime = 1f / 60f;
            Build(PlayerClass.Fighter, new SkillId[0]);
            Arena.Player.Config.MaxHealth = 100000f;
            var type = AssetDatabase.LoadAssetAtPath<BanditConfig>(Config + who + ".asset");
            BanditAI enemy = ArenaBuilder.SpawnBandit(type, Make<ArenaConfig>(), Arena.Player, new Vector3(2.5f, 0f, 6f), Arena.Root.transform, null, null, false);
            if (fromAnOlderMap)
            {
                // The maps hold bodies whose capsule begins at their feet.
                GameObject saved = enemy.gameObject;
                Size(saved.GetComponent<CharacterController>(), type.BodyHeight);
                enemy = Object.Instantiate(saved, saved.transform.parent).GetComponent<BanditAI>();
                Object.DestroyImmediate(saved);
            }
            for (int i = 0; i < 20; i++) yield return null;
            Assert.AreEqual(0f, enemy.transform.position.y, OnTheFloor, "standing, metres over the floor");
            Vector3 from = enemy.transform.position;
            enemy.Alert();
            float worst = 0f;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                if (Mathf.Abs(enemy.transform.position.y) > Mathf.Abs(worst)) worst = enemy.transform.position.y;
            }
            Assert.Greater(Vector3.Distance(from, enemy.transform.position), 0.3f, "metres it walked");
            Assert.AreEqual(0f, worst, OnTheFloor, "walking, metres over the floor");
        }

        [UnityTest]
        public IEnumerator ThePlayer_HasTheirFeetOnTheFloor_StandingWalkingAndCrouching()
        {
            Time.captureDeltaTime = 1f / 60f;
            Build(PlayerClass.Fighter, new SkillId[0]);
            FighterConfig sizes = Arena.Player.Config;
            (sizes.StandingHeight, sizes.CrouchHeight, sizes.EyeOffsetFromTop) = (Player.StandingHeight, Player.CrouchHeight, Player.EyeOffsetFromTop);
            foreach ((bool crouched, float speed) in new[] { (false, 0f), (false, 1f), (true, 1f), (true, 0f), (false, -1f) })
            {
                (Keys.CrouchHeld, Keys.Move) = (crouched, new Vector2(0f, speed));
                float worst = 0f;
                for (int i = 0; i < 40; i++)
                {
                    yield return null;
                    if (Mathf.Abs(Arena.Player.transform.position.y) > Mathf.Abs(worst)) worst = Arena.Player.transform.position.y;
                }
                string how = $"crouched {crouched}, walking {speed}";
                float high = crouched ? sizes.CrouchHeight : sizes.StandingHeight;
                Assert.AreEqual(0f, worst, OnTheFloor, "metres over the floor, " + how);
                Assert.AreEqual(high - sizes.EyeOffsetFromTop, Arena.Player.Eyes.position.y, OnTheFloor, "how high the eyes are, metres, " + how);
                // What can be hit of someone without bones is as high as they are.
                float top = 0f, low = 1f;
                foreach (ZoneCapsule zone in Arena.Player.GetComponent<HitBody>().Zones())
                {
                    top = Mathf.Max(top, Mathf.Max(zone.A.Y, zone.B.Y) + zone.Radius);
                    low = Mathf.Min(low, Mathf.Min(zone.A.Y, zone.B.Y) - zone.Radius);
                }
                Assert.AreEqual(high, top, 0.02f, "the top of the head that is hit, metres, " + how);
                Assert.AreEqual(0f, low, 0.02f, "the soles that are hit, metres, " + how);
            }
        }

        [UnityTest]
        public IEnumerator TheWolf_HasItsFeetOnTheFloor()
        {
            Time.captureDeltaTime = 1f / 60f;
            Build(PlayerClass.Ranger, new SkillId[0]);
            var tuning = Make<RangerSkillsConfig>();
            tuning.WolfDuration = 1e6f;
            WolfCompanion wolf = WolfCompanion.Summon(Arena.Player, tuning);
            SetDown(wolf, new Vector3(4f, 0f, 5f));
            Vector3 from = wolf.transform.position;
            float worst = 0f;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                if (Mathf.Abs(wolf.transform.position.y) > Mathf.Abs(worst)) worst = wolf.transform.position.y;
            }
            Assert.Greater(Vector3.Distance(from, wolf.transform.position), 0.5f, "metres it ran to its owner");
            Assert.AreEqual(0f, worst, OnTheFloor, "metres over the floor");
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
