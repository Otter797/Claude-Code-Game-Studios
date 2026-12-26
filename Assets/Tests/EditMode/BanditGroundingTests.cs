using Gravelight.Config;
using Gravelight.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The bandit model stands and lies dead on the floor, not above it, and the player is as tall as it stands.</summary>
    public sealed class BanditGroundingTests
    {
        private const float Tolerance = 0.04f;
        private BanditConfig _bandit;
        private GameObject _root;
        private GameObject _model;

        [SetUp]
        public void SetUp()
        {
            _bandit = AssetDatabase.LoadAssetAtPath<BanditConfig>("Assets/Gravelight/Config/BanditConfig.asset");
            Assume.That(_bandit != null && _bandit.Model != null && !EnemyModel.MissingMesh(_bandit.Model), "the bandit model is not in this copy of the project");
            _root = new GameObject("Root");
            _model = EnemyModel.Place(_bandit, _root.transform);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
        }

        // The lowest and highest vertex of the body with the clip ending in <suffix> held at <share> of its length.
        private (float low, float high) Extent(string suffix, float share)
        {
            var animation = _model.GetComponentInChildren<Animation>();
            foreach (AnimationState s in animation)
            {
                s.enabled = s.name.EndsWith(suffix);
                if (!s.enabled) continue;
                s.weight = 1f;
                s.time = s.length * share;
            }
            animation.Sample();
            float low = float.MaxValue, high = float.MinValue;
            var baked = new Mesh();
            foreach (SkinnedMeshRenderer smr in _model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!string.IsNullOrEmpty(_bandit.ModelMeasurePart) && !smr.name.Contains(_bandit.ModelMeasurePart)) continue;
                smr.BakeMesh(baked, true);
                foreach (Vector3 v in baked.vertices)
                {
                    float y = smr.transform.TransformPoint(v).y;
                    low = Mathf.Min(low, y);
                    high = Mathf.Max(high, y);
                }
            }
            Object.DestroyImmediate(baked);
            return (low, high);
        }

        [Test]
        public void Standing_ItsSolesAreOnTheFloor()
        {
            Assert.AreEqual(0f, Extent(_bandit.IdleClip, 0f).low, Tolerance);
        }

        [Test]
        public void Dead_ItLiesOnTheFloor()
        {
            (float low, float high) = Extent(_bandit.DeathClip, 1f);
            Assert.AreEqual(0f, low, Tolerance + 0.03f, "the body's lowest point at the end of the death clip");
            Assert.Less(high, 0.6f, "it ends lying down");
        }

        [Test]
        public void ThePlayerStandsAsTallAsTheBanditsStance()
        {
            var fighter = AssetDatabase.LoadAssetAtPath<FighterConfig>("Assets/Gravelight/Config/FighterConfig.asset");
            Assume.That(fighter, Is.Not.Null);
            Assert.AreEqual(Extent(_bandit.IdleClip, 0f).high, fighter.StandingHeight, 0.05f);
            Assert.AreEqual(_bandit.StanceHeight, fighter.StandingHeight, 0.011f);
        }
    }
}
