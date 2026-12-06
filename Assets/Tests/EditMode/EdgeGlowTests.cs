using Gravelight.UI;
using NUnit.Framework;
using UnityEngine;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The vanish tint covers only the screen's edges (playtest 2026-12-04).</summary>
    public sealed class EdgeGlowTests
    {
        private const float Clear = 0.55f;

        private static float AlphaAt(float u, float v)
        {
            Texture2D tex = UiShapes.EdgeGlowSprite(Clear).texture;
            return tex.GetPixel(Mathf.RoundToInt(u * (tex.width - 1)), Mathf.RoundToInt(v * (tex.height - 1))).a;
        }

        [Test]
        public void EdgeGlow_CentreIsClear()
        {
            Assert.That(AlphaAt(0.5f, 0.5f), Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void EdgeGlow_InsideTheClearPart_IsClear()
        {
            // Half of the clear fraction out from the centre, toward the right edge.
            Assert.That(AlphaAt(0.5f + Clear * 0.25f, 0.5f), Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void EdgeGlow_EdgesAndCornersAreTinted()
        {
            Assert.That(AlphaAt(0f, 0.5f), Is.GreaterThan(0.9f), "left edge");
            Assert.That(AlphaAt(0.5f, 1f), Is.GreaterThan(0.9f), "top edge");
            Assert.That(AlphaAt(1f, 1f), Is.GreaterThan(0.9f), "corner");
        }
    }
}
