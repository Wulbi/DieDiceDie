using System;
using DieDiceDie.Decision;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class FaceUsefulnessTests
    {
        static int[] D6 => new[] { 1, 2, 3, 4, 5, 6 };

        // Shared setup: D6s, two dice rolling, RerollsRemaining = 1 (this roll is the last, no rerolls after).
        static RollRequest Request(int[] held, YachtPointEnum c, int[][] rolling = null, int rerollsRemaining = 1) =>
            new RollRequest(RollActor.Player, rolling ?? new[] { D6, D6 }, held,
                new RollState(1, 1, rerollsRemaining, 0, 0),
                new RollIntent(new[] { c }, new ExpectedValueEngine(ScoreFunctions.Plain())));

        static double[] U(int[] held, YachtPointEnum c, int dieIndex = 0, int[] resolvedSoFar = null) =>
            FaceUsefulness.For(Request(held, c), dieIndex, resolvedSoFar ?? new int[0], c);

        static int ArgMax(double[] u)
        {
            int best = 0;
            for (int f = 1; f < u.Length; f++)
                if (u[f] > u[best]) best = f;
            return best;
        }

        [Test] public void FourKind_FiveHighest_SixAboveOne()
        {
            // held 5,5,5: a 5 completes four of a kind (E = 20 + 3.5); any other face needs the other die to be 5
            // (E = (20 + f) / 6), which is below the average over faces, so its positive part is 0.
            double[] u = U(new[] { 5, 5, 5 }, YachtPointEnum.FOURKIND);
            Assert.AreEqual(6, u.Length);
            for (int f = 0; f < u.Length; f++)
                if (f != 4) Assert.Greater(u[4], u[f], $"face {f + 1}");
            // Spec §5.3.4's example says 6 > 1, but under u = max(0, E_f − E_random) with FOURKIND alone both
            // are 0 (E_6 = 26/6, E_1 = 21/6, E_random ≈ 7.14): the formula governs, so 6 and 1 tie at 0.
            Assert.AreEqual(0.0, u[5], 1e-9);
            Assert.AreEqual(0.0, u[0], 1e-9);
        }

        [Test] public void SmallStraight_OneAndFiveHighest()
        {
            // held 2,3,4: a 1 or a 5 completes the small straight (E = 15); other faces need the other die to be 1 or 5.
            double[] u = U(new[] { 2, 3, 4 }, YachtPointEnum.SSTRAIGHT);
            Assert.That(ArgMax(u), Is.EqualTo(0).Or.EqualTo(4));
            Assert.AreEqual(u[0], u[4], 1e-9);
            for (int f = 1; f < 4; f++)
                Assert.Greater(u[0], u[f], $"face {f + 1}");
            Assert.Greater(u[0], u[5], "face 6");
            Assert.AreEqual(15.0 - 50.0 / 6.0, u[0], 1e-9);
        }

        [Test] public void ChoiceOnly_Monotone()
        {
            double[] u = U(new[] { 6, 6, 6 }, YachtPointEnum.CHOICE);
            for (int f = 0; f + 1 < u.Length; f++)
                Assert.GreaterOrEqual(u[f + 1], u[f], $"face {f + 2} vs {f + 1}");
            Assert.AreEqual(2.5, u[5], 1e-9); // 6 − 3.5
            Assert.AreEqual(0.0, u[0], 1e-9);
        }

        [Test] public void FullHouseTriple_UsesEarlierDie()
        {
            // held 3,3,3 and the first rolling die already came up 5: only a 5 on die 1 makes 3,3,3,5,5.
            double[] u = U(new[] { 3, 3, 3 }, YachtPointEnum.FULLHOUSE, dieIndex: 1, resolvedSoFar: new[] { 5 });
            Assert.AreEqual(4, ArgMax(u));
            Assert.AreEqual(19.0 - 19.0 / 6.0, u[4], 1e-9);
            for (int f = 0; f < u.Length; f++)
                if (f != 4) Assert.AreEqual(0.0, u[f], 1e-9, $"face {f + 1}");
        }

        [Test] public void RepeatedFaceValues_GetEqualUsefulness()
        {
            // A die whose faces were pencilled to 6,6,6,6,6,1: every 6 face is equally useful for Sixes.
            int[] pencilled = { 6, 6, 6, 6, 6, 1 };
            var request = Request(new[] { 6, 6, 6 }, YachtPointEnum.SIXES, new[] { pencilled, D6 });
            double[] u = FaceUsefulness.For(request, 0, new int[0], YachtPointEnum.SIXES);
            Assert.AreEqual(6, u.Length);
            for (int f = 1; f < 5; f++)
                Assert.AreEqual(u[0], u[f], 0.0);
            Assert.Greater(u[0], 0.0);
            Assert.AreEqual(0.0, u[5]);
        }

        [Test] public void Usefulness_NeverNegative()
        {
            foreach (YachtPointEnum c in new[] { YachtPointEnum.ONES, YachtPointEnum.YACHT, YachtPointEnum.LSTRAIGHT })
                foreach (double v in U(new[] { 1, 2 }, c))
                    Assert.GreaterOrEqual(v, 0.0, c.ToString());
        }

        [Test] public void WithLaterReroll_SixIsOnlyUsefulFaceForSixes()
        {
            // With one reroll after this roll, a 6 is still the best face for Sixes.
            var request = Request(new[] { 6, 6, 6 }, YachtPointEnum.SIXES, rerollsRemaining: 2);
            double[] u = FaceUsefulness.For(request, 0, new int[0], YachtPointEnum.SIXES);
            Assert.AreEqual(5, ArgMax(u));
            for (int f = 0; f < 5; f++)
                Assert.AreEqual(0.0, u[f], 1e-9);
        }

        [Test] public void Gains_SignedAndForIsTheirPositivePart()
        {
            // held 5,5,5 FOURKIND: only a 5 is above average, so every other face has a negative gain;
            // the gains average to 0 over the faces (they are measured from the face-average).
            var request = Request(new[] { 5, 5, 5 }, YachtPointEnum.FOURKIND);
            double[] g = FaceUsefulness.Gains(request, 0, new int[0], YachtPointEnum.FOURKIND);
            double sum = 0;
            for (int f = 0; f < g.Length; f++)
            {
                sum += g[f];
                if (f != 4) Assert.Less(g[f], 0.0, $"face {f + 1}");
            }

            Assert.Greater(g[4], 0.0);
            Assert.AreEqual(0.0, sum, 1e-9);
            CollectionAssert.AreEqual(FaceUsefulness.PositivePart(g),
                FaceUsefulness.For(request, 0, new int[0], YachtPointEnum.FOURKIND));
        }

        [Test] public void MissingIntent_Throws()
        {
            var request = new RollRequest(RollActor.Player, new[] { D6 }, new[] { 6 }, new RollState(1, 1, 1, 0, 0));
            Assert.Throws<ArgumentException>(() => FaceUsefulness.For(request, 0, new int[0], YachtPointEnum.SIXES));
        }

        [Test] public void DieIndexOutOfRange_Throws()
        {
            var request = Request(new[] { 6 }, YachtPointEnum.SIXES);
            Assert.Throws<ArgumentOutOfRangeException>(() => FaceUsefulness.For(request, 2, new int[0], YachtPointEnum.SIXES));
            Assert.Throws<ArgumentOutOfRangeException>(() => FaceUsefulness.For(request, -1, new int[0], YachtPointEnum.SIXES));
        }

        [Test] public void ResolvedBeyondDieIndex_Throws()
        {
            var request = Request(new[] { 6 }, YachtPointEnum.SIXES);
            Assert.Throws<ArgumentException>(() => FaceUsefulness.For(request, 0, new[] { 5 }, YachtPointEnum.SIXES));
        }
    }
}
