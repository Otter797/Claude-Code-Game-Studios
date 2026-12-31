using System.Collections.Generic;
using Gravelight.Loot;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The front of a thing as a hand feels it: how far out it reaches, what one touches there, and where a fingertip comes to lie.</summary>
    public class TouchFieldTests
    {
        // How exactly heights and places are to be told, metres.
        private const float Exact = 0.0005f, OnACell = 0.008f, AtAnEdge = 0.002f;
        // A board: how far out its front is, and that of the knob on it; and how thick a fingertip is, metres.
        private const float Board = 0.06f, Knob = 0.1f, Finger = 0.008f;

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made) Object.DestroyImmediate(made);
            _made.Clear();
        }

        // A box that reaches from one corner to the other.
        private MeshFilter Box(Vector3 from, Vector3 to, Transform under = null)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(box);
            box.transform.SetParent(under, false);
            box.transform.localPosition = (from + to) * 0.5f;
            box.transform.localScale = to - from;
            return box.GetComponent<MeshFilter>();
        }

        [TestCase(0f)]
        [TestCase(110f)]
        public void OneTouchesWhatIsInFront_HoweverTheThingStands(float yaw)
        {
            var stands = new GameObject("Stands").transform;
            _made.Insert(0, stands.gameObject);
            stands.SetPositionAndRotation(new Vector3(3f, 0.2f, -2f), Quaternion.Euler(0f, yaw, 0f));
            MeshFilter board = Box(new Vector3(-0.2f, 0.7f, 0.04f), new Vector3(0.2f, 1.3f, Board), stands), knob = Box(new Vector3(0.08f, 1.08f, 0.05f), new Vector3(0.12f, 1.12f, Knob), stands);
            TouchField front = TouchField.Measure(new Pose(stands.position, stands.rotation), new[] { board, knob }, new Rect(-0.3f, 0.6f, 0.6f, 0.8f));

            Assert.AreEqual(Board, front.Out(new Vector2(-0.1f, 1f)), Exact, "the board");
            Assert.AreEqual(0, front.Whose(new Vector2(-0.1f, 1f)));
            Assert.AreEqual(Knob, front.Out(new Vector2(0.1f, 1.1f)), Exact, "the knob on it");
            Assert.AreEqual(1, front.Whose(new Vector2(0.1f, 1.1f)));
            Assert.AreEqual(-1, front.Whose(new Vector2(-0.25f, 1f)), "beside it is nothing of it");
            Assert.Less(front.Out(new Vector2(-0.25f, 1f)), Board - 0.004f, "but the wall behind it");
            Vector3 place = new Vector3(0.1f, 1.1f, Knob);
            Assert.Less(Vector3.Distance(stands.TransformPoint(place), front.World(place)), 1e-4f, "its places are told as the thing stands");
            Assert.Less(Vector3.Distance(place, front.Here(front.World(place))), 1e-4f, "there and back");
        }

        [Test]
        public void AFingertip_LiesAgainstTheEdgeOfAStep_AndNotInIt()
        {
            const float Step = 0.01f, Beside = 0.004f;
            MeshFilter low = Box(new Vector3(-0.2f, 0f, 0f), new Vector3(0.2f, 0.4f, Board)), high = Box(new Vector3(0f, 0f, 0f), new Vector3(0.2f, 0.4f, Board + Step));
            TouchField front = TouchField.Measure(Pose.identity, new[] { low, high }, new Rect(-0.2f, 0f, 0.4f, 0.4f));
            Assert.AreEqual(Board + Finger, front.Rests(new Vector2(-0.05f, 0.2f), Finger), Exact, "on the low part");
            Assert.AreEqual(Board + Step + Finger, front.Rests(new Vector2(0.05f, 0.2f), Finger), Exact, "on the high part");
            Assert.AreEqual(Board + Step + Mathf.Sqrt(Finger * Finger - Beside * Beside), front.Rests(new Vector2(-Beside, 0.2f), Finger), AtAnEdge, "beside the step");
        }

        [Test]
        public void TheHandGoesNoFurtherThanWhatIsFelt()
        {
            const float Deeper = 0.02f, Inside = 0.014f;
            MeshFilter left = Box(new Vector3(-0.3f, 0f, 0f), new Vector3(-0.1f, 0.4f, Board)), right = Box(new Vector3(0.1f, 0f, 0f), new Vector3(0.3f, 0.4f, Board)), back = Box(new Vector3(-0.3f, 0f, -0.3f), new Vector3(0.3f, 0.4f, -0.25f));
            TouchField front = TouchField.Measure(Pose.identity, new[] { left, right, back }, new Rect(-0.35f, -0.05f, 0.7f, 0.5f));
            Assert.AreEqual(-0.25f, front.Out(new Vector2(0f, 0.2f)), Exact, "between the two one sees far back");
            front.Keep((whose, _) => whose != 2, Deeper, Inside);

            var on = new Vector2(-0.2f, 0.2f);
            Assert.AreEqual(on, front.Nearest(on), "on it the hand is where it is wanted");
            Assert.Less(Vector2.Distance(new Vector2(-0.1f - Inside, 0.2f), front.Nearest(new Vector2(-0.02f, 0.2f))), OnACell, "short of the middle it stays on the left one, off its rim");
            Assert.Less(Vector2.Distance(new Vector2(0.1f + Inside, 0.2f), front.Nearest(new Vector2(0.02f, 0.2f))), OnACell, "past the middle it is on the right one");
            Assert.Less(Vector2.Distance(new Vector2(0.3f - Inside, 0.4f - Inside), front.Nearest(new Vector2(0.34f, 0.44f))), OnACell, "beyond a corner it is in that corner");
            Assert.AreEqual(-1, front.Whose(new Vector2(0f, 0.2f)), "what is far back is not felt");
            Assert.AreEqual(Board - Deeper, front.Out(new Vector2(0f, 0.2f)), Exact, "and fingers do not fall into the gap");
        }
    }
}
