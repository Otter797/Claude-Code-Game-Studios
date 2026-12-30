using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Game;
using Gravelight.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The player's hands on the game's own weapons (2026-12-29): each weapon has arms to hold it; where a hand is said to be there is
    /// a handle, as thick as the fingers are closed; and a string that is drawn comes back as far as the hand that draws it.
    /// </summary>
    public sealed class WeaponHandsTests
    {
        private const string Config = "Assets/Gravelight/Config/";
        // How far from the middle of a handle a hand may be closed, and how much thicker or thinner the handle may be, metres.
        private const float OffTheMiddle = 0.005f, Thicker = 0.004f;
        // What is further from the hand than this is not what it holds, metres.
        private const float InAFist = 0.045f;
        private const int Sectors = 12;
        // Half the thickness of what is no handle but a string, metres.
        private const float AString = 0.006f;

        private static readonly string[] Weapons =
        {
            "Fighter longsword", "Fighter greatsword", "Fighter mace", "Fighter axe_shield", "Ranger longbow", "Ranger crossbow", "Ranger hunting_knives", "Ranger spear",
            "Rogue daggers", "Rogue short_sword", "Rogue throwing_knives", "Rogue hand_crossbow", "Wizard staff", "Wizard wand", "Wizard ritual_dagger", "Wizard spell_orb",
        };
        private static readonly string[] Strung = { "Ranger longbow", "Ranger crossbow", "Rogue hand_crossbow" };

        private GameObject _view;
        private ClassConfig _armed;
        private Bounds _outline;

        [TearDown]
        public void TearDown()
        {
            if (_view != null)
            {
                foreach (Flipbook picture in _view.GetComponentsInChildren<Flipbook>()) Object.DestroyImmediate(picture.GetComponent<MeshFilter>().sharedMesh);
                Object.DestroyImmediate(_view);
            }
            if (_armed != null && !AssetDatabase.Contains(_armed)) Object.DestroyImmediate(_armed);   // with its own first weapon it is the class itself
        }

        [TestCaseSource(nameof(Weapons))]
        public void AWeapon_IsHeld_ByTheArmsOfItsClass(string weapon)
        {
            Take(weapon);

            Assert.IsNotNull(_armed.HeldModel, "it is shown by a model");
            Assert.IsNotNull(_armed.Arms, "there are arms");
            ArmRig[] arms = _armed.Arms.GetComponentsInChildren<ArmRig>(true);
            Assert.AreEqual(1, arms.Count(a => !a.Left), "right arms");
            Assert.AreEqual(1, arms.Count(a => a.Left), "left arms");
            Assert.IsTrue(_armed.Held.Hands.Right.Holds, "the right hand is on it");
            Assert.AreNotEqual(Vector3.zero, _armed.Held.Hands.Rest, "it has a place before the eyes");
            foreach (SkinnedMeshRenderer skin in _armed.Arms.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Assert.Greater(skin.sharedMesh.vertexCount, 0, "points of an arm's skin");
        }

        [TestCaseSource(nameof(Weapons))]
        public void WhereAHandIs_ThereIsAHandle_AsThickAsTheFingersAreClosed(string weapon)
        {
            Take(weapon);
            HandHold hands = _armed.Held.Hands;

            foreach ((string which, HandAt hand) in new[] { ("right", hands.Right), ("left", hands.Left) })
            {
                if (!hand.Holds || hand.Hovers > 0f) continue;
                Vector3 along = (hand.Along == Vector3.zero ? Vector3.up : hand.Along).normalized;
                Section(hand.At, along, out Vector3 middle, out float thick, out int sides);
                if (hand.Thick < AString)
                {
                    Assert.Greater(_outline.size.magnitude, 0f, $"there is a string in the {which} hand");
                    Assert.Less(_outline.center.magnitude, OffTheMiddle, $"metres from the middle of the {which} hand to the string");
                    continue;
                }
                if (weapon == "Ranger crossbow" && which == "left")
                {
                    // It bears the stock from below, for a bolt and a string pass over the top.
                    Assert.AreEqual(-hand.Thick, _outline.min.y, Thicker, "metres from the middle of the left hand down to its palm, and to the underside of the stock");
                    Assert.Less(_outline.max.x, hand.Thick + Thicker, "half the width of the stock, metres");
                    continue;
                }
                Assert.GreaterOrEqual(sides, Sectors * 2 / 3, $"of {Sectors} sides of the {which} hand on which there is something to hold: it is cut from {_outline.min:F3} to {_outline.max:F3}, thick {thick:F4}");
                Assert.Less(middle.magnitude, OffTheMiddle, $"metres from the middle of the {which} hand to the middle of what it holds");
                Assert.AreEqual(thick, hand.Thick, Thicker, $"half the thickness that the {which} hand is closed to, metres");
            }
        }

        [TestCaseSource(nameof(Strung))]
        public void AStringThatIsDrawn_ComesBackAsFarAsTheHandThatDrawsIt(string weapon)
        {
            Take(weapon);
            HandHold hands = _armed.Held.Hands;
            var moved = new List<(float off, Vector3 by)>();
            foreach (SkinnedMeshRenderer skin in _view.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Mesh mesh = skin.sharedMesh;
                int shape = mesh.GetBlendShapeIndex(WeaponView.DrawnShape);
                if (shape < 0) continue;
                Vector3[] at = mesh.vertices, by = new Vector3[at.Length];
                mesh.GetBlendShapeFrameVertices(shape, 0, by, null, null);
                Matrix4x4 toView = _view.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                for (int i = 0; i < at.Length; i++)
                    if (toView.MultiplyVector(by[i]).magnitude > 0.01f) moved.Add((Vector3.Distance(toView.MultiplyPoint3x4(at[i]), hands.String), toView.MultiplyVector(by[i])));   // the lock stays
            }

            Assert.IsNotEmpty(moved, "it has a string that can be drawn");
            (float off, Vector3 most) = moved.OrderBy(m => m.off).First();
            Assert.Less(off, 0.055f, "metres from where the string is said to be to the nearest point of it");
            Assert.Less(Vector3.Distance(most, hands.Pull), 0.02f, $"metres between how far it is drawn, {most:F3}, and how far the hand goes, {hands.Pull:F3}");
        }

        private void Take(string weapon)
        {
            string[] it = weapon.Split(' ');
            var cls = AssetDatabase.LoadAssetAtPath<ClassConfig>($"{Config}{it[0]}Class.asset");
            _armed = cls.WithWeapon(it[1]);
            Assert.AreEqual(it[1], _armed.WeaponItemId, "the class has this weapon");
            _view = new GameObject("View");
            HeldModel.Show(_armed, _view.transform);
        }

        // What is cut by a plane through "at" across "along", as far as a fist goes round: its middle from "at", its mean half thickness, and on how many sides it is.
        private void Section(Vector3 at, Vector3 along, out Vector3 middle, out float thick, out int sides)
        {
            Vector3 right = Vector3.ProjectOnPlane(Mathf.Abs(along.x) < 0.7f ? Vector3.right : Vector3.forward, along).normalized, up = Vector3.Cross(along, right);
            var far = new float[Sectors];
            Vector2 from = Vector2.one * float.MaxValue, to = -from;
            void Seen(Vector3 p)
            {
                Vector2 q = new Vector2(Vector3.Dot(p - at, right), Vector3.Dot(p - at, up));
                if (q.magnitude < 0.12f) (from, to) = (Vector2.Min(from, q), Vector2.Max(to, q));
                if (q.magnitude > InAFist) return;
                int sector = Mathf.Min(Sectors - 1, Mathf.FloorToInt((Mathf.Atan2(q.y, q.x) / (2f * Mathf.PI) + 0.5f) * Sectors));
                far[sector] = Mathf.Max(far[sector], q.magnitude);
            }
            foreach (Renderer r in _view.GetComponentsInChildren<Renderer>())
            {
                if (r.GetComponent<Flipbook>() != null) continue;
                Mesh mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
                if (mesh == null) continue;
                Matrix4x4 toView = _view.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
                Vector3[] points = mesh.vertices.Select(p => toView.MultiplyPoint3x4(p)).ToArray();
                int[] corners = mesh.triangles;
                for (int i = 0; i < corners.Length; i += 3)
                {
                    var cut = new List<Vector3>(3);
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 a = points[corners[i + k]], b = points[corners[i + (k + 1) % 3]];
                        float ha = Vector3.Dot(a - at, along), hb = Vector3.Dot(b - at, along);
                        if (ha < 0f != hb < 0f) cut.Add(Vector3.Lerp(a, b, ha / (ha - hb)));
                    }
                    for (int k = 0; cut.Count == 2 && k <= 8; k++) Seen(Vector3.Lerp(cut[0], cut[1], k / 8f));
                }
            }
            _outline.SetMinMax(from, to);
            Vector2 sum = Vector2.zero;
            sides = far.Count(d => d > 0f);
            for (int s = 0; s < Sectors; s++)
            {
                float angle = ((s + 0.5f) / Sectors - 0.5f) * 2f * Mathf.PI;
                sum += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far[s];
            }
            // Of a round bar that is off by d, the sides sum up to d times half their number.
            sum *= 2f / Sectors;
            middle = right * sum.x + up * sum.y;
            thick = sides > 0 ? far.Where(d => d > 0f).Average() : 0f;
        }
    }
}
