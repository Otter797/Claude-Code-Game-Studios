using System.Collections.Generic;
using Gravelight.Config;
using Gravelight.EditorTools;
using Gravelight.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The wood fires in the manor's hearths: their flames, their embers, and a light that comes out of the mouth only.</summary>
    public class HearthFireTests
    {
        private const float Tolerance = 0.001f;

        [Test]
        public void AWoodFire_HasFlamesAndEmbers_AndALightThatItsHearthHoldsIn()
        {
            GameObject hearth = GameObject.CreatePrimitive(PrimitiveType.Cube), embers = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var catalog = ScriptableObject.CreateInstance<DecorCatalog>();
            catalog.Entries = new[]
            {
                new DecorEntry
                {
                    Id = "hearth", Model = hearth, Measure = ModelFit.Measure.Height, Size = 2f,
                    Fire = new DecorFire
                    {
                        At = new Vector3(0.5f, 0.25f, 0.75f), Lumens = 800f, Range = 8f, OwnLumens = 30f, Color = Color.red, Shadows = true,
                        Flames = new[] { new Vector4(0.5f, 0.1f, 0.5f, 0.4f), new Vector4(0.25f, 0.1f, 0.5f, 0.2f) }, Embers = embers, EmbersAt = new Vector3(0.5f, 0.05f, 0.5f),
                    },
                },
            };
            var root = new GameObject("Root").transform;
            try
            {
                Transform lit = DecorBuilder.Build(root, new[] { new DecorSpot("hearth", 3f, 4f, 0f) }, catalog).GetChild(0);
                Light room = System.Array.Find(lit.GetComponentsInChildren<Light>(), l => l.name == "Light");
                uint piece = lit.GetChild(0).GetComponentInChildren<Renderer>().renderingLayerMask, lights = (uint)room.GetComponent<HDAdditionalLightData>().lightlayersMask;
                Assert.AreNotEqual(LightShadows.None, room.shadows, "what stands before it throws a shadow");
                Assert.AreEqual(0u, piece & lights, "the light, so close, would draw the hearth plain white");
                Assert.AreNotEqual(0u, piece & (uint)room.renderingLayerMask, "but the hearth stops it: it must not shine through the wall behind");

                FlamePicture[] flames = lit.GetComponentsInChildren<FlamePicture>();
                Assert.AreEqual(2, flames.Length);
                Assert.AreEqual(0f, Vector3.Distance(new Vector3(3f, 0.2f + 0.2f, 4f), flames[0].transform.position), Tolerance, "it stands on its foot");
                Transform bed = lit.Find("Embers");
                Assert.AreEqual(0f, Vector3.Distance(new Vector3(3f, 0.1f, 4f), bed.position), Tolerance);
                Assert.AreEqual(0u, bed.GetComponent<Renderer>().renderingLayerMask & lights, "nor may it burn its embers white");
            }
            finally
            {
                foreach (Object o in new Object[] { root.gameObject, hearth, embers, catalog }) Object.DestroyImmediate(o);
            }
        }

        [Test]
        public void TheFireplacesFire_BurnsInItsMouth_AndItsLightLeavesByIt()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DecorCatalog>("Assets/Gravelight/Config/DecorCatalog.asset");
            Assert.IsTrue(catalog.TryFind(HearthFire.Piece, out DecorEntry entry) && entry.Model != null);
            var holder = new GameObject("Holder").transform;
            holder.position = new Vector3(500f, 0f, 500f);
            try
            {
                GameObject model = ModelFit.Place(entry.Model, holder, entry.Measure, entry.Size, entry.Yaw, tilt: entry.Tilt);
                foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>()) part.gameObject.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
                Physics.SyncTransforms();
                Bounds b = ModelFit.LocalBounds(holder, model);
                Assert.AreEqual(0f, Vector3.Distance(HearthFire.Size, b.size), 0.01f, "the fire's places are given for a fireplace of this size");
                Vector3 In(Vector3 share) => holder.position + b.min + Vector3.Scale(b.size, share);
                bool Stopped(Vector3 from, Vector3 way) => Physics.Raycast(from, way, 1.2f);

                Vector3 light = In(entry.Fire.At);
                Assert.IsFalse(Stopped(light, Vector3.forward), "nothing of the fireplace is in the light's way out");
                foreach (Vector3 way in new[] { Vector3.up, Vector3.back, Vector3.left, Vector3.right, Vector3.down }) Assert.IsTrue(Stopped(light, way), $"the fireplace holds it in ({way})");
                Assert.IsEmpty(Physics.OverlapSphere(light, 0.07f), "it stands clear of the logs");

                Assert.GreaterOrEqual(entry.Fire.Flames.Length, 2, "one flame alone would lie in one plane");
                foreach (Vector4 flame in entry.Fire.Flames)
                {
                    Vector3 foot = In(flame);
                    Assert.IsTrue(Stopped(foot, Vector3.left) && Stopped(foot, Vector3.right) && Stopped(foot, Vector3.up), $"a flame at {foot - holder.position} stands in the firebox");
                    Assert.IsTrue(Physics.Raycast(foot, Vector3.down, 0.2f), "on what burns");
                }
                Assert.IsNotNull(entry.Fire.Embers);
                Assert.IsTrue(Physics.Raycast(In(entry.Fire.EmbersAt) + Vector3.up * 0.02f, Vector3.down, 0.05f), "the embers lie on the hearth's floor");
            }
            finally
            {
                Object.DestroyImmediate(holder.gameObject);
            }
        }

        [Test]
        public void NothingStandsInFrontOfAHearth()
        {
            var hearths = new List<DecorSpot>(ManorDecor.Default()).FindAll(s => s.Id == HearthFire.Piece);
            Assert.AreEqual(2, hearths.Count, "one in the great hall and one in the servants' wing");
            foreach (DecorSpot hearth in hearths)
                foreach (DecorSpot other in ManorDecor.Default())
                {
                    Vector3 from = Quaternion.Euler(0f, -hearth.Yaw, 0f) * (other.Position - hearth.Position);
                    Assert.IsFalse(from.z > 0.1f && from.z < 1.5f && Mathf.Abs(from.x) < 0.7f, $"the {other.Id} hides the fire at {hearth.Position}");
                }
        }
    }
}
