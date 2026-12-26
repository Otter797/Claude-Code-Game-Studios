using System.Collections;
using Gravelight.Config;
using Gravelight.Loot;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>The ritual skulls' shrine stands on steps as deep as a stair: who walks up to it climbs them, and does not wade through the stone.</summary>
    public class ShrineStepsTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown() => Object.Destroy(_root);

        [UnityTest]
        public IEnumerator WhoWalksUpToTheShrine_ClimbsItsSteps_AndIsStoppedByItsTable()
        {
#if UNITY_EDITOR
            var game = UnityEditor.AssetDatabase.LoadAssetAtPath<LootConfig>("Assets/Gravelight/Config/LootConfig.asset");
#else
            LootConfig game = null;
#endif
            Assume.That(game != null && game.ShrineTableModel != null, "the game has the shrine");
            _root = new GameObject("Shrine");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(_root.transform, false);
            floor.transform.localPosition = Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(12f, 1f, 12f);
            LootBuilder.Build(_root.transform, new[] { new LootSpot(LootKind.RitualSkulls, "Ritual skulls", Vector3.zero, 0f) }, game, null, Vector3.zero, 4f, true);
            var walker = new GameObject("Walker");
            walker.transform.SetParent(_root.transform, false);
            walker.transform.position = new Vector3(0f, 0.05f, 2.4f);
            var body = walker.AddComponent<CharacterController>();   // as the player's and every enemy's: see ArenaBuilder
            body.height = 1.8f;
            body.radius = 0.35f;
            body.center = Vector3.up * 0.9f;
            body.stepOffset = 0.3f;
            yield return new WaitForFixedUpdate();

            const float Frame = 1f / 60f;   // the same walk however fast the machine is
            for (float walked = 0f; walked < 2f; walked += Frame)
            {
                body.Move((Vector3.back * 2.5f + Vector3.down * 4f) * Frame);
                yield return null;
            }

            Assert.That(walker.transform.position.y, Is.InRange(0.22f, 0.45f), "how high the walker stands, metres");
            Assert.That(walker.transform.position.z, Is.InRange(0.6f, 1.1f), "how far from the middle of the table the walker was stopped, metres");
        }
    }
}
