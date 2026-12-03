using DieDiceDie.Rolls;
using DieDiceDie.UI;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class RollDebugOverlayTests
    {
        [Test]
        public void Format_ShowsBaseAndFinalPercentPerFace()
        {
            var request = new RollRequest(RollActor.Player, new[] { new[] { 1, 2, 3, 4, 5, 6 } },
                new[] { 4 }, new RollState(1, 2, 2, 0, 0));
            var roll = RollResolver.Uniform().Resolve(request, new System.Random(1));

            string text = RollDebugOverlay.Format(roll);

            StringAssert.Contains("none", text);
            StringAssert.Contains("16.7% → 16.7%", text);
            StringAssert.Contains("Fixed 4", text);
            StringAssert.Contains("Rolls left 2", text);
        }

        [Test]
        public void Format_NullRollIsEmpty()
        {
            Assert.AreEqual(string.Empty, RollDebugOverlay.Format(null));
        }
    }
}
