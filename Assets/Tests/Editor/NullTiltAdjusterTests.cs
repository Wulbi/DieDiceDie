using System;
using DieDiceDie.Decision;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class NullTiltAdjusterTests
    {
        static RollRequest Request(int[] faces, int gap, RollActor actor = RollActor.Opponent)
        {
            int playerTotal = Math.Max(0, gap);
            int opponentTotal = Math.Max(0, -gap);
            return new RollRequest(actor, new[] { faces }, new int[0],
                new RollState(1, 1, 1, playerTotal, opponentTotal));
        }

        static double[] Uniform(int n)
        {
            var w = new double[n];
            for (int i = 0; i < n; i++) w[i] = 1.0;
            return w;
        }

        static int[] Faces(int n)
        {
            var f = new int[n];
            for (int i = 0; i < n; i++) f[i] = i + 1;
            return f;
        }

        [Test]
        public void D6_FullBehind_RatioIs1_5_LowFavored()
        {
            var w = Uniform(6);
            bool changed = new NullTiltAdjuster(new DdaTuning()).Adjust(Request(Faces(6), -25), 0, new int[0], w);
            Assert.IsTrue(changed);
            Assert.AreEqual(1.5, w[0] / w[5], 1e-9);
            double sum = 0;
            foreach (double x in w) sum += x;
            Assert.AreEqual(0.8 / 6, w[5] / sum, 1e-9);
        }

        [Test]
        public void D6_FullAhead_HighFavored()
        {
            var w = Uniform(6);
            Assert.IsTrue(new NullTiltAdjuster(new DdaTuning()).Adjust(Request(Faces(6), 25), 0, new int[0], w));
            Assert.AreEqual(1.5, w[5] / w[0], 1e-9);
        }

        [Test]
        public void D20_CapStill1_5()
        {
            var w = Uniform(20);
            new NullTiltAdjuster(new DdaTuning()).Adjust(Request(Faces(20), 100), 0, new int[0], w);
            Assert.AreEqual(1.5, w[19] / w[0], 1e-9);
        }

        [Test]
        public void DeadZone_NoChange()
        {
            var w = Uniform(6);
            Assert.IsFalse(new NullTiltAdjuster(new DdaTuning()).Adjust(Request(Faces(6), 5), 0, new int[0], w));
            CollectionAssert.AreEqual(Uniform(6), w);
        }

        [Test]
        public void PlayerRoll_Ignored()
        {
            var w = Uniform(6);
            Assert.IsFalse(new NullTiltAdjuster(new DdaTuning()).Adjust(Request(Faces(6), -25, RollActor.Player), 0, new int[0], w));
            CollectionAssert.AreEqual(Uniform(6), w);
        }

        [Test]
        public void SingleValuedDie_NoChange()
        {
            var w = Uniform(2);
            Assert.IsFalse(new NullTiltAdjuster(new DdaTuning()).Adjust(Request(new[] { 3, 3 }, -25), 0, new int[0], w));
            CollectionAssert.AreEqual(Uniform(2), w);
        }
    }
}
