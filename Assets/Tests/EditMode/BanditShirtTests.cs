using System.Linq;
using Gravelight.Config;
using Gravelight.EditorTools;
using Gravelight.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests
{
    /// <summary>
    /// Under the bandit's arms his shirt goes on (model audit, 2026-12-25): the lids that close the armholes of his vest were
    /// painted black, and with an arm raised they looked like holes.
    /// </summary>
    public sealed class BanditShirtTests
    {
        private const int Size = 200;
        // (The ground is as dark as leather in shadow is, and the rim has a gap: the paint once ran out through one, all over the vest.)
        private static readonly Color32 Ground = new Color32(24, 20, 18, 255), Rim = new Color32(120, 112, 96, 255), Lid = new Color32(6, 5, 5, 255), Cloth = new Color32(90, 80, 74, 255);
        private static readonly Vector2 First = new Vector2(77f, 102f), Second = new Vector2(129f, 101f);

        private static Color32[] Picture()
        {
            var texels = new Color32[Size * Size];
            for (int i = 0; i < texels.Length; i++)
            {
                var at = new Vector2(i % Size + 0.5f, i / Size + 0.5f);
                float off = Mathf.Min((at - First).magnitude, (at - Second).magnitude);
                bool gap = Mathf.Abs(at.y - First.y) < 2.5f;
                texels[i] = at.x < 40f && at.y > 110f ? Cloth : off < 6.5f ? Lid : off < 10f && !gap ? Rim : Ground;
            }
            return texels;
        }

        [Test]
        public void TheBlackLids_AreCoveredWithCloth_AndNothingElseIs()
        {
            Color32[] before = Picture(), after = Picture();
            Assert.IsTrue(BanditShirt.Paint(after, Size, Size), "both lids are found");
            foreach (Vector2 middle in new[] { First, Second })
            {
                Color32 c = after[(int)middle.y * Size + (int)middle.x];
                Assert.Greater(c.r, 60, "cloth in the middle of a lid");
                Assert.Greater(c.r, c.b, "in the cloth's colour");
            }
            for (int i = 0; i < before.Length; i++)
            {
                var at = new Vector2(i % Size + 0.5f, i / Size + 0.5f);
                if (Mathf.Min((at - First).magnitude, (at - Second).magnitude) > 11.5f) Assert.AreEqual(before[i], after[i], $"texel {i % Size},{i / Size} is no part of a lid");
            }
        }

        [Test]
        public void APictureWithoutLids_IsLeftAsItIs()
        {
            Color32[] cloth = Enumerable.Repeat(Cloth, Size * Size).ToArray();
            Assert.IsFalse(BanditShirt.Paint(cloth, Size, Size));
            Assert.IsTrue(cloth.All(c => c.Equals(Cloth)));
        }

        // The picture the bandit's vest is drawn with, and the one it came with.
        private static Color32[] Vest(out Color32[] first, out int size)
        {
            var bandit = AssetDatabase.LoadAssetAtPath<BanditConfig>("Assets/Gravelight/Config/BanditConfig.asset");
            Assume.That(bandit.Model, Is.Not.Null, "his model may not be shared, so a copy of the project can be without it");
            Assume.That(EnemyModel.MissingMesh(bandit.Model), Is.False);
            SkinnedMeshRenderer vest = bandit.Model.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.sharedMaterial != null && (r.sharedMaterial.name == BanditShirt.MaterialName || r.sharedMaterial.name == "Bandit_Vest"));
            Material own = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(vest.sharedMesh)).OfType<Material>().First(m => m.name == BanditShirt.MaterialName);
            first = ModelMaterials.Texels((Texture2D)own.GetTexture("diffuseTexture"));
            size = Mathf.RoundToInt(Mathf.Sqrt(first.Length));
            return ModelMaterials.Texels((Texture2D)vest.sharedMaterial.GetTexture("diffuseTexture"));
        }

        [Test]
        public void TheRestOfHisVest_IsAsItWas()
        {
            Color32[] now = Vest(out Color32[] first, out int size);
            Assert.AreEqual(first.Length, now.Length);
            int other = 0;
            for (int i = 0; i < now.Length; i++)
            {
                float x = i % size / (float)size, y = 1f - i / size / (float)size;
                bool lid = y > 0.44f && y < 0.54f && ((x > 0.34f && x < 0.425f) || (x > 0.6f && x < 0.69f));
                if (!lid && Mathf.Abs(now[i].r - first[i].r) + Mathf.Abs(now[i].g - first[i].g) + Mathf.Abs(now[i].b - first[i].b) > 40) other++;
            }
            Assert.LessOrEqual(other, now.Length / 5000, "texels outside the two lids that were painted (a few differ because each picture is packed in its own way)");
        }

        [Test]
        public void UnderHisRaisedArm_OneSeesCloth()
        {
            Color32[] texels = Vest(out _, out int size);
            // In the lid under his right arm, as seen from behind with that arm raised.
            foreach (Vector2 at in new[] { new Vector2(374f, 491f), new Vector2(370f, 490f), new Vector2(371f, 481f), new Vector2(365f, 479f) })
            {
                Color32 c = texels[(int)((1f - at.y / 1024f) * size) * size + (int)(at.x / 1024f * size)];
                Assert.Greater(Mathf.Max(c.r, Mathf.Max(c.g, c.b)), 20, $"at {at} of its picture it is black");
            }
        }
    }
}
