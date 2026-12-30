using System.Collections.Generic;
using System.Linq;
using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Gravelight.Tests.EditMode
{
    /// <summary>Pictures that fade into the dark at their edges.</summary>
    public sealed class FadedEdgesTests
    {
        private const float Wide = 400f, High = 320f, Over = 100f;
        private static readonly Vector2 PictureFrom = new Vector2(0.25f, 0.1f), PictureTo = new Vector2(0.75f, 0.9f);

        private GameObject _root;
        private UIVertex[] _corners;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Picture", typeof(RectTransform), typeof(Image));
            var edges = _root.AddComponent<FadedEdges>();
            edges.Over = Over;
            using var mesh = new VertexHelper();
            foreach ((float x, float y) in new[] { (0f, 0f), (0f, 1f), (1f, 1f), (1f, 0f) })
                mesh.AddVert(new Vector3(x * Wide, y * High), new Color32(200, 100, 50, 255), new Vector2(Mathf.Lerp(PictureFrom.x, PictureTo.x, x), Mathf.Lerp(PictureFrom.y, PictureTo.y, y)));
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);

            edges.ModifyMesh(mesh);

            _corners = Enumerable.Range(0, mesh.currentVertCount).Select(i => { UIVertex v = default; mesh.PopulateUIVertex(ref v, i); return v; }).ToArray();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private static float FromEdge(UIVertex v) => Mathf.Min(Mathf.Min(v.position.x, Wide - v.position.x), Mathf.Min(v.position.y, High - v.position.y));

        [Test]
        public void ThePicture_IsGoneAtItsEdges_AndWholeInTheMiddle()
        {
            Assert.IsTrue(_corners.Where(v => FromEdge(v) < 0.01f).All(v => v.color.a == 0), "at its edges");
            Assert.IsTrue(_corners.Where(v => FromEdge(v) >= Over).All(v => v.color.a == 255), "in the middle");
            Assert.Greater(_corners.Count(v => FromEdge(v) >= Over), 20, "and there is a middle");
        }

        // An even fade shows where it ends: a tenth of the light looks a third as bright.
        [Test]
        public void TheFade_BeginsSlowly_AsTheEyeSeesIt()
        {
            List<UIVertex> inward = _corners.Where(v => Mathf.Abs(v.position.y - High * 0.5f) < 0.01f && v.position.x <= Over).OrderBy(v => v.position.x).ToList();
            float Looks(UIVertex v) => Mathf.LinearToGammaSpace(v.color.a / 255f);

            Assert.Greater(inward.Count, 5, "enough of it to tell");
            Assert.IsTrue(inward.Where(v => v.position.x <= Over * 0.15f).All(v => Looks(v) < 0.1f), "dark at first");
            for (int i = 1; i < inward.Count; i++) Assert.That(Looks(inward[i]) - Looks(inward[i - 1]), Is.InRange(0f, 0.3f), $"from {inward[i - 1].position.x} to {inward[i].position.x}");
        }

        [Test]
        public void NothingOfThePicture_IsMovedOrChangedInColour()
        {
            foreach (UIVertex v in _corners)
            {
                Assert.That(v.uv0.x, Is.EqualTo(Mathf.Lerp(PictureFrom.x, PictureTo.x, v.position.x / Wide)).Within(0.0001f));
                Assert.That(v.uv0.y, Is.EqualTo(Mathf.Lerp(PictureFrom.y, PictureTo.y, v.position.y / High)).Within(0.0001f));
                Assert.AreEqual(new Color32(200, 100, 50, v.color.a), v.color);
            }
            Assert.AreEqual(Wide, _corners.Max(v => v.position.x) - _corners.Min(v => v.position.x));
            Assert.AreEqual(High, _corners.Max(v => v.position.y) - _corners.Min(v => v.position.y));
        }
    }
}
