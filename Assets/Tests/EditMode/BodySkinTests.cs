using System.Collections.Generic;
using System.Linq;
using Gravelight.Config;
using Gravelight.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests
{
    /// <summary>
    /// The places of an enemy's skin, by which an arrow finds where to stay, are on its skin as it is drawn: standing as the model
    /// was made, and in the middle of a blow, with every joint bent.
    /// </summary>
    public sealed class BodySkinTests
    {
        private static readonly string[] Everyone = { "Bandit", "Thief", "Skeleton", "GraveKnight", "Ghoul", "Cultist", "Hound" };
        // How far a place may be off the skin, and how many are looked at of each enemy.
        private const float Off = 0.002f;
        private const int Looked = 600;

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void Clear()
        {
            foreach (Object o in _made)
                if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        [Test]
        public void EveryPlace_IsOnTheSkin_AlsoInABlow([ValueSource(nameof(Everyone))] string who, [Values(false, true)] bool inABlow)
        {
            var enemy = AssetDatabase.LoadAssetAtPath<BanditConfig>($"Assets/Gravelight/Config/{who}Config.asset");
            Assume.That(enemy.Model, Is.Not.Null, "its model may not be shared, so a copy of the project can be without it");
            Assume.That(EnemyModel.MissingMesh(enemy.Model), Is.False);
            Assert.IsNotNull(enemy.Skin, "the map builder has taken its skin");
            Assert.Greater(enemy.Skin.Places.Length, 2000, "places on it");

            var stand = new GameObject("Stand");
            _made.Add(stand);
            GameObject model = EnemyModel.Place(enemy, stand.transform);
            if (inABlow)
            {
                var animation = model.GetComponentInChildren<Animation>();
                AnimationClip blow = animation.Cast<AnimationState>().First(s => s.name.EndsWith(enemy.AttackClip)).clip;
                blow.SampleAnimation(animation.gameObject, blow.length * 0.45f);
            }
            var surfaces = new List<MeshCollider>();
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                Mesh shape;
                if (r is SkinnedMeshRenderer s)
                {
                    shape = new Mesh();
                    _made.Add(shape);
                    s.BakeMesh(shape, true);
                }
                else shape = r.GetComponent<MeshFilter>().sharedMesh;
                var surface = r.gameObject.AddComponent<MeshCollider>();
                surface.sharedMesh = shape;
                surfaces.Add(surface);
            }
            bool backs = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            Physics.SyncTransforms();
            try
            {
                Transform[] bones = enemy.Skin.Find(model.transform);
                Assert.IsNotNull(bones, "its bones are in the model");
                Matrix4x4[] stands = bones.Select(b => b.localToWorldMatrix).ToArray();
                int step = Mathf.Max(1, enemy.Skin.Places.Length / Looked), looked = 0;
                var off = new List<string>();
                for (int i = 0; i < enemy.Skin.Places.Length; i += step)
                {
                    looked++;
                    BodySkin.Place place = enemy.Skin.Places[i];
                    Vector3 at = enemy.Skin.Where(i, stands), outward = bones[enemy.Skin.Pulls[place.Pull].Bone].rotation * place.Out;
                    var ray = new Ray(at + outward * Off, -outward);
                    if (!surfaces.Any(c => c.Raycast(ray, out _, Off * 2f))) off.Add($"{i}, on {bones[enemy.Skin.Pulls[place.Pull].Bone].name}, at {at:0.00}");
                }
                // (A few lie on slivers that a bent joint folds edge-on to the look at them.)
                Assert.LessOrEqual(off.Count, looked / 50, $"{off.Count} of {looked} are not on the skin:\n" + string.Join("\n", off.Take(12)));
            }
            finally
            {
                Physics.queriesHitBackfaces = backs;
            }
        }

        [Test]
        public void MostPlaces_HaveABodyBehindThem([ValueSource(nameof(Everyone))] string who)
        {
            var enemy = AssetDatabase.LoadAssetAtPath<BanditConfig>($"Assets/Gravelight/Config/{who}Config.asset");
            Assume.That(enemy.Model, Is.Not.Null, "its model may not be shared, so a copy of the project can be without it");
            Assume.That(enemy.Skin, Is.Not.Null);
            BodySkin.Place[] places = enemy.Skin.Places;
            Assert.Greater(places.Count(p => p.Deep > 0.03f), places.Length / 2, "places with more behind them than cloth");
        }
    }
}
