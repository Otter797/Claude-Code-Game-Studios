using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>
    /// The timbered rooms of the manor lie on broad, dull oak boards. They lay on a scan of a modern parquet, strips no broader than
    /// a hand under varnish, which looked like a flat of today and glared under every torch (2026-12-28).
    /// </summary>
    public sealed class FloorBoardsTests
    {
        private const string Floor = "Assets/Gravelight/Materials/Greybox_ManorFloor.mat";
        // A row of the picture is a gap between two boards when it is darker than this share of the rows round it, so many on either side.
        private const float Gap = 0.8f;
        private const int Beside = 24;
        // How broad a board may be, metres.
        private const float Narrowest = 0.2f, Broadest = 0.4f;
        // The most of its smoothness that worn, unvarnished wood keeps, on average.
        private const float Dull = 0.35f;
        // How much more a picture may change from its last line to its first than from one line to the next, on average. (Cut so that they
        // do not repeat, these change three to twenty times as much there.)
        private const float Seam = 2.2f;

        [Test]
        public void TheManorsWoodenFloors_AreOfBroadBoards()
        {
            Color32[] texels = Read("_BaseColorMap", out int wide, out int high, out Material floor);
            var rows = new float[high];
            for (int i = 0; i < texels.Length; i++) rows[i / wide] += Mathf.GammaToLinearSpace(texels[i].g / 255f) / wide;
            float Row(int y) => rows[(y % high + high) % high];
            List<int> gaps = Enumerable.Range(0, high).Where(y =>
                Row(y) < Gap * Enumerable.Range(-Beside, 2 * Beside + 1).Average(k => Row(y + k)) && Enumerable.Range(1, 4).All(k => Row(y) < Row(y - k) && Row(y) <= Row(y + k))).ToList();
            Assert.GreaterOrEqual(gaps.Count, 5, "gaps between boards in the picture");

            float metres = 1f / floor.GetFloat("_TexWorldScale");
            for (int i = 0; i < gaps.Count; i++)
            {
                float broad = (float)((gaps[(i + 1) % gaps.Count] - gaps[i] + high) % high) / high * metres;
                Assert.That(broad, Is.InRange(Narrowest, Broadest), $"the board from row {gaps[i]} up, metres");
            }
        }

        [Test]
        public void TheManorsWoodenFloors_AreNotVarnished()
        {
            Color32[] texels = Read("_MaskMap", out _, out _, out _);
            Assert.Less(texels.Average(t => t.a / 255f), Dull, "how smooth they are");
        }

        // (A gap between two boards lies at its foot, and the edges of any gap are steep: of the bumps only the sides are looked at.)
        [TestCase("_BaseColorMap", true)]
        [TestCase("_NormalMap", false)]
        [TestCase("_MaskMap", true)]
        public void ThePictureOfTheFloor_RepeatsWithoutASeam(string map, bool footToo)
        {
            Color32[] texels = Read(map, out int wide, out int high, out _);
            float Off(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a);
            float Across(int x) => Enumerable.Range(0, high).Average(y => Off(texels[y * wide + x], texels[y * wide + (x + 1) % wide]));
            float Up(int y) => Enumerable.Range(0, wide).Average(x => Off(texels[y * wide + x], texels[(y + 1) % high * wide + x]));
            Assert.Less(Across(wide - 1), Seam * Enumerable.Range(0, wide - 1).Average(Across), "from its right side to its left");
            if (footToo) Assert.Less(Up(high - 1), Seam * Enumerable.Range(0, high - 1).Average(Up), "from its top to its foot");
        }

        private static Color32[] Read(string map, out int wide, out int high, out Material floor)
        {
            floor = AssetDatabase.LoadAssetAtPath<Material>(Floor);
            string path = AssetDatabase.GetAssetPath(floor.GetTexture(map));
            Assert.IsNotEmpty(path, $"{Floor} has a {map}");
            var picture = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(picture.LoadImage(File.ReadAllBytes(path)), path);
                (wide, high) = (picture.width, picture.height);
                return picture.GetPixels32();
            }
            finally
            {
                Object.DestroyImmediate(picture);
            }
        }
    }
}
