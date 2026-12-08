using System.Collections.Generic;
using DieDiceDie.Rolls.Adjust;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class PlayerSafetyTests
    {
        [Test] public void Safety_DetectsHiddenLoss()   // 스펙 예: A u=[0,0,0,0,0,1], B u=[1,.01,.01,.01,.01,0]
        {
            var u = new List<double[]> { new double[] { 0, 0, 0, 0, 0, 1 }, new[] { 1, .01, .01, .01, .01, 0 } };
            var basew = new double[] { 1, 1, 1, 1, 1, 1 };
            var boosted = new[] { 1.25, 1.0025, 1.0025, 1.0025, 1.0025, 1.25 };
            Assert.IsFalse(PlayerSafety.IsSafe(basew, boosted, u));
            Assert.AreEqual(0.0, PlayerSafety.SafeScale(basew, boosted, u, 4));
        }

        // Extra edges: a boost that only raises useful faces is kept whole; unchanged weights are safe.

        [Test] public void SafeScale_HelpfulBoost_KeepsFullScale()
        {
            var u = new List<double[]> { new double[] { 0, 0, 0, 0, 0, 1 } };
            var basew = new double[] { 1, 1, 1, 1, 1, 1 };
            var boosted = new[] { 1, 1, 1, 1, 1, 1.25 };
            Assert.IsTrue(PlayerSafety.IsSafe(basew, boosted, u));
            Assert.AreEqual(1.0, PlayerSafety.SafeScale(basew, boosted, u, 4));
        }

        [Test] public void Safety_SameWeights_IsSafe()
        {
            var u = new List<double[]> { new[] { 1, .5, 0, 0, 0, 2 } };
            var w = new[] { 2.0, 1, 1, 1, 1, 3 };
            Assert.IsTrue(PlayerSafety.IsSafe(w, (double[])w.Clone(), u));
        }
    }
}
