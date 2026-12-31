using System.Collections;
using System.Linq;
using Gravelight.Config;
using Gravelight.Enemies;
using Gravelight.Player;
using Gravelight.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gravelight.Tests.PlayMode
{
    /// <summary>
    /// The figures behind the menus have the player's own weapon in their hands as one holds it, whichever it is: closed on its handle,
    /// a bow by its wood and not by its string, one of a pair in each hand, an orb over an open palm. Until 2026-12-31 every weapon was
    /// put where the figure's own had been, and most of them went past the fist or through the back of it.
    /// </summary>
    public sealed class MenuFigureTests
    {
        private static readonly string[] Weapons =
        {
            "Fighter longsword", "Fighter greatsword", "Fighter mace", "Fighter axe_shield", "Ranger longbow", "Ranger crossbow", "Ranger hunting_knives", "Ranger spear",
            "Rogue daggers", "Rogue short_sword", "Rogue throwing_knives", "Rogue hand_crossbow", "Wizard staff", "Wizard wand", "Wizard ritual_dagger", "Wizard spell_orb",
        };
        // From the surface of a handle to the bones of the fingers that lie on it, metres.
        private const float OnTheHandle = 0.03f;

        private GameObject _eyes;
        private HubStage _stage;
        private ClassConfig _armed;

        [TearDown]
        public void TearDown()
        {
            if (_stage != null) Object.Destroy(_stage.gameObject);
            Object.Destroy(_eyes);
            if (_armed != null && !AssetDatabase.Contains(_armed)) Object.Destroy(_armed);   // with its own first weapon it is the class itself
        }

        [UnityTest]
        public IEnumerator TheFigure_HoldsWhateverThePlayerBrings_AsOneHoldsIt([ValueSource(nameof(Weapons))] string weapon)
        {
            string[] it = weapon.Split(' ');
            var cls = AssetDatabase.LoadAssetAtPath<ClassConfig>($"Assets/Gravelight/Config/{it[0]}Class.asset");
            Assume.That(cls.Figure != null && cls.Figure.Model != null && !EnemyModel.MissingMesh(cls.Figure.Model), "the figure's files are not in this copy of the project");
            _eyes = new GameObject("Eyes", typeof(Camera));
            _stage = HubStage.Create(null, _eyes.GetComponent<Camera>(), new MapEntry("Here", "Here", "", Vector3.zero, Vector3.forward));
            _stage.Frame(960f, true, atOnce: true);
            // First with another weapon: what they had before must be gone from their hands.
            _stage.Show(cls);
            yield return null;
            _armed = cls.WithWeapon(it[1]);
            _stage.Show(_armed);
            yield return null;
            yield return null;

            BodyHands body = _stage.GetComponentsInChildren<BodyHands>().Single();
            HandHold hold = _armed.Held.Hands;
            if (it[1] == cls.FigureWeapon)
            {
                Assert.IsNull(_stage.Held, "their own, of which EnemyGripTests tells");
                yield break;
            }
            Assert.AreEqual(it[1] == "longbow", hold.Bearing.Equals(hold.Left), "only a bow is held by the left hand, for the right one is on its string");
            Assert.IsNotNull(_stage.Held);
            Assert.AreEqual(1, body.Right.Bone.GetComponentsInChildren<Transform>().Count(t => t.name == _stage.Held.name), "things in the right hand");
            Look("right", body.Right, _stage.Held.transform, hold.Bearing);
            Assert.AreEqual(_armed.Visual.Twin, _stage.HeldBeside != null, "a second one in the other hand");
            if (_stage.HeldBeside != null) Look("left", body.Left, _stage.HeldBeside.transform, hold.Bearing);
            Transform shield = body.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Shield");
            if (shield != null) Assert.AreEqual(_armed.Visual.Shield, shield.gameObject.activeInHierarchy, "a shield only with the axe");
        }

        private static void Look(string which, BodyHands.Hand hand, Transform held, HandAt at)
        {
            Assert.AreSame(hand.Bone, held.parent, $"it moves with the {which} hand");
            Vector3 middle = held.TransformPoint(at.At);
            if (at.Hovers > 0f)
            {
                Assert.Less(Vector3.Angle(-hand.Back, Vector3.up), 5f, "degrees from up to where the open palm faces");
                Assert.Less(Vector3.Distance(middle, hand.PalmAt + Vector3.up * at.Hovers), 0.01f, "metres from the orb to its place over the palm");
                Bounds orb = held.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds).OrderBy(b => b.size.magnitude).First();
                foreach (BodyHands.Joint joint in hand.Joints)
                    Assert.Greater(Vector3.Distance(joint.Bone.position, orb.center), Mathf.Min(orb.extents.x, orb.extents.y, orb.extents.z), $"{joint.Bone.name} is not in the orb");
                return;
            }
            // Through the scale, for the ranger is mirrored.
            Vector3 along = held.TransformVector(at.Along == Vector3.zero ? Vector3.up : at.Along).normalized;
            for (int f = 1; f < BodyHands.Digits; f++)
                for (int j = 1; j < BodyHands.DigitJoints; j++)
                {
                    float off = Grasp.FromLine(hand.Joints[f * BodyHands.DigitJoints + j].Bone.position, middle, along) - at.Thick;
                    Assert.That(off, Is.InRange(0f, OnTheHandle), $"metres from joint {j} of finger {f} of the {which} hand to the surface of what it holds");
                }
            Vector3 fingers = Enumerable.Range(1, BodyHands.Digits - 1).Select(f => hand.Joints[f * BodyHands.DigitJoints + 1].Bone.position).Aggregate(Vector3.zero, (sum, p) => sum + p) / (BodyHands.Digits - 1);
            Assert.Less(Vector3.Distance(fingers, middle), 0.06f, $"metres from the fingers of the {which} hand to where one holds it");
            for (int j = 1; j < BodyHands.DigitJoints; j++)
                Assert.Greater(Grasp.FromLine(hand.Joints[j].Bone.position, middle, along), at.Thick, $"joint {j} of the thumb is not in what the {which} hand holds");
        }
    }
}
