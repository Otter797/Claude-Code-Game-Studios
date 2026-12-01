using NUnit.Framework;

namespace StarHaul.Tests.EditMode
{
    /// <summary>
    /// Example Edit Mode test written by /test-setup. It proves the EditModeTests
    /// assembly compiles and the runner discovers it; replace it with real tests
    /// (one [System]Tests class per system) once StarHaul.Core exists (ADR-0004 D4).
    /// </summary>
    public class TestFrameworkTests
    {
        [Test]
        public void IntegerAddition_ReturnsSum()
        {
            // Arrange
            const int left = 2;
            const int right = 3;

            // Act
            int sum = left + right;

            // Assert
            Assert.AreEqual(5, sum);
        }
    }
}
