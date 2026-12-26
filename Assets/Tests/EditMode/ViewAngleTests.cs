using Gravelight.Core;
using NUnit.Framework;

namespace Gravelight.Tests.EditMode
{
    /// <summary>The field-of-view setting is horizontal on 16:9 and never turns an ultrawide into a fisheye.</summary>
    public sealed class ViewAngleTests
    {
        private const float SixteenNine = 16f / 9f;
        private const float Ultrawide = 2880f / 1080f;

        [Test]
        public void OnSixteenNine_TheSettingIsTheHorizontalAngle()
        {
            float v = ViewAngle.Vertical(90f, SixteenNine);
            Assert.AreEqual(90f, ViewAngle.Horizontal(v, SixteenNine), 0.01f);
            Assert.AreEqual(58.72f, v, 0.01f);
        }

        [Test]
        public void OnAnUltrawide_TheViewWidensOnlyByTheCap()
        {
            float v = ViewAngle.Vertical(90f, Ultrawide);
            Assert.AreEqual(90f + ViewAngle.MaxExtraWidth, ViewAngle.Horizontal(v, Ultrawide), 0.01f);
        }

        [Test]
        public void OnANarrowScreen_TheVerticalAngleIsKept()
        {
            Assert.AreEqual(ViewAngle.Vertical(90f, SixteenNine), ViewAngle.Vertical(90f, 4f / 3f), 0.01f);
        }

        [Test]
        public void ABadAspect_FallsBackToSixteenNine()
        {
            Assert.AreEqual(ViewAngle.Vertical(90f, SixteenNine), ViewAngle.Vertical(90f, 0f), 0.01f);
        }
    }
}
