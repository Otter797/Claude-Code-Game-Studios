using Gravelight.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// An enemy model whose source file is not in this copy of the project (some may not be shared,
    /// see CREDITS.md) has lost its meshes, and must be told apart from a whole one.
    /// </summary>
    public class EnemyModelTests
    {
        private GameObject _model;

        [SetUp]
        public void SetUp() => _model = new GameObject("Model");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_model);

        [Test]
        public void SkinnedPartWithoutAMesh_IsMissing()
        {
            var part = new GameObject("Body");
            part.transform.SetParent(_model.transform);
            part.AddComponent<SkinnedMeshRenderer>();

            Assert.IsTrue(EnemyModel.MissingMesh(_model));
        }

        [Test]
        public void StaticPartWithoutAMesh_IsMissing()
        {
            var part = new GameObject("Sword");
            part.transform.SetParent(_model.transform);
            part.AddComponent<MeshFilter>();

            Assert.IsTrue(EnemyModel.MissingMesh(_model));
        }

        [Test]
        public void PartsWithMeshes_AreNotMissing()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(_model.transform);
            var skinned = new GameObject("Body").AddComponent<SkinnedMeshRenderer>();
            skinned.transform.SetParent(_model.transform);
            skinned.sharedMesh = cube.GetComponent<MeshFilter>().sharedMesh;

            Assert.IsFalse(EnemyModel.MissingMesh(_model));
        }
    }
}
