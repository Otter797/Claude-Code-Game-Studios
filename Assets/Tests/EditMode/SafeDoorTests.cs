using Gravelight.Loot;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>An opened safe swings only its door, outward about its hinge (playtest 2026-12-04).</summary>
    public sealed class SafeDoorTests
    {
        private GameObject _visual;
        private Transform _body, _door;

        // A safe built like the "Old iron safe" model: a body, and a Door holding a Hinge at its left edge.
        // The door's own pivot is the safe's middle, as in the model, so a plain rotate would be wrong.
        [SetUp]
        public void SetUp()
        {
            _visual = new GameObject("Visual");
            _body = Box("Carcass", _visual.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 1.1f, 0.7f));
            _door = new GameObject("Door").transform;
            _door.SetParent(_visual.transform, false);
            Box("DoorPanel", _door, new Vector3(0f, 0.55f, 0.37f), new Vector3(0.8f, 1f, 0.05f));
            Box("Hinge", _door, new Vector3(-0.42f, 0.55f, 0.37f), new Vector3(0.04f, 0.9f, 0.04f));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_visual);

        private static Transform Box(string name, Transform parent, Vector3 at, Vector3 size)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            return go.transform;
        }

        private static Vector3 PanelCentre(Transform door) => door.Find("DoorPanel").GetComponent<Renderer>().bounds.center;

        [Test]
        public void SwingSafeDoor_LeavesTheBodyWhereItWas()
        {
            Vector3 bodyAt = _body.position;
            Quaternion bodyTurn = _body.rotation;

            LootInteractable.SwingSafeDoor(_visual.transform);

            Assert.That((_body.position - bodyAt).magnitude, Is.LessThan(0.0001f));
            Assert.That(Quaternion.Angle(bodyTurn, _body.rotation), Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(Quaternion.identity, _visual.transform.rotation), Is.LessThan(0.01f));
        }

        [Test]
        public void SwingSafeDoor_OpensTheDoorOutwardAboutItsHinge()
        {
            Vector3 hingeBefore = _door.Find("Hinge").GetComponent<Renderer>().bounds.center;
            float outBefore = new Vector2(PanelCentre(_door).x, PanelCentre(_door).z).magnitude;

            LootInteractable.SwingSafeDoor(_visual.transform);

            Vector3 hingeAfter = _door.Find("Hinge").GetComponent<Renderer>().bounds.center;
            Assert.That((hingeAfter - hingeBefore).magnitude, Is.LessThan(0.001f), "the hinge stays where it is");
            Assert.That(Quaternion.Angle(Quaternion.identity, _door.localRotation), Is.EqualTo(100f).Within(0.5f));
            float outAfter = new Vector2(PanelCentre(_door).x, PanelCentre(_door).z).magnitude;
            Assert.That(outAfter, Is.GreaterThan(outBefore), "the door swings away from the safe, not into it");
        }

        [Test]
        public void SwingSafeDoor_OnTheRealSafeModel_OpensItsDoor()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gravelight/Models/OldIronSafe/OldIronSafe.gltf");
            if (prefab == null) Assert.Ignore("the safe model is not in this checkout");
            var visual = new GameObject("RealSafe");
            try
            {
                Gravelight.Game.ModelFit.Place(prefab, visual.transform, Gravelight.Game.ModelFit.Measure.Height, 1.1f, 0f);
                Transform door = null;
                foreach (Transform t in visual.GetComponentsInChildren<Transform>()) if (t.name == "Door") door = t;
                Assert.IsNotNull(door, "the model has a Door part");
                Quaternion before = door.rotation;

                LootInteractable.SwingSafeDoor(visual.transform);

                Assert.That(Quaternion.Angle(before, door.rotation), Is.EqualTo(100f).Within(0.5f));
            }
            finally { Object.DestroyImmediate(visual); }
        }

        [Test]
        public void SwingSafeDoor_WithoutADoorPart_MovesNothing()
        {
            Object.DestroyImmediate(_door.gameObject);

            LootInteractable.SwingSafeDoor(_visual.transform);

            Assert.That(Quaternion.Angle(Quaternion.identity, _visual.transform.rotation), Is.LessThan(0.01f));
        }
    }
}
