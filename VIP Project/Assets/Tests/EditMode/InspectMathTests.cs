using NUnit.Framework;
using VIPProject.Puzzles;

namespace VIPProject.Tests
{
    public class InspectMathTests
    {
        [Test]
        public void FacingTheViewer_IsSeen()
        {
            // Label normal points at +Z, viewer is straight ahead on +Z.
            Assert.IsTrue(InspectMath.IsFacing(0f, 0f, 1f, 0f, 0f, 5f, 0.8f));
        }

        [Test]
        public void FacingAwayFromTheViewer_IsNotSeen()
        {
            Assert.IsFalse(InspectMath.IsFacing(0f, 0f, -1f, 0f, 0f, 5f, 0.8f));
        }

        [Test]
        public void SideOn_IsBelowThreshold()
        {
            // 90 degrees off: dot = 0.
            Assert.IsFalse(InspectMath.IsFacing(1f, 0f, 0f, 0f, 0f, 5f, 0.8f));
        }

        [Test]
        public void SlightlyTilted_StillSeen()
        {
            // About 25 degrees off axis: dot ~0.906, above 0.8.
            Assert.IsTrue(InspectMath.IsFacing(0.4226f, 0f, 0.9063f, 0f, 0f, 3f, 0.8f));
        }

        [Test]
        public void NonUnitInputs_AreNormalised()
        {
            Assert.IsTrue(InspectMath.IsFacing(0f, 0f, 10f, 0f, 0f, 0.3f, 0.8f));
        }

        [Test]
        public void ZeroViewVector_IsNotSeen()
        {
            Assert.IsFalse(InspectMath.IsFacing(0f, 0f, 1f, 0f, 0f, 0f, 0.8f));
        }
    }
}
