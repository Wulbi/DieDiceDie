using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Shop.Offers;
using DieDiceDie.Sim;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class SimThesisDataTests
    {
        static List<RunRecord> Runs(string condition, string policy, int count, SimBand[] bands = null)
        {
            var runs = new List<RunRecord>(count);
            for (int i = 0; i < count; i++)
            {
                runs.Add(RunSimulator.Run(SimThesisDataGenerators.Setup(condition, SimThesisDataGenerators.EvBotName,
                    policy, SimThesisDataGenerators.FirstSeed + i, bands)));
            }

            return runs;
        }

        /// <summary>The default Standard band for every duel: keeps long shopping runs cheap (no big Null dice).</summary>
        static SimBand[] StandardOnly()
        {
            SimBand b = SimBands.Default()[0];
            b.MinDuel = 1;
            b.MaxDuel = 5;
            return new[] { b };
        }

        static IEnumerable<string> AllCsv(IReadOnlyList<ConditionSummary> s)
        {
            var writers = new Action<TextWriter, IEnumerable<ConditionSummary>>[]
            {
                SimCsv.WriteSummary, SimCsv.WriteDuelCurve, SimCsv.WriteScoreGapHistogram, SimCsv.WriteBotComparison,
                SimCsv.WriteShopCredits,
            };
            foreach (var write in writers)
            {
                var sw = new StringWriter();
                write(sw, s);
                yield return sw.ToString();
            }
        }

        [Test] public void Summary_CountsMatchRuns()
        {
            List<RunRecord> runs = Runs("none", SimThesisDataGenerators.NoShopPolicyName, 50);
            ConditionSummary s = SimMetrics.Summarize("none", runs);

            Assert.AreEqual(50, s.Runs);
            Assert.AreEqual(runs.Sum(r => r.Duels.Count), s.Duels);
            Assert.AreEqual(s.Duels, s.ByDuel.Sum(d => d.Games), "every duel lands in its duel number");
            foreach (DuelNumberStats d in s.ByDuel)
                Assert.AreEqual(d.Games, d.Wins + d.Ties + d.Losses, $"duel {d.Duel}");
            Assert.AreEqual(50, s.ByDuel[0].Reached, "every run reaches duel 1");
            Assert.AreEqual(runs.Count(r => r.Cleared), s.Cleared);
            Assert.AreEqual(runs.Count(r => r.Cleared), s.ByDuel[4].Wins, "clearing = winning duel 5");
            Assert.AreEqual(s.Duels, s.ScoreGapBins.Values.Sum());
            Assert.AreEqual(runs.Sum(r => r.Duels.Sum(d => d.DdaStrengths.Count)), s.DdaTurns);
            Assert.AreEqual(runs.Sum(r => r.CreditsLeftPerVisit.Count), s.ByVisit[0].Visits);
        }

        [Test] public void Summary_NoneHasZeroAdjustment()
        {
            ConditionSummary none = SimMetrics.Summarize("none", Runs("none", SimThesisDataGenerators.NoShopPolicyName, 10));

            Assert.That(none.PlayerDice, Is.GreaterThan(0));
            Assert.That(none.NullDice, Is.GreaterThan(0));
            Assert.AreEqual(0.0, none.PlayerProbDiffMean);
            Assert.AreEqual(0.0, none.NullProbDiffMean);
            Assert.AreEqual(0.0, none.PlayerProbDiffMax);
            Assert.AreEqual(0.0, none.NullProbDiffMax);
            Assert.AreEqual(0, none.PlayerDiceAdjusted + none.NullDiceAdjusted);
            Assert.AreEqual(0, none.NearMissApplied + none.NearMissNoOp);
            Assert.AreEqual(none.CandidateSuccessProbBase, none.CandidateSuccessProbFinal, "uniform before and after");

            // The same metric does see adjustment when it is on.
            ConditionSummary all = SimMetrics.Summarize("all", Runs("all", SimThesisDataGenerators.NoShopPolicyName, 10));
            Assert.That(all.PlayerProbDiffMax + all.NullProbDiffMax, Is.GreaterThan(0));
        }

        [Test] public void Simulate_MatchesSummarize_AnyThreadCount()
        {
            // Parallel runs, tallied per run and added in seed order, give the same numbers as a plain summary.
            const string condition = "nearmiss";
            SimBand[] bands = StandardOnly();
            List<RunRecord> runs = Runs(condition, SimThesisDataGenerators.FollowPolicyName, 4, bands);
            ConditionSummary plain = SimMetrics.Summarize(condition, runs, SimThesisDataGenerators.EvBotName,
                SimThesisDataGenerators.FollowPolicyName, "none");
            ConditionSummary parallel = SimMetrics.Simulate(condition, SimThesisDataGenerators.EvBotName,
                SimThesisDataGenerators.FollowPolicyName, "none", 4, SimThesisDataGenerators.FirstSeed,
                seed => SimThesisDataGenerators.Setup(condition, SimThesisDataGenerators.EvBotName,
                    SimThesisDataGenerators.FollowPolicyName, seed, bands), maxThreads: 3);

            CollectionAssert.AreEqual(AllCsv(new[] { plain }).ToList(), AllCsv(new[] { parallel }).ToList());
            Assert.That(plain.NearMissApplied, Is.GreaterThan(0), "near-miss should act in its condition");
            Assert.That(plain.NearMissFailedDice, Is.GreaterThan(0));
            Assert.That(plain.ByVisit[0].Uses, Is.GreaterThan(0), "the follow policy should shop");
        }

        [Test] public void Tally_HandBuiltRun()
        {
            var run = new RunRecord { Cleared = false, ReachedDuel = 3 };
            // Not a real run (a loss would end it); only the bookkeeping matters here.
            run.Duels.Add(new DuelRecord { Duel = 1, PlayerTotal = 40, NullTotal = 43, Outcome = -1, DdaStrengths = { 0, -0.25 } });
            run.Duels.Add(new DuelRecord { Duel = 2, PlayerTotal = 50, NullTotal = 50, Outcome = 0, DdaStrengths = { 0.3 } });
            run.Duels.Add(new DuelRecord { Duel = 2, PlayerTotal = 57, NullTotal = 50, Outcome = 1, DdaStrengths = { 1.0 } });
            run.Duels.Add(new DuelRecord { Duel = 3, PlayerTotal = 30, NullTotal = 45, Outcome = -1 });

            run.ShopEvents.Add(new ShopEvent { Machine = ShopMachineKind.Gacha, Visit = 1, Cost = 12 });
            run.ShopEvents.Add(new ShopEvent { Machine = ShopMachineKind.Printer, Visit = 1, Cost = 10 });
            run.ShopEvents.Add(new ShopEvent { Machine = ShopMachineKind.Gacha, Visit = 2, Cost = 12 });
            run.CreditsLeftPerVisit.AddRange(new[] { 5, 0 });
            var flat = SimShop.AllCategories.ToDictionary(c => c, c => 1.0);
            var raised = SimShop.AllCategories.ToDictionary(c => c, c => c == YachtPointEnum.YACHT ? 3.0 : 1.0);
            run.WeightsPerVisit.Add(flat);
            run.WeightsPerVisit.Add(raised);

            ConditionSummary s = SimMetrics.Tally(run);

            Assert.AreEqual(1, s.Runs);
            Assert.AreEqual(3, s.ReachedDuelSum);
            CollectionAssert.AreEqual(new[] { 1L, 2L, 1L, 0L, 0L }, s.ByDuel.Select(d => d.Games).ToArray());
            Assert.AreEqual(1, s.ByDuel[1].Ties);
            Assert.AreEqual(0.0, s.ByDuel[0].WinRate);
            Assert.AreEqual(1.0, s.ByDuel[1].WinRate, "a tie is replayed, not a lost duel");
            Assert.AreEqual(1, s.ByDuel[1].Reached);
            Assert.AreEqual(0.0, s.ByDuel[2].WinRate);
            Assert.IsNaN(s.ByDuel[3].WinRate);

            // Gaps −3, 0, 7, −15 → bins −5, 0, 5, −15.
            CollectionAssert.AreEqual(new Dictionary<int, long> { { -15, 1 }, { -5, 1 }, { 0, 1 }, { 5, 1 } }, s.ScoreGapBins);

            // DDA 0, −0.25, 0.3, 1.0 → zero / (0, .25] / (.25, .5] / (.75, 1]; one behind, two ahead.
            Assert.AreEqual(4, s.DdaTurns);
            CollectionAssert.AreEqual(new[] { 1L, 1L, 1L, 0L, 1L }, s.DdaBins);
            Assert.AreEqual(1, s.DdaBehindTurns);
            Assert.AreEqual(2, s.DdaAheadTurns);
            Assert.AreEqual(1.55 / 4, s.DdaAbsMean, 1e-12);

            VisitStats all = s.ByVisit[0];
            Assert.AreEqual(2, all.Visits);
            Assert.AreEqual(1.5, all.UsesPerVisit);
            Assert.AreEqual(2.5, all.CreditsLeftMean);
            Assert.AreEqual(0.5, all.CreditsLeftShare);
            Assert.AreEqual(0.5, all.StrategyShare);
            Assert.AreEqual(2.0, all.MaxWeightMean);
            Assert.AreEqual(24.0 / 34, all.MachineSpendShare(Array.IndexOf(VisitStats.Machines, ShopMachineKind.Gacha)), 1e-12);
            Assert.AreEqual(2, s.ByVisit[1].Uses);
            Assert.AreEqual(1, s.ByVisit[2].Uses);
            Assert.AreEqual(3.0, s.ByVisit[2].WeightMean(SimShop.AllCategories.ToList().IndexOf(YachtPointEnum.YACHT)));
        }

        [Test] public void Csv_RowsMatchHeaders_ConditionNamesAsInGameLogs()
        {
            ConditionSummary s = SimMetrics.Summarize("dda", Runs("dda", SimThesisDataGenerators.NoShopPolicyName, 3),
                SimThesisDataGenerators.EvBotName, SimThesisDataGenerators.NoShopPolicyName, "none");
            List<string> first = AllCsv(new[] { s }).ToList();

            CollectionAssert.AreEqual(first, AllCsv(new[] { s }).ToList(), "same summary → same text");
            foreach (string csv in first)
            {
                string[] lines = csv.Split('\n');
                Assert.AreEqual(string.Empty, lines[lines.Length - 1], "ends with a line break");
                int columns = lines[0].Split(',').Length;
                Assert.That(lines.Length, Is.GreaterThan(2), lines[0]);
                for (int i = 1; i < lines.Length - 1; i++)
                {
                    string[] cells = lines[i].Split(',');
                    Assert.AreEqual(columns, cells.Length, lines[i]);
                    CollectionAssert.Contains(RollConditions.Names, cells[0]);
                    Assert.AreEqual("dda,ev,noshop,none", string.Join(",", cells.Take(4)), lines[i]);
                }
            }
        }
    }
}
