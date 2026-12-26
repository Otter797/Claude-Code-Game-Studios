using Gravelight.Loot;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>How the warded vault's double door opens.</summary>
    public class VaultDoorTests
    {
        private Transform _visual;

        [TearDown]
        public void TearDown()
        {
            if (_visual != null) Object.DestroyImmediate(_visual.gameObject);
        }

        // A leaf hinged at "hingeX", its panel reaching one metre towards the middle of the doorway.
        private Transform Leaf(string name, float hingeX)
        {
            var hinge = new GameObject(name).transform;
            hinge.SetParent(_visual, false);
            hinge.localPosition = new Vector3(hingeX, 0f, 0f);
            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            panel.transform.SetParent(hinge, false);
            panel.transform.localPosition = new Vector3(-Mathf.Sign(hingeX) * 0.5f, 1f, 0f);
            panel.transform.localScale = new Vector3(1f, 2f, 0.1f);
            return hinge;
        }

        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(200f)]
        public void BothLeaves_SwingOutInFrontOfTheDoor_WhicheverWayItFaces(float yaw)
        {
            _visual = new GameObject("Visual").transform;
            _visual.SetPositionAndRotation(new Vector3(4f, 0f, -3f), Quaternion.Euler(0f, yaw, 0f));
            Transform left = Leaf("door_left", -1f), right = Leaf("door_right", 1f);

            Assert.IsTrue(LootInteractable.SwingLeaves(_visual));

            foreach (Transform leaf in new[] { left, right })
            {
                Vector3 panel = leaf.Find("Panel").GetComponent<Renderer>().bounds.center;
                Assert.Greater(Vector3.Dot(panel - _visual.position, _visual.forward), 0.4f, leaf.name + " opened into the room, not back through the wall");
                Assert.AreEqual(100f, Mathf.Abs(Mathf.DeltaAngle(0f, leaf.localEulerAngles.y)), 0.01f, leaf.name + " turned 100 degrees on its hinge");
            }
            Assert.Less(Mathf.DeltaAngle(0f, left.localEulerAngles.y) * Mathf.DeltaAngle(0f, right.localEulerAngles.y), 0f, "the leaves open opposite ways");
        }

        [Test]
        public void ADoorWithoutLeaves_DoesNotMove()
        {
            _visual = new GameObject("Visual").transform;
            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.transform.SetParent(_visual, false);
            Assert.IsFalse(LootInteractable.SwingLeaves(_visual));
            Assert.AreEqual(Quaternion.identity, slab.transform.localRotation);
        }

        [Test]
        public void TheDarkBehindALeaf_IsNotALeaf()
        {
            _visual = new GameObject("Visual").transform;
            Leaf("door_left", -1f);
            Leaf("door_right", 1f);
            var dark = new GameObject("door_left_dark").transform;
            dark.SetParent(_visual, false);
            int leaves = 0;
            foreach (Transform leaf in LootInteractable.Leaves(_visual))
            {
                leaves++;
                Assert.AreNotSame(dark, leaf);
            }
            Assert.AreEqual(2, leaves);
        }
    }
}
