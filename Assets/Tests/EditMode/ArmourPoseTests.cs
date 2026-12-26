using System.Text.RegularExpressions;
using Gravelight.EditorTools;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// How the suit of armour's arms are lowered: each plate turns whole about its shoulder. The suit
    /// here is a box one unit tall with small boxes for plates, placed by the same measures the tool uses.
    /// </summary>
    public class ArmourPoseTests
    {
        private const float Tolerance = 0.0002f;
        // The tool's measures on a suit one unit tall: the shoulder joint, and the arm standing 57 degrees out.
        private static readonly Vector2 Joint = new Vector2(0.117f, 0.757f);
        private const float ModelledOut = 57f, Lower = 39f, PauldronShare = 0.35f;
        private const int CubePoints = 24;

        private Mesh _suit, _posed;

        [TearDown]
        public void TearDown()
        {
            if (_suit != null) Object.DestroyImmediate(_suit);
            if (_posed != null) Object.DestroyImmediate(_posed);
        }

        private static Mesh Boxes(params (Vector3 centre, Vector3 size)[] boxes)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh unit = cube.GetComponent<MeshFilter>().sharedMesh;
            var parts = new CombineInstance[boxes.Length];
            for (int i = 0; i < boxes.Length; i++)
                parts[i] = new CombineInstance { mesh = unit, transform = Matrix4x4.TRS(boxes[i].centre, Quaternion.identity, boxes[i].size) };
            var mesh = new Mesh();
            mesh.CombineMeshes(parts, true, true);
            Object.DestroyImmediate(cube);
            return mesh;
        }

        // A point on the arm's line: "along" from the joint, with the arm standing "out" degrees from straight down, on side s.
        private static Vector3 OnArm(int s, float along, float out_) =>
            new Vector3(s * (Joint.x + along * Mathf.Sin(out_ * Mathf.Deg2Rad)), Joint.y - along * Mathf.Cos(out_ * Mathf.Deg2Rad), 0f);

        private static Vector3 Middle(Vector3[] points, int box)
        {
            Vector3 sum = Vector3.zero;
            for (int i = box * CubePoints; i < (box + 1) * CubePoints; i++) sum += points[i];
            return sum / CubePoints;
        }

        private static void AssertNear(Vector3 expected, Vector3 actual, string message) =>
            Assert.Less((expected - actual).magnitude, Tolerance, $"{message}: expected {expected:F4}, was {actual:F4}");

        [Test]
        public void ArmPlates_TurnAboutTheShoulder_AndTheRestStaysPut()
        {
            Vector3 plate = Vector3.one * 0.04f;
            _suit = Boxes(
                (new Vector3(0f, 0.5f, 0f), new Vector3(0.2f, 1f, 0.1f)),                    // 0 the body
                (OnArm(1, 0.2f, ModelledOut), plate),                                         // 1 an arm plate
                (OnArm(-1, 0.2f, ModelledOut), plate),                                        // 2 the other arm's
                (new Vector3(Joint.x, Joint.y + 0.02f, 0f), Vector3.one * 0.03f),             // 3 the shoulder plate
                (new Vector3(0.15f, 0.4f, 0f), plate));                                       // 4 a hip plate
            Vector3[] before = _suit.vertices;

            _posed = ArmourPose.Pose(_suit, Matrix4x4.identity);

            Assert.IsNotNull(_posed);
            Vector3[] after = _posed.vertices;
            Assert.AreEqual(before.Length, after.Length);
            CollectionAssert.AreEqual(_suit.triangles, _posed.triangles);
            AssertNear(OnArm(1, 0.2f, ModelledOut - Lower), Middle(after, 1), "the arm plate hangs 18 degrees out");
            AssertNear(OnArm(-1, 0.2f, ModelledOut - Lower), Middle(after, 2), "and so does the other arm's, mirrored");
            AssertNear(Middle(before, 0), Middle(after, 0), "the body does not move");
            AssertNear(Middle(before, 4), Middle(after, 4), "nor does a plate off the arm's line");
            // The shoulder plate sat 2 cm straight above the joint; it follows the arm by a share of its turn.
            float follow = Lower * PauldronShare * Mathf.Deg2Rad;
            AssertNear(new Vector3(Joint.x + 0.02f * Mathf.Sin(follow), Joint.y + 0.02f * Mathf.Cos(follow), 0f), Middle(after, 3), "the shoulder plate follows part of the way");
            // A plate turns whole: no point of it moves against another.
            for (int i = CubePoints; i < 2 * CubePoints; i++)
                Assert.AreEqual((before[i] - before[CubePoints]).magnitude, (after[i] - after[CubePoints]).magnitude, Tolerance, "the arm plate keeps its shape");
            Assert.Less(_posed.bounds.size.x, _suit.bounds.size.x - 0.15f, "the suit is narrower with its arms down");
        }

        [Test]
        public void Normals_TurnWithTheirPlate()
        {
            _suit = Boxes(
                (new Vector3(0f, 0.5f, 0f), new Vector3(0.2f, 1f, 0.1f)),
                (OnArm(1, 0.2f, ModelledOut), Vector3.one * 0.04f),
                (OnArm(-1, 0.2f, ModelledOut), Vector3.one * 0.04f));
            _posed = ArmourPose.Pose(_suit, Matrix4x4.identity);
            Vector3[] before = _suit.normals, after = _posed.normals;
            bool anyTurned = false;
            for (int i = CubePoints; i < 2 * CubePoints; i++)
            {
                Assert.AreEqual(1f, after[i].magnitude, 0.001f);
                // Faces that look along the turning axis keep looking that way; the others turn by the full 39 degrees.
                float turned = Vector3.Angle(before[i], after[i]);
                if (Mathf.Abs(before[i].z) > 0.9f) Assert.AreEqual(0f, turned, 0.05f);
                else { Assert.AreEqual(Lower, turned, 0.05f); anyTurned = true; }
            }
            Assert.IsTrue(anyTurned);
        }

        [Test]
        public void ASuitWithNoArmPlates_IsRefused()
        {
            _suit = Boxes((new Vector3(0f, 0.5f, 0f), new Vector3(0.2f, 1f, 0.1f)));
            LogAssert.Expect(LogType.Error, new Regex("no arm plates"));
            _posed = ArmourPose.Pose(_suit, Matrix4x4.identity);
            Assert.IsNull(_posed);
        }
    }
}
