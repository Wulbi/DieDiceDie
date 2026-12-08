using System;
using System.Collections.Generic;
using DieDiceDie.Decision;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class NearMissAdjusterTests
    {
        static int[] D6 => new[] { 1, 2, 3, 4, 5, 6 };

        static int[][] Rolling(int count)
        {
            var dice = new int[count][];
            for (int i = 0; i < count; i++)
                dice[i] = D6;
            return dice;
        }

        // gap = player total − Null total; 0 means k = nearMissBaseK = 2. One reroll left by default, so the
        // usefulness of a face is read with no further rerolls (FaceUsefulness uses RerollsRemaining − 1).
        static RollRequest Request(int[] held, YachtPointEnum[] open, int gap = 0,
            RollActor actor = RollActor.Player, int rerollsRemaining = 1)
        {
            int playerTotal = Math.Max(0, gap);
            int opponentTotal = Math.Max(0, -gap);
            var intent = new RollIntent(open, new ExpectedValueEngine(ScoreFunctions.Plain()));
            return new RollRequest(actor, Rolling(5 - held.Length), held,
                new RollState(1, 1, rerollsRemaining, playerTotal, opponentTotal), intent);
        }

        static double[] Uniform(int n)
        {
            var w = new double[n];
            for (int i = 0; i < n; i++)
                w[i] = 1.0;
            return w;
        }

        static double[] Run(RollRequest request, out bool changed, int dieIndex = 0, int[] resolvedSoFar = null,
            double[] incoming = null, NearMissAdjuster adjuster = null)
        {
            double[] weights = incoming ?? Uniform(request.RollingFaceValues[dieIndex].Length);
            changed = (adjuster ?? new NearMissAdjuster(new DdaTuning())).Adjust(request, dieIndex, resolvedSoFar ?? new int[0], weights);
            return weights;
        }

        static double Probability(double[] w, int face)
        {
            double sum = 0;
            foreach (double x in w)
                sum += x;
            return w[face - 1] / sum;
        }

        [Test] public void LargeStraight_1234_Raises4And6_Keeps5()
        {
            double[] w = Run(Request(new[] { 1, 2, 3, 4 }, new[] { YachtPointEnum.LSTRAIGHT }), out bool changed);
            Assert.IsTrue(changed);
            Assert.AreEqual(1.0 / 6, Probability(w, 5), 1e-12);
            Assert.AreEqual(2 / 8.4, Probability(w, 4), 1e-12);
            Assert.AreEqual(2 / 8.4, Probability(w, 6), 1e-12);
            for (int face = 1; face <= 3; face++)
                Assert.AreEqual(1 / 8.4, Probability(w, face), 1e-12, $"face {face}");
        }

        [Test] public void SmallStraight_234_Raises246_KeepsOneAndFive()
        {
            // 1 and 5 complete the straight (tied S); 2, 3, 4 and 6 each leave the same two outs (1 or 5 on the
            // other die), so shifting weight among them costs the candidate nothing.
            double[] w = Run(Request(new[] { 2, 3, 4 }, new[] { YachtPointEnum.SSTRAIGHT }), out bool changed);
            Assert.IsTrue(changed);
            Assert.AreEqual(1.0 / 6, Probability(w, 1), 1e-12);
            Assert.AreEqual(1.0 / 6, Probability(w, 5), 1e-12);
            foreach (int face in new[] { 2, 4, 6 })
                Assert.AreEqual(2 / 10.5, Probability(w, face), 1e-12, $"face {face}");
            Assert.AreEqual(1 / 10.5, Probability(w, 3), 1e-12);
        }

        [Test] public void FourKind_222_WouldLowerExpectedScore_NoChange()
        {
            // S = {2}, A = {1, 3}. Four of a Kind scores the sum of all dice, so a miss on a high face is worth
            // more than one on a low face (E[c | v] = (8 + v)/6 for v ≠ 2). Moving weight from 4, 5, 6 to 1, 3
            // keeps P(2) yet lowers the expected score (about −0.07), so the signed check (c) refuses it.
            double[] w = Run(Request(new[] { 2, 2, 2 }, new[] { YachtPointEnum.FOURKIND }), out bool changed);
            Assert.IsFalse(changed);
            CollectionAssert.AreEqual(Uniform(6), w);
        }

        [Test] public void FourKind_555_Raises4And6()
        {
            double[] w = Run(Request(new[] { 5, 5, 5 }, new[] { YachtPointEnum.FOURKIND }), out bool changed);
            Assert.IsTrue(changed);
            Assert.AreEqual(1.0 / 6, Probability(w, 5), 1e-12);
            Assert.AreEqual(2 / 8.4, Probability(w, 4), 1e-12);
            Assert.AreEqual(2 / 8.4, Probability(w, 6), 1e-12);
            Assert.AreEqual(1 / 8.4, Probability(w, 1), 1e-12);
        }

        [Test] public void TwoCandidates_NoChange()
        {
            var open = new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT };
            double[] w = Run(Request(new[] { 2, 3, 4 }, open), out bool changed);
            Assert.IsFalse(changed);
            CollectionAssert.AreEqual(Uniform(6), w);
        }

        [Test] public void NearMiss_NoCandidates_NoChange()
        {
            // held 1,6 fits no open category (Sixes needs every held die to be 6).
            double[] w = Run(Request(new[] { 1, 6 }, new[] { YachtPointEnum.SIXES }), out bool changed);
            Assert.IsFalse(changed);
            CollectionAssert.AreEqual(Uniform(6), w);
        }

        [Test] public void NearMiss_OpponentRoll_NoChange()
        {
            var request = Request(new[] { 1, 2, 3, 4 }, new[] { YachtPointEnum.LSTRAIGHT }, actor: RollActor.Opponent);
            double[] w = Run(request, out bool changed);
            Assert.IsFalse(changed);
            CollectionAssert.AreEqual(Uniform(6), w);
        }

        [TestCase(0, 2.0)] [TestCase(30, 3.0)] [TestCase(15, 2.5)] [TestCase(-30, 2.0)]
        public void K_RisesOnlyWhenAhead(int gap, double k) =>
            Assert.AreEqual(k, NearMissAdjuster.K(DdaStrength.Of(gap, new DdaTuning()), new DdaTuning(), true), 1e-9);

        [Test] public void K_StaysBaseWhenRiseDisabled() =>
            Assert.AreEqual(2.0, NearMissAdjuster.K(DdaStrength.Of(30, new DdaTuning()), new DdaTuning(), false), 1e-9);

        [Test] public void LargeStraight_AheadFull_RaisesWithMaxK()
        {
            // gap +30 → s = 1, k = 3: A = [1,1,1,3,·,3] → rest 9, S rescaled 1 → 9/5 = 1.8, total 10.8.
            double[] w = Run(Request(new[] { 1, 2, 3, 4 }, new[] { YachtPointEnum.LSTRAIGHT }, 30), out bool changed);
            Assert.IsTrue(changed);
            Assert.AreEqual(1.0 / 6, Probability(w, 5), 1e-12);
            Assert.AreEqual(3 / 10.8, Probability(w, 4), 1e-12);
            Assert.AreEqual(3 / 10.8, Probability(w, 6), 1e-12);
        }

        [Test] public void LargeStraight_AheadFull_RiseDisabled_KeepsBaseK()
        {
            var adjuster = new NearMissAdjuster(new DdaTuning(), riseWhenAhead: false);
            var request = Request(new[] { 1, 2, 3, 4 }, new[] { YachtPointEnum.LSTRAIGHT }, 30);
            double[] w = Run(request, out bool changed, adjuster: adjuster);
            Assert.IsTrue(changed);
            Assert.AreEqual(1.0 / 6, Probability(w, 5), 1e-12);
            Assert.AreEqual(2 / 8.4, Probability(w, 4), 1e-12);
            Assert.AreEqual(2 / 8.4, Probability(w, 6), 1e-12);
        }

        [Test] public void Outcome_ReportsAppliedRefusedAndNotApplicable()
        {
            var adjuster = new NearMissAdjuster(new DdaTuning());

            Run(Request(new[] { 2, 2, 2 }, new[] { YachtPointEnum.FOURKIND }), out bool refused, adjuster: adjuster);
            Assert.IsFalse(refused);
            Assert.AreEqual(NearMissOutcome.RefusedUnsafe, adjuster.LastOutcome);

            Run(Request(new[] { 1, 2, 3, 4 }, new[] { YachtPointEnum.LSTRAIGHT }), out bool applied, adjuster: adjuster);
            Assert.IsTrue(applied);
            Assert.AreEqual(NearMissOutcome.Applied, adjuster.LastOutcome);

            var twoCandidates = new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT };
            Run(Request(new[] { 2, 3, 4 }, twoCandidates), out bool notApplicable, adjuster: adjuster);
            Assert.IsFalse(notApplicable);
            Assert.AreEqual(NearMissOutcome.NotApplicable, adjuster.LastOutcome);

            Run(Request(new[] { 2, 2, 2 }, new[] { YachtPointEnum.FOURKIND }), out _, adjuster: adjuster);
            Assert.AreEqual(1, adjuster.AppliedCount);
            Assert.AreEqual(2, adjuster.RefusedCount);

            adjuster.ResetCounts();
            Assert.AreEqual(0, adjuster.AppliedCount);
            Assert.AreEqual(0, adjuster.RefusedCount);
        }

        [Test] public void AfterHelp_PreservesHelpedProbability()
        {
            // DDA player help already lifted 6 to ×1.25; near-miss doubles 5 and keeps P(6) where help left it.
            var request = Request(new[] { 6, 6 }, new[] { YachtPointEnum.SIXES });
            double[] w = Run(request, out bool changed, incoming: new[] { 1, 1, 1, 1, 1, 1.25 });
            Assert.IsTrue(changed);
            Assert.AreEqual(1.25 / 6.25, Probability(w, 6), 1e-12);
            Assert.AreEqual(2 / 7.5, Probability(w, 5), 1e-12);
        }

        [Test] public void NearMiss_ResultAlwaysSafe()
        {
            var categories = new[]
            {
                YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES, YachtPointEnum.FOURS,
                YachtPointEnum.FIVES, YachtPointEnum.SIXES, YachtPointEnum.CHOICE, YachtPointEnum.FOURKIND,
                YachtPointEnum.FULLHOUSE, YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT, YachtPointEnum.YACHT,
            };
            var adjuster = new NearMissAdjuster(new DdaTuning());
            int changedCount = 0;

            for (int seed = 0; seed < 200; seed++)
            {
                var rng = new Random(seed);
                var held = new int[rng.Next(1, 5)];
                for (int i = 0; i < held.Length; i++)
                    held[i] = rng.Next(1, 7);

                // One open category, so a fitting hold gives exactly one candidate.
                var open = new[] { categories[rng.Next(categories.Length)] };
                var request = Request(held, open, rng.Next(-40, 41), rerollsRemaining: rng.Next(1, 4));

                var resolved = new List<int>();
                for (int d = 0; d < request.RollingFaceValues.Count; d++)
                {
                    var weights = Uniform(6);
                    int[] soFar = resolved.ToArray();
                    if (adjuster.Adjust(request, d, soFar, weights))
                        changedCount++;

                    var gains = new List<double[]>();
                    foreach (YachtPointEnum c in IntentReader.Candidates(held, open))
                        gains.Add(FaceUsefulness.Gains(request, d, soFar, c));
                    string where = $"seed {seed} die {d}: held [{string.Join(",", held)}] open {open[0]}";
                    Assert.IsTrue(PlayerSafety.IsSafe(Uniform(6), weights, gains), where);

                    resolved.Add(rng.Next(1, 7));
                }
            }

            Assert.Greater(changedCount, 0, "the random cases should exercise near-miss");
        }
    }
}
