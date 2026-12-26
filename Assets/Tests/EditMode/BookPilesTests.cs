using Gravelight.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>How loose books are laid flat and stacked into a pile.</summary>
    public class BookPilesTests
    {
        private const float Tolerance = 0.0005f;

        private GameObject _pile;
        private readonly System.Collections.Generic.List<GameObject> _books = new System.Collections.Generic.List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            if (_pile != null) Object.DestroyImmediate(_pile);
            foreach (GameObject b in _books) Object.DestroyImmediate(b);
            _books.Clear();
        }

        // A book as a box: its mesh keeps the unit cube, so the size is baked in as a model's would be.
        private GameObject Book(Vector3 size, Vector3 meshCentre)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mesh = Object.Instantiate(cube.GetComponent<MeshFilter>().sharedMesh);
            Vector3[] points = mesh.vertices;
            for (int i = 0; i < points.Length; i++) points[i] = Vector3.Scale(points[i], size) + meshCentre;
            mesh.vertices = points;
            mesh.RecalculateBounds();
            cube.GetComponent<MeshFilter>().sharedMesh = mesh;
            _books.Add(cube);
            return cube;
        }

        private static Bounds BoundsOf(Transform book)
        {
            Renderer[] rs = book.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        [Test]
        public void EachBook_LiesFlat_OnTheOneBelow_AndTheFirstOnTheGround()
        {
            // Modelled three ways: lying flat, standing on its bottom edge (a shelf book), and standing on its spine.
            GameObject flat = Book(new Vector3(0.18f, 0.05f, 0.24f), new Vector3(0f, 0f, 0.12f));
            GameObject upright = Book(new Vector3(0.16f, 0.22f, 0.03f), new Vector3(0.4f, 0.11f, 0f));
            GameObject onSpine = Book(new Vector3(0.02f, 0.15f, 0.2f), Vector3.zero);

            _pile = BookPiles.Stack("pile", new[]
            {
                new BookPiles.Volume { Parts = new[] { flat } },
                new BookPiles.Volume { Parts = new[] { upright }, Yaw = 20f, Nudge = new Vector2(0.01f, -0.02f) },
                new BookPiles.Volume { Parts = new[] { onSpine } },
            });

            Assert.IsNotNull(_pile);
            Assert.AreEqual(3, _pile.transform.childCount);
            Bounds first = BoundsOf(_pile.transform.GetChild(0)), second = BoundsOf(_pile.transform.GetChild(1)), third = BoundsOf(_pile.transform.GetChild(2));
            Assert.AreEqual(0f, first.min.y, Tolerance, "the first book rests on the ground");
            Assert.AreEqual(0.05f, first.max.y, Tolerance);
            Assert.AreEqual(0f, first.center.x, Tolerance, "its middle is the pile's middle, wherever its mesh was modelled");
            Assert.AreEqual(0f, first.center.z, Tolerance);
            Assert.AreEqual(0.05f, second.min.y, Tolerance, "the second lies on the first");
            Assert.AreEqual(0.08f, second.max.y, Tolerance, "on its largest face: 3 cm thick, not 22 cm tall");
            Assert.AreEqual(0.01f, second.center.x, Tolerance, "nudged off the middle");
            Assert.AreEqual(-0.02f, second.center.z, Tolerance);
            Assert.AreEqual(20f, _pile.transform.GetChild(1).localEulerAngles.y, 0.01f, "and turned");
            Assert.AreEqual(0.08f, third.min.y, Tolerance);
            Assert.AreEqual(0.10f, third.max.y, Tolerance);
            Assert.AreEqual(0.10f, BookPiles.Height(_pile), Tolerance);
        }

        [Test]
        public void ABook_KeepsItsCoverAndItsPaper()
        {
            GameObject cover = Book(new Vector3(0.18f, 0.05f, 0.24f), Vector3.zero);
            GameObject paper = Book(new Vector3(0.17f, 0.04f, 0.23f), Vector3.zero);
            cover.name = "Cover";
            paper.name = "Paper";
            _pile = BookPiles.Stack("pile", new[] { new BookPiles.Volume { Parts = new[] { cover, paper } } });
            Transform book = _pile.transform.GetChild(0);
            MeshRenderer[] parts = book.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(2, parts.Length);
            Assert.AreSame(cover.GetComponent<MeshFilter>().sharedMesh, parts[0].GetComponent<MeshFilter>().sharedMesh, "the same mesh, not a copy");
            Assert.AreSame(cover.GetComponent<MeshRenderer>().sharedMaterial, parts[0].sharedMaterial);
            Assert.AreSame(paper.GetComponent<MeshFilter>().sharedMesh, parts[1].GetComponent<MeshFilter>().sharedMesh);
        }

        [Test]
        public void ABookWithNoMesh_MakesNoPile()
        {
            var empty = new GameObject("Empty");
            _books.Add(empty);
            _pile = BookPiles.Stack("pile", new[] { new BookPiles.Volume { Parts = new[] { empty } } });
            Assert.IsNull(_pile);
        }

        [Test]
        public void TheMadePiles_AreSingleBooks_NotTheShelfRows()
        {
            foreach (string id in BookPiles.Ids)
            {
                GameObject pile = BookPiles.Build(id);
                Assume.That(pile, Is.Not.Null, "the books model is in the project");
                foreach (MeshFilter f in pile.GetComponentsInChildren<MeshFilter>(true))
                    StringAssert.DoesNotContain("pack", f.name.ToLowerInvariant(), id + " is made of single books");
                Assert.Less(BookPiles.Height(pile), 0.3f, id + " is a low pile, lying flat");
                Assert.Greater(BookPiles.Height(pile), 0.08f);
            }
        }
    }
}
