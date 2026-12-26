using System.Collections;
using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using Gravelight.Raid;
using Gravelight.Skills;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// Enemies and the ranger's wolf walk round what stands in a room (2026-12-26). They used to walk straight at whoever they
    /// were after, and with a table in between they pushed against it for as long as one stayed behind it.
    /// </summary>
    public class WalkRoundTests
    {
        // All in the Great Hall, between its two rows of pillars; the table stands across the way.
        private static readonly Vector3 Below = new Vector3(0f, 0f, -26f), Table = new Vector3(0f, 0f, -20f), Above = new Vector3(0f, 0f, -14f);
        private static readonly Vector3 AnotherRoom = new Vector3(22f, 0f, -10f);

        private ArenaRefs _manor;
        private ArenaConfigs _configs;
        private RangerSkillsConfig _ranger;

        [SetUp]
        public void SetUp()
        {
            _configs = new ArenaConfigs
            {
                Fighter = ScriptableObject.CreateInstance<FighterConfig>(),
                Longsword = ScriptableObject.CreateInstance<LongswordConfig>(),
                Bandit = ScriptableObject.CreateInstance<BanditConfig>(),
                Overwhelmed = ScriptableObject.CreateInstance<OverwhelmedConfig>(),
                Arena = ScriptableObject.CreateInstance<ArenaConfig>(),
                Hud = ScriptableObject.CreateInstance<HudConfig>(),
                Manor = ScriptableObject.CreateInstance<ManorConfig>(),
            };
            _ranger = ScriptableObject.CreateInstance<RangerSkillsConfig>();
            _configs.Fighter.MaxHealth = 100000f;                      // survive the whole test
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);  // never attack
            _configs.Bandit.LoseInterestTime = 0f;                     // keep chasing
            _configs.Manor.Bandits = new[] { Below };
            _configs.Manor.PlayerSpawn = Above;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (WolfCompanion w in Object.FindObjectsByType<WolfCompanion>(FindObjectsSortMode.None)) Object.Destroy(w.gameObject);
            if (_manor?.Root != null) Object.Destroy(_manor.Root);
            foreach (ScriptableObject o in new ScriptableObject[] { _configs.Fighter, _configs.Longsword, _configs.Bandit, _configs.Overwhelmed, _configs.Arena, _configs.Hud, _configs.Manor, _ranger })
                Object.Destroy(o);
        }

        private BanditAI Build()
        {
            _manor = ManorBuilder.Build(_configs, default);
            _manor.Player.SetInput(new ScriptedFighterInput());
            return _manor.Bandits[0];
        }

        // Something solid on the floor, as high as a table.
        private void Put(Vector3 at, float wide, float deep, float yaw = 0f)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Table";
            box.transform.SetParent(_manor.Root.transform, false);
            box.transform.SetPositionAndRotation(at + Vector3.up * 0.425f, Quaternion.Euler(0f, yaw, 0f));
            box.transform.localScale = new Vector3(wide, 0.85f, deep);
            Physics.SyncTransforms();
        }

        private static void Set(BanditAI bandit, Vector3 at)
        {
            var body = bandit.GetComponent<CharacterController>();
            body.enabled = false;
            bandit.transform.position = at;
            body.enabled = true;
            Physics.SyncTransforms();
        }

        // A shut door in the doorway between the library and the treasury.
        private LockedDoor Postern()
        {
            ManorOpening gap = _configs.Manor.PosternDoors[0];
            var door = new GameObject("Postern");
            door.transform.SetParent(_manor.Root.transform, false);
            door.transform.position = new Vector3(gap.Position.x, 0f, gap.Position.y);
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(door.transform, false);
            hinge.localPosition = new Vector3(gap.Width * -0.5f, 0f, 0f);
            GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.transform.SetParent(hinge, false);
            leaf.transform.localPosition = new Vector3(gap.Width * 0.5f, 1.2f, 0f);
            leaf.transform.localScale = new Vector3(gap.Width, 2.4f, 0.14f);
            Physics.SyncTransforms();
            var made = door.AddComponent<LockedDoor>();
            made.Configure(hinge, Gravelight.Core.LockTier.Master, "Postern door");
            return made;
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        // Waits until they are as near as `near`, and says how it went.
        private static IEnumerator Until(Transform who, System.Func<Vector3> goal, float near, float seconds, List<string> trail)
        {
            float start = Time.time, next = 0f;
            while (Flat(who.position, goal()) > near && Time.time - start < seconds)
            {
                if (Time.time - start >= next)
                {
                    trail.Add($"{Time.time - start:0} s ({who.position.x:0.0}, {who.position.z:0.0})");
                    next += 1f;
                }
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ABandit_WalksRoundATable_ToThePlayer()
        {
            BanditAI bandit = Build();
            Put(Table, 6f, 1f);
            bandit.Alert();
            var trail = new List<string>();
            yield return Until(bandit.transform, () => _manor.Player.transform.position, _configs.Bandit.PreferredDistance + 0.5f, 10f, trail);
            Assert.LessOrEqual(Flat(bandit.transform.position, _manor.Player.transform.position), _configs.Bandit.PreferredDistance + 0.5f,
                $"it never got to the player: {string.Join(", ", trail)}");
        }

        [UnityTest]
        public IEnumerator ABandit_FindsTheWayOut_BetweenThreeTables()
        {
            BanditAI bandit = Build();
            // A table before it and one on either side, open only behind it.
            Put(Table, 5f, 1f);
            Put(new Vector3(-2.2f, 0f, -22.5f), 0.8f, 4f);
            Put(new Vector3(2.2f, 0f, -22.5f), 0.8f, 4f);
            Set(bandit, new Vector3(0.3f, 0f, -21.5f));
            bandit.Alert();
            var trail = new List<string>();
            yield return Until(bandit.transform, () => _manor.Player.transform.position, _configs.Bandit.PreferredDistance + 0.5f, 12f, trail);
            Assert.LessOrEqual(Flat(bandit.transform.position, _manor.Player.transform.position), _configs.Bandit.PreferredDistance + 0.5f,
                $"it never got out: {string.Join(", ", trail)}");
        }

        [UnityTest]
        public IEnumerator ABandit_StrikesThePlayer_WhoHidesBehindATable()
        {
            _configs.Bandit.AttackCooldown = new Vector2(0.2f, 0.4f);
            _configs.Manor.PlayerSpawn = Table + new Vector3(0f, 0f, 1.2f);
            BanditAI bandit = Build();
            Put(Table, 6f, 1.6f);
            float before = _manor.Player.Health.Current;
            bandit.Alert();
            float start = Time.time;
            while (_manor.Player.Health.Current >= before && Time.time - start < 14f) yield return null;
            Assert.Less(_manor.Player.Health.Current, before, $"the player was never struck; the bandit is at {bandit.transform.position} in state {bandit.CurrentState}");
        }

        [UnityTest]
        public IEnumerator ABandit_WalksRoundATable_ToItsPost()
        {
            _configs.Bandit.LoseInterestTime = 0.2f;
            _configs.Manor.PlayerSpawn = AnotherRoom;
            BanditAI bandit = Build();
            Put(Table, 6f, 1f);
            Set(bandit, Above);
            bandit.Alert();
            var trail = new List<string>();
            yield return Until(bandit.transform, () => Below, 0.6f, 16f, trail);
            Assert.LessOrEqual(Flat(bandit.transform.position, Below), 0.6f, $"it never got back to its post: {string.Join(", ", trail)}");
        }

        [UnityTest]
        public IEnumerator ABandit_ComesThroughALockedDoor_OnceItWasPicked()
        {
            _configs.Manor.PlayerSpawn = new Vector3(18f, 0f, -8f);   // in the library, and the bandit in the treasury behind its postern
            BanditAI bandit = Build();
            Set(bandit, new Vector3(18f, 0f, 5f));
            LockedDoor postern = Postern();
            Put(_configs.Manor.PortcullisDoor, _configs.Manor.PortcullisOpening + 0.4f, 0.4f);   // the other way in is shut as well
            yield return new WaitUntil(() => _manor.Navigator.Map != null && _manor.Navigator.Map.Ready);
            bandit.Alert();
            var trail = new List<string>();
            yield return Until(bandit.transform, () => _manor.Player.transform.position, _configs.Bandit.PreferredDistance + 0.5f, 5f, trail);
            Assert.Greater(bandit.transform.position.z, -2f, $"it came through a shut door: {string.Join(", ", trail)}");

            postern.Open(_manor.Player.transform.position);
            bandit.Alert();
            trail.Clear();
            yield return Until(bandit.transform, () => _manor.Player.transform.position, _configs.Bandit.PreferredDistance + 0.5f, 14f, trail);
            Assert.LessOrEqual(Flat(bandit.transform.position, _manor.Player.transform.position), _configs.Bandit.PreferredDistance + 0.5f,
                $"it never came through the open door: {string.Join(", ", trail)}");
        }

        [UnityTest]
        public IEnumerator TheWolf_RunsRoundATable_ToBite()
        {
            _configs.Bandit.MoveSpeed = 0f;
            _configs.Bandit.CircleSpeed = 0f;
            BanditAI bandit = Build();
            Put(Table, 6f, 1f);
            bandit.Alert();
            WolfCompanion wolf = WolfCompanion.Summon(_manor.Player, _ranger);
            float start = Time.time;
            while (wolf.Bites == 0 && Time.time - start < 8f) yield return null;
            Assert.Greater(wolf.Bites, 0, $"the wolf stands at {wolf.transform.position}, the bandit at {bandit.transform.position}");
        }

        [UnityTest]
        public IEnumerator ABanditThatCircles_TurnsBack_WhereSomethingStands()
        {
            _configs.Bandit.CircleFlipInterval = new Vector2(1000f, 1000f);   // of itself it never turns
            _configs.Manor.PlayerSpawn = Table;
            BanditAI bandit = Build();
            // Benches from the player outwards, one on either side of it: it can go to and fro between them and no further.
            Put(Table + new Vector3(2.6f, 0f, -1.5f), 3.2f, 0.5f, 30f);
            Put(Table + new Vector3(-2.6f, 0f, -1.5f), 3.2f, 0.5f, -30f);
            Set(bandit, Table + new Vector3(0f, 0f, -3f));
            bandit.Alert();
            yield return new WaitForSeconds(2f);
            int still = 0, looks = 0;
            float furthest = 0f;
            for (int i = 0; i < 24; i++)
            {
                Vector3 before = bandit.transform.position;
                yield return new WaitForSeconds(0.25f);
                looks++;
                if (Flat(before, bandit.transform.position) < 0.08f) still++;
                furthest = Mathf.Max(furthest, Flat(bandit.transform.position, _manor.Player.transform.position));
            }
            Assert.Less(still, looks / 3, "how often it ran on the spot against a bench");
            Assert.Less(furthest, 7f, "and it stays with the player");
        }
    }
}
