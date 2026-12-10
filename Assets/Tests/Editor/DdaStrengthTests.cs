using DieDiceDie.Decision;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class DdaStrengthTests
    {
        [TestCase(0, 0.0, 0)] [TestCase(5, 0.0, 0)] [TestCase(-15, 0.5, -1)] [TestCase(30, 1.0, 1)] [TestCase(-25, 1.0, -1)]
        public void Strength_Ramps(int gap, double s, int dir)
        { var r = DdaStrength.Of(gap, new DdaTuning()); Assert.AreEqual(s, r.S, 1e-9); Assert.AreEqual(dir, r.Direction); }

        [Test] public void Strength_FullAtEqualsDeadZone_IsStep()
        {
            var t = new DdaTuning { deadZone = 5, fullAt = 5 };
            Assert.AreEqual(0.0, DdaStrength.Of(5, t).S, 1e-9);
            Assert.AreEqual(1.0, DdaStrength.Of(6, t).S, 1e-9);
            Assert.AreEqual(-1, DdaStrength.Of(-6, t).Direction);
        }

        [Test] public void Tolerance_AheadIsZero() =>
            Assert.AreEqual(0, NullTurnPlanner.Tolerance(DdaStrength.Of(30, new DdaTuning()), 2.0, new DdaTuning(), true));
        [Test] public void Tolerance_BehindAddsDda() =>
            Assert.AreEqual(2.0 + 3.0 * 0.5, NullTurnPlanner.Tolerance(DdaStrength.Of(-15, new DdaTuning()), 2.0, new DdaTuning(), true), 1e-9);
        [Test] public void Tolerance_KnobOffAheadKeepsBand() =>
            Assert.AreEqual(2.0, NullTurnPlanner.Tolerance(DdaStrength.Of(30, new DdaTuning()), 2.0, new DdaTuning(), false), 1e-9);
        [Test] public void Tolerance_KnobOffIgnoresDda() =>
            Assert.AreEqual(2.0, NullTurnPlanner.Tolerance(DdaStrength.Of(-25, new DdaTuning()), 2.0, new DdaTuning(), false), 1e-9);
    }
}
