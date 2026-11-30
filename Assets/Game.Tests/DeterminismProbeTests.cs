using Game.Client.Diagnostics;
using NUnit.Framework;

namespace Game.Tests
{
    // The development build's determinism check compares the phone with the hash kept here.
    public class DeterminismProbeTests
    {
        [Test]
        public void TheEditorsHash_IsTheOneTheBuildCarries()
        {
            (string sha, int lines, int turns, bool matches) = DeterminismProbe.Check();
            Assert.AreEqual(100, lines);
            Assert.AreEqual(901, turns, "as in the backend survey");
            Assert.AreEqual(DeterminismProbe.ExpectedSha256, sha);
            Assert.IsTrue(matches);
        }

        [Test]
        public void EveryBattle_FightsTheSameAfterTheJsonRoundTrip()
        {
            StringAssert.DoesNotContain("roundtrip DIFF", DeterminismProbe.Run());
        }
    }
}
