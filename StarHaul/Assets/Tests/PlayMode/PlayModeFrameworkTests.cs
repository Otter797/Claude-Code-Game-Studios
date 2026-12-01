using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace StarHaul.Tests.PlayMode
{
    /// <summary>
    /// Example Play Mode test written by /test-setup. It proves the PlayModeTests
    /// assembly compiles, Play Mode starts under the runner, and frames advance.
    /// Replace it with real integration tests once the game assemblies exist.
    /// </summary>
    public class PlayModeFrameworkTests
    {
        [UnityTest]
        public IEnumerator YieldOneFrame_AdvancesFrameCount()
        {
            // Arrange
            int startFrame = Time.frameCount;

            // Act
            yield return null;

            // Assert
            Assert.Greater(Time.frameCount, startFrame);
        }
    }
}
