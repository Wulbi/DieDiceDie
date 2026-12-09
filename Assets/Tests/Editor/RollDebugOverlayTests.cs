using DieDiceDie.Decision;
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
        public void Format_ShowsDdaReadingAndCandidates()
        {
            var open = new[] { GameLogic.Enum.YachtPointEnum.FOURS, GameLogic.Enum.YachtPointEnum.SIXES };
            var request = new RollRequest(RollActor.Player, new[] { new[] { 1, 2, 3, 4, 5, 6 } },
                new[] { 4, 4 }, new RollState(1, 2, 2, 0, 10), new RollIntent(open, null));
            var roll = RollResolver.Uniform().Resolve(request, new System.Random(1));

            string text = RollDebugOverlay.Format(roll, new DdaReading(0.25, -1));

            StringAssert.Contains("DDA S 0.25", text);
            StringAssert.Contains("player behind", text);
            StringAssert.Contains("Candidates: Fours", text);
        }

        // Final review deferred minor 1: the shown reading comes from the roll's own turn-start totals, not from the
        // game's current turn reading (already the next turn's after Null plays).
        [Test]
        public void ReadingOf_UsesTheRollsOwnTotals()
        {
            var tuning = new DdaTuning();
            var request = new RollRequest(RollActor.Opponent, new[] { new[] { 1, 2, 3, 4, 5, 6 } },
                new int[0], new RollState(2, 4, 1, 10, 40));
            var roll = RollResolver.Uniform().Resolve(request, new System.Random(1));

            DdaReading? reading = RollDebugOverlay.ReadingOf(roll, tuning);

            Assert.IsTrue(reading.HasValue);
            DdaReading expected = DdaStrength.Of(10 - 40, tuning);
            Assert.AreEqual(expected.S, reading.Value.S, 1e-12);
            Assert.AreEqual(-1, reading.Value.Direction);
            Assert.IsNull(RollDebugOverlay.ReadingOf(null, tuning));
        }

        [Test]
        public void Format_NullRollIsEmpty()
        {
            Assert.AreEqual(string.Empty, RollDebugOverlay.Format(null));
        }
    }
}
