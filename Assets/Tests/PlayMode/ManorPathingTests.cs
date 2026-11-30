using System.Collections;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Game;
using Gravelight.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// Builds the greybox manor with one bandit in the Gatehouse and checks the manor rules
    /// together with physics: walls block sight, and an alerted bandit paths through the
    /// doorway into the player's room instead of walking into the wall.
    /// </summary>
    public class ManorPathingTests
    {
        private static readonly Vector3 GatehouseBandit = new Vector3(5f, 0f, -34f);
        private static readonly Vector3 HallBehindWall = new Vector3(0f, 0f, -26f);
        private static readonly Vector3 HallFarSide = new Vector3(0f, 0f, -15f);
        private const float ChaseTimeout = 15f;

        private ArenaRefs _manor;
        private ArenaConfigs _configs;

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
            _configs.Fighter.MaxHealth = 100000f;                      // survive the whole test
            _configs.Bandit.AttackCooldown = new Vector2(100f, 100f);  // never attack
            _configs.Bandit.LoseInterestTime = 0f;                     // keep chasing
            _configs.Manor.Bandits = new[] { GatehouseBandit };
            _configs.Manor.PlayerSpawn = HallBehindWall;
        }

        [TearDown]
        public void TearDown()
        {
            if (_manor?.Root != null) Object.Destroy(_manor.Root);
            Object.Destroy(_configs.Fighter);
            Object.Destroy(_configs.Longsword);
            Object.Destroy(_configs.Bandit);
            Object.Destroy(_configs.Overwhelmed);
            Object.Destroy(_configs.Arena);
            Object.Destroy(_configs.Hud);
            Object.Destroy(_configs.Manor);
        }

        private void Build()
        {
            _manor = ManorBuilder.Build(_configs, default);
            _manor.Player.SetInput(new ScriptedFighterInput());
        }

        [UnityTest]
        public IEnumerator BanditBehindWall_InDetectionRange_DoesNotNotice()
        {
            Build();
            BanditAI bandit = _manor.Bandits[0];
            Assert.Less(Vector3.Distance(bandit.transform.position, _manor.Player.transform.position), _configs.Bandit.DetectionRadius);

            yield return new WaitForSeconds(1.5f);

            Assert.IsFalse(bandit.IsAware, "the Gatehouse wall should hide the player");
            Assert.AreEqual(0, _manor.Player.EngagedCount);
        }

        [UnityTest]
        public IEnumerator AlertedBandit_PathsThroughDoor_IntoPlayersRoom()
        {
            _configs.Manor.PlayerSpawn = HallFarSide;
            Build();
            BanditAI bandit = _manor.Bandits[0];
            ManorNavigator nav = _manor.Navigator;
            Assert.AreEqual("Gatehouse", nav.RoomName(bandit.transform.position));

            bandit.Alert();
            float start = Time.time;
            float nextSample = 0f;
            var trail = new System.Text.StringBuilder();
            while (nav.RoomName(bandit.transform.position) != "Great Hall" && Time.time - start < ChaseTimeout)
            {
                if (Time.time - start >= nextSample)
                {
                    Vector3 way = nav.Steer(bandit.transform.position, _manor.Player.transform.position, out bool same);
                    trail.Append($" | t={Time.time - start:0.0} pos={bandit.transform.position} state={bandit.CurrentState} way={way} same={same}");
                    nextSample += 1f;
                }
                yield return null;
            }

            Assert.AreEqual("Great Hall", nav.RoomName(bandit.transform.position),
                $"bandit stuck at {bandit.transform.position} in state {bandit.CurrentState}{trail}");
        }
    }
}
