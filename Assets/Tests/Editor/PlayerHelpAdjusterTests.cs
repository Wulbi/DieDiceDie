using System;
using System.Collections.Generic;
using DieDiceDie.Decision;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class PlayerHelpAdjusterTests
    {
        static int[] D6 => new[] { 1, 2, 3, 4, 5, 6 };

        static int[][] Rolling(int count)
        {
            var dice = new int[count][];
            for (int i = 0; i < count; i++)
                dice[i] = D6;
            return dice;
        }

        // gap = player total − Null total; negative means the player is behind.
        static RollRequest Request(int[] held, YachtPointEnum[] open, int gap, int[][] rolling = null,
            RollActor actor = RollActor.Player, int rerollsRemaining = 1, bool withIntent = true)
        {
            int playerTotal = Math.Max(0, gap);
            int opponentTotal = Math.Max(0, -gap);
            var intent = withIntent ? new RollIntent(open, new ExpectedValueEngine(ScoreFunctions.Plain())) : null;
            return new RollRequest(actor, rolling ?? Rolling(5 - held.Length), held,
                new RollState(1, 1, rerollsRemaining, playerTotal, opponentTotal), intent);
        }

        static double[] Uniform(int n)
        {
            var w = new double[n];
            for (int i = 0; i < n; i++)
                w[i] = 1.0;
            return w;
        }

        static double[] Run(RollRequest request, out bool changed, int dieIndex = 0, int[] resolvedSoFar = null)
        {
            var weights = Uniform(request.RollingFaceValues[dieIndex].Length);
            changed = new PlayerHelpAdjuster(new DdaTuning()).Adjust(request, dieIndex, resolvedSoFar ?? new int[0], weights);
            return weights;
        }

        static double Probability(double[] w, int f)
        {
            double sum = 0;
            foreach (double x in w)
                sum += x;
            return w[f] / sum;
        }

        [Test] public void Help_SixesBehindFull_SixIsTwentyPercent()
        {
            // held 6,6, only Sixes open, 30 behind (s = 1), three dice rolling: face 6 gets ×1.25 → 1.25 / 6.25.
            var request = Request(new[] { 6, 6 }, new[] { YachtPointEnum.SIXES }, -30);
            Assert.AreEqual(3, request.RollingFaceValues.Count);
            for (int d = 0; d < 3; d++)
            {
                double[] w = Run(request, out bool changed, d, new int[d]);
                Assert.IsTrue(changed, $"die {d}");
                Assert.AreEqual(1.25 / 6.25, Probability(w, 5), 1e-12, $"die {d}");
                for (int f = 0; f < 5; f++)
                    Assert.AreEqual(1.0, w[f], 1e-12, $"die {d} face {f + 1}");
            }
        }

        [Test] public void Help_NotBehind_NoChange()
        {
            foreach (int gap in new[] { 0, 30 })
            {
                double[] w = Run(Request(new[] { 6, 6 }, new[] { YachtPointEnum.SIXES }, gap), out bool changed);
                Assert.IsFalse(changed, $"gap {gap}");
                CollectionAssert.AreEqual(Uniform(6), w, $"gap {gap}");
            }
        }

        [Test] public void Help_NoCandidates_NoChange()
        {
            // held 1,6 fits no open category (Sixes needs every held die to be 6).
            double[] w = Run(Request(new[] { 1, 6 }, new[] { YachtPointEnum.SIXES }, -30), out bool changed);
            Assert.IsFalse(changed);
            CollectionAssert.AreEqual(Uniform(6), w);
        }

        [Test] public void Help_DuplicateFaceValues_ShareBoost()
        {
            int[] pencilled = { 6, 6, 6, 6, 6, 1 };
            var request = Request(new[] { 6, 6 }, new[] { YachtPointEnum.SIXES }, -30, new[] { pencilled, D6, D6 });
            double[] w = Run(request, out bool changed);
            Assert.IsTrue(changed);
            for (int f = 1; f < 5; f++)
                Assert.AreEqual(w[0], w[f], 1e-12, $"face index {f}");
            Assert.Greater(w[0], w[5]);
        }

        [Test] public void Help_OpponentRoll_Ignored()
        {
            var request = Request(new[] { 6, 6 }, new[] { YachtPointEnum.SIXES }, -30, actor: RollActor.Opponent);
            double[] w = Run(request, out bool changed);
            Assert.IsFalse(changed);
            CollectionAssert.AreEqual(Uniform(6), w);
        }

        // Extra edges: no intent means no help; multi-candidate cases are checked against expected scores
        // computed straight from the engine (not via PlayerSafety).

        [Test] public void Help_NoIntent_NoChange()
        {
            var request = Request(new[] { 6, 6 }, new[] { YachtPointEnum.SIXES }, -30, withIntent: false);
            double[] w = Run(request, out bool changed);
            Assert.IsFalse(changed);
            CollectionAssert.AreEqual(Uniform(6), w);
        }

        [Test] public void Help_TwoThreeHeld_BoostsWithoutLoweringAnyCandidate()
        {
            // held 2,3 with Full House and both straights open: 3, 4 and 5 are each some candidate's best face
            // (×1.25), 6 helps none (×1). The boost passes every check, so it applies in full.
            var open = new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT, YachtPointEnum.FULLHOUSE };
            var request = Request(new[] { 2, 3 }, open, -30, rerollsRemaining: 2);
            double[] w = Run(request, out bool changed);

            Assert.IsTrue(changed);
            for (int f = 2; f <= 4; f++)
                Assert.AreEqual(1.25, w[f], 1e-12, $"face {f + 1}");
            Assert.AreEqual(1.0, w[5], 1e-12, "face 6");

            foreach (YachtPointEnum c in open)
            {
                double[] given = Conditionals(request, 0, new int[0], c);
                Assert.GreaterOrEqual(Weighted(given, w), Weighted(given, Uniform(6)) - 1e-9, c.ToString());
            }
        }

        [Test] public void Help_BoostWouldLowerFullHouseExpectation_NoChange()
        {
            // held 1, Full House and large straight open, the first rolling die already showed 3. Full help
            // would raise both candidates' success probability and expected usefulness, yet lower Full
            // House's expected score (its faces 2, 4, 5, 6 lose). No smaller scale fixes that, so: no-op.
            var open = new[] { YachtPointEnum.FULLHOUSE, YachtPointEnum.LSTRAIGHT };
            var request = Request(new[] { 1 }, open, -30, rerollsRemaining: 2);
            int[] soFar = { 3 };

            double[] w = Run(request, out bool changed, 1, soFar);
            Assert.IsFalse(changed);
            CollectionAssert.AreEqual(Uniform(6), w);

            // The boost the adjuster declined, rebuilt from the spec formula, does hurt Full House.
            var v = new double[6];
            var positive = new List<double[]>();
            foreach (YachtPointEnum c in open)
            {
                double[] u = FaceUsefulness.For(request, 1, soFar, c);
                positive.Add(u);
                double max = 0;
                foreach (double x in u) max = Math.Max(max, x);
                for (int f = 0; f < 6; f++) v[f] = Math.Max(v[f], u[f] / max);
            }

            var boosted = new double[6];
            for (int f = 0; f < 6; f++) boosted[f] = 1 + 0.25 * v[f];
            Assert.IsTrue(PlayerSafety.IsSafe(Uniform(6), boosted, positive), "positive-part checks alone pass");
            double[] fullHouse = Conditionals(request, 1, soFar, YachtPointEnum.FULLHOUSE);
            Assert.Less(Weighted(fullHouse, boosted), Weighted(fullHouse, Uniform(6)) - 1e-6);
        }

        [Test] public void Help_ResultAlwaysSafe()
        {
            var categories = new[]
            {
                YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES, YachtPointEnum.FOURS,
                YachtPointEnum.FIVES, YachtPointEnum.SIXES, YachtPointEnum.CHOICE, YachtPointEnum.FOURKIND,
                YachtPointEnum.FULLHOUSE, YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT, YachtPointEnum.YACHT,
            };
            var adjuster = new PlayerHelpAdjuster(new DdaTuning());
            int changedCount = 0;

            for (int seed = 0; seed < 200; seed++)
            {
                var rng = new Random(seed);
                var held = new int[rng.Next(1, 5)];
                for (int i = 0; i < held.Length; i++)
                    held[i] = rng.Next(1, 7);

                var open = new List<YachtPointEnum>();
                foreach (YachtPointEnum c in categories)
                {
                    if (rng.NextDouble() < 0.4)
                        open.Add(c);
                }
                if (open.Count == 0)
                    open.Add(categories[rng.Next(categories.Length)]);

                int gap = -rng.Next(6, 41);
                var request = Request(held, open.ToArray(), gap, rerollsRemaining: rng.Next(1, 4));

                var resolved = new List<int>();
                for (int d = 0; d < request.RollingFaceValues.Count; d++)
                {
                    var weights = Uniform(6);
                    int[] soFar = resolved.ToArray();
                    if (adjuster.Adjust(request, d, soFar, weights))
                        changedCount++;
                    string where = $"seed {seed} die {d}: held [{string.Join(",", held)}] open [{string.Join(",", open)}]";
                    Assert.IsTrue(PlayerSafety.IsSafe(Uniform(6), weights, GainsList(request, d, soFar)), where);

                    // Independent check (c) for one candidate: its expected score straight from the engine.
                    List<YachtPointEnum> candidates = IntentReader.Candidates(held, open);
                    if (candidates.Count > 0)
                    {
                        double[] given = Conditionals(request, d, soFar, candidates[0]);
                        Assert.GreaterOrEqual(Weighted(given, weights), Weighted(given, Uniform(6)) - 1e-9, where);
                    }

                    resolved.Add(rng.Next(1, 7));
                }
            }

            Assert.Greater(changedCount, 0, "the random cases should exercise the boost");
        }

        static List<double[]> GainsList(RollRequest request, int dieIndex, int[] resolvedSoFar)
        {
            var list = new List<double[]>();
            foreach (YachtPointEnum c in IntentReader.Candidates(request.FixedValues, request.Intent.OpenCategories))
                list.Add(FaceUsefulness.Gains(request, dieIndex, resolvedSoFar, c));
            return list;
        }

        /// <summary>E[c | rolling die dieIndex shows face f] per face index, straight from the engine.</summary>
        static double[] Conditionals(RollRequest request, int dieIndex, int[] resolvedSoFar, YachtPointEnum c)
        {
            IReadOnlyList<int> held = request.FixedValues;
            IReadOnlyList<int[]> rolling = request.RollingFaceValues;
            var faces = new List<int[]>();
            var known = new List<int?>();
            foreach (int h in held)
            {
                faces.Add(new[] { h });
                known.Add(h);
            }

            for (int d = 0; d < rolling.Count; d++)
            {
                faces.Add(rolling[d]);
                known.Add(d < resolvedSoFar.Length ? resolvedSoFar[d] : (int?)null);
            }

            int self = held.Count + dieIndex;
            int rerollsLeft = Math.Max(0, request.State.RerollsRemaining - 1);
            var given = new double[rolling[dieIndex].Length];
            for (int f = 0; f < given.Length; f++)
            {
                known[self] = rolling[dieIndex][f];
                given[f] = request.Intent.Engine.CategoryExpectation(c, faces, known, rerollsLeft);
            }

            return given;
        }

        static double Weighted(double[] given, double[] w)
        {
            double sum = 0, acc = 0;
            for (int f = 0; f < w.Length; f++)
            {
                sum += w[f];
                acc += w[f] * given[f];
            }

            return acc / sum;
        }
    }
}
