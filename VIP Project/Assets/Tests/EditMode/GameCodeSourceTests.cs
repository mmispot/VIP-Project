using NUnit.Framework;
using VIPProject.Puzzles;

namespace VIPProject.Tests
{
    public class GameCodeSourceTests
    {
        [Test]
        public void ValidSource_UsesFirstCharacters()
        {
            Assert.IsTrue(GameCodeSource.TryBuild(new[] { 'A', '7', 'C', '2', 'E', '9' }, 6, out string code));
            Assert.AreEqual("A7C2E9", code);
        }

        [Test]
        public void LongerSource_IsTrimmedToLength()
        {
            Assert.IsTrue(GameCodeSource.TryBuild(new[] { 'A', 'B', 'C', 'D' }, 3, out string code));
            Assert.AreEqual("ABC", code);
        }

        [Test]
        public void UnsetSource_IsRejected()
        {
            Assert.IsFalse(GameCodeSource.TryBuild(new char[6], 6, out string code));
            Assert.IsNull(code);
        }

        [Test]
        public void PartiallyUnsetSource_IsRejected()
        {
            Assert.IsFalse(GameCodeSource.TryBuild(new[] { 'A', 'B', '\0', 'D' }, 4, out _));
        }

        [Test]
        public void TooShortOrNullSource_IsRejected()
        {
            Assert.IsFalse(GameCodeSource.TryBuild(new[] { 'A', 'B' }, 6, out _));
            Assert.IsFalse(GameCodeSource.TryBuild(null, 6, out _));
        }
    }
}
