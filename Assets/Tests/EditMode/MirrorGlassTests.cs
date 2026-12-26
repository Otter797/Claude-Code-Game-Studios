using Gravelight.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>How the ornate mirror's glass is told from its frame and given a clean surface.</summary>
    public class MirrorGlassTests
    {
        // Texels of the model's map of occlusion (red), roughness (green) and metal (blue).
        private static readonly Color32 Glass = new Color32(255, 8, 255, 255);
        private static readonly Color32 BlotchedGlass = new Color32(250, 19, 252, 255);   // the same glass where the JPEG left a block
        private static readonly Color32 Gilt = new Color32(120, 140, 255, 255);            // rough metal
        private static readonly Color32 Back = new Color32(255, 80, 0, 255);               // smooth-ish, but not metal

        private static readonly Color32 NoTilt = new Color32(128, 128, 255, 255);
        private const float GlassSmoothness = 0.8f;
        private const byte GlassSmoothnessByte = 204;

        [Test]
        public void TheGlass_IsTheSmoothMetal_NotTheGiltOrTheBack()
        {
            Assert.IsTrue(MirrorGlass.IsGlass(Glass));
            Assert.IsTrue(MirrorGlass.IsGlass(BlotchedGlass), "a compression block is still glass");
            Assert.IsFalse(MirrorGlass.IsGlass(Gilt), "the gilt frame is metal, but rough");
            Assert.IsFalse(MirrorGlass.IsGlass(Back), "the back is not metal");
        }

        [Test]
        public void Clean_GivesAllTheGlassOneSmoothness_AndNoTilt()
        {
            var arm = new[] { Glass, BlotchedGlass };
            var normal = new[] { new Color32(126, 129, 254, 255), new Color32(131, 127, 255, 255) };

            Assert.IsTrue(MirrorGlass.Clean(arm, normal, GlassSmoothness, out Color32[] mask, out Color32[] flat));

            for (int i = 0; i < arm.Length; i++)
            {
                Assert.AreEqual(new Color32(255, 255, 0, GlassSmoothnessByte), mask[i], "all metal, unshaded, and as smooth as every other part of the pane");
                Assert.AreEqual(NoTilt, flat[i], "a pane of glass is flat: no block leans its own way");
            }
        }

        [Test]
        public void Clean_KeepsWhatTheFrameAndTheBackWere()
        {
            var arm = new[] { Gilt, Back };
            var normal = new[] { new Color32(90, 160, 230, 255), new Color32(140, 120, 250, 255) };

            Assert.IsTrue(MirrorGlass.Clean(arm, normal, GlassSmoothness, out Color32[] mask, out Color32[] flat));

            // HDRP's mask map: metal in red, occlusion in green, smoothness (roughness turned over) in alpha.
            Assert.AreEqual(new Color32(255, 120, 0, 115), mask[0], "the gilt");
            Assert.AreEqual(new Color32(0, 255, 0, 175), mask[1], "the back");
            Assert.AreEqual(normal[0], flat[0], "the frame's carving keeps its relief");
            Assert.AreEqual(normal[1], flat[1]);
        }

        [Test]
        public void Clean_RefusesMapsThatDoNotMatch()
        {
            Assert.IsFalse(MirrorGlass.Clean(new[] { Glass, Gilt }, new[] { NoTilt }, GlassSmoothness, out Color32[] mask, out Color32[] flat), "different sizes");
            Assert.IsNull(mask);
            Assert.IsNull(flat);
            Assert.IsFalse(MirrorGlass.Clean(null, new[] { NoTilt }, GlassSmoothness, out _, out _), "no map at all");
            Assert.IsFalse(MirrorGlass.Clean(new Color32[0], new Color32[0], GlassSmoothness, out _, out _), "empty maps");
        }
    }
}
