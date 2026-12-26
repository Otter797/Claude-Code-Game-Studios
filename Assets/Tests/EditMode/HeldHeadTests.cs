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
    /// Where a spell leaves what the wizard holds (model audit, 2026-12-25): lightning began in the air beside the staff. Its
    /// head was looked for at the top of a box square to the eyes, and a staff is held leaning away from them. And how far the
    /// weapon reaches.
    /// </summary>
    public sealed class HeldHeadTests
    {
        private const string Config = "Assets/Gravelight/Config/";
        // The top share of a weapon's length that is its head, and how far from the middle of that a spell may leave it, metres.
        private const float HeadShare = 0.2f, Allowed = 0.06f;
        // As long as the staff, metres from the fist.
        private const float LastWeapon = 0.93f;

        private GameObject _eyes;

        [TearDown]
        public void TearDown()
        {
            if (_eyes == null) return;
            // A flipbook's mesh is its own, and nothing else frees it outside play.
            foreach (Flipbook picture in _eyes.GetComponentsInChildren<Flipbook>()) Object.DestroyImmediate(picture.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(_eyes);
        }

        [TestCase("StaffWeapon")]
        [TestCase("WandWeapon")]
        [TestCase("SpellOrbWeapon")]
        [TestCase("RitualDaggerWeapon")]
        public void TheHead_IsFoundWhereItIs_HoweverTheWeaponLeans(string weapon)
        {
            Transform holder = Hold(weapon);

            Assert.IsTrue(HeldModel.TryHead(_eyes.transform, out Transform on, out Vector3 head));

            Assert.AreSame(holder, on, "it goes with what is held");
            Assert.Less(Vector3.Distance(on.TransformPoint(head), Head(holder)), Allowed, "metres from the middle of its head");
        }

        // A weapon strikes as far as it is drawn (LongswordAttack). The orb hardly stands out of the fist: neither the light round
        // it nor the weapon held before it lengthens it.
        [Test]
        public void TheReach_IsTheWeaponsOwn_NotItsLightsNorTheLastWeapons()
        {
            Transform view = Hold("SpellOrbWeapon").parent;
            Assume.That(view.GetComponentsInChildren<Flipbook>(), Is.Not.Empty, "it glows");
            var blade = view.gameObject.AddComponent<LongswordAttack>();
            blade.Configure(null, null, view);
            blade.SetBladeLength(LastWeapon);

            blade.FitBladeToModel();

            Assert.AreEqual(LongswordAttack.HiltClearance + 0.1f, blade.BladeLength, 0.005f, "metres from the fist to its end: the least there is");
        }

        // The weapon at rest as the game holds it, before someone who looks aside and a little down.
        private Transform Hold(string weapon)
        {
            var wizard = AssetDatabase.LoadAssetAtPath<ClassConfig>(Config + "WizardClass.asset");
            var held = AssetDatabase.LoadAssetAtPath<WeaponConfig>(Config + "Weapons/" + weapon + ".asset");
            ClassConfig armed = wizard.WithWeapon(held.ItemId);
            Assume.That(armed.HeldModel != null, Is.True, "it is shown by a model");
            _eyes = new GameObject("Eyes");
            _eyes.transform.SetPositionAndRotation(new Vector3(3f, 1.6f, -2f), Quaternion.Euler(20f, 130f, 0f));
            Transform view = new GameObject("View").transform;
            view.SetParent(_eyes.transform, false);
            view.localPosition = LongswordAttack.RestPosition(armed.Held.Raise);
            view.localRotation = LongswordAttack.RestRotation;
            return HeldModel.Show(armed, view);
        }

        // The middle of the top of what is drawn under the holder, by its points.
        private static Vector3 Head(Transform holder)
        {
            var points = new List<Vector3>();
            foreach (MeshFilter f in holder.GetComponentsInChildren<MeshFilter>())
                if (f.GetComponent<Flipbook>() == null)
                    points.AddRange(f.sharedMesh.vertices.Select(p => holder.InverseTransformPoint(f.transform.TransformPoint(p))));
            float neck = Mathf.Lerp(points.Max(p => p.y), points.Min(p => p.y), HeadShare);
            List<Vector3> top = points.Where(p => p.y >= neck).ToList();
            var box = new Bounds(top[0], Vector3.zero);
            foreach (Vector3 p in top) box.Encapsulate(p);
            return holder.TransformPoint(box.center);
        }
    }
}
