using System;
using System.Collections.Generic;
using DieDiceDie.Decision;
using DieDiceDie.Rolls;
using DieDiceDie.Score;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class NullTurnPlannerTests
    {
        static readonly YachtPointEnum[] Cats =
        {
            YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
            YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES
        };

        static NullTurnResult Run(int seed, double tolerance, List<RollResolution> rolls)
        {
            var faces = new List<int[]>();
            for (int i = 0; i < 5; i++)
                faces.Add(new[] { 1, 2, 3, 4, 5, 6 });
            var input = new NullTurnInput
            {
                Faces = faces, Categories = Cats, Sheet = new ScorecardState(Cats.Length), RerollLimit = 2,
                State = new RollState(1, 1, 2, 0, 0), Tolerance = tolerance
            };
            return NullTurnPlanner.Plan(input, new ExpectedValueEngine(ScoreFunctions.Plain()),
                RollResolver.Uniform(), new Random(seed), rolls);
        }

        [Test] public void Plan_ZeroTolerance_NeverSubOptimal()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var r = Run(seed, 0, new List<RollResolution>());
                Assert.AreEqual(0, r.SubOptimalDecisions, $"seed {seed}");
                Assert.AreEqual(0, r.EvLoss, 1e-9, $"seed {seed}");
            }
        }

        [Test] public void Plan_HugeTolerance_StopsImmediately()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var rolls = new List<RollResolution>();
                var r = Run(seed, 1000, rolls);
                Assert.AreEqual(0, r.RerollsUsed, $"seed {seed}");
                Assert.AreEqual(1, rolls.Count, $"seed {seed}");
            }
        }

        [Test] public void Plan_NegativeTolerance_ActsAsZero()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                var r = Run(seed, -5, new List<RollResolution>());
                Assert.AreEqual(0, r.SubOptimalDecisions, $"seed {seed}");
            }
        }

        [Test] public void Plan_EveryChoiceWithinTolerance()
        {
            int slackUsed = 0;
            for (int seed = 0; seed < 50; seed++)
            {
                var r = Run(seed, 2, new List<RollResolution>());
                slackUsed += r.SubOptimalDecisions;
                Assert.LessOrEqual(r.EvLoss, r.Decisions * 2 + 1e-9, $"seed {seed}");
                Assert.AreEqual(r.Decisions, r.DecisionLosses.Count);
                foreach (double loss in r.DecisionLosses)
                    Assert.LessOrEqual(loss, 2 + 1e-9, $"seed {seed}");
            }

            Assert.Greater(slackUsed, 0, "tolerance 2 never produced a sub-optimal choice");
        }

        [Test] public void Plan_LogsOneRollPerLogicalRoll()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var rolls = new List<RollResolution>();
                var r = Run(seed, 2, rolls);
                Assert.AreEqual(1 + r.RerollsUsed, rolls.Count, $"seed {seed}");
                for (int k = 1; k <= rolls.Count; k++)
                    Assert.AreEqual(3 - k + 1, rolls[k - 1].Request.State.RerollsRemaining, $"seed {seed} roll {k}");
            }
        }

        [Test] public void Plan_SameSeedSameResult()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var a = Run(seed, 2, new List<RollResolution>());
                var b = Run(seed, 2, new List<RollResolution>());
                CollectionAssert.AreEqual(a.Faces, b.Faces, $"seed {seed}");
                Assert.AreEqual(a.RerollsUsed, b.RerollsUsed);
                Assert.AreEqual(a.Slot, b.Slot);
                Assert.AreEqual(a.Score, b.Score);
                CollectionAssert.AreEqual(a.DecisionLosses, b.DecisionLosses);
            }
        }
    }
}
