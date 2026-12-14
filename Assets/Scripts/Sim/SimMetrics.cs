using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DieDiceDie.Growth;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Shop.Offers;
using DieDiceDie.Stickers;
using GameLogic.Enum;

namespace DieDiceDie.Sim
{
    /// <summary>Outcomes of one duel number over many runs (tie rematches counted as games of the same number).</summary>
    public sealed class DuelNumberStats
    {
        public int Duel;
        /// <summary>Duels played with this number, rematches included.</summary>
        public long Games, Wins, Ties, Losses;
        public long PlayerTotalSum, NullTotalSum;

        /// <summary>Runs that reached this duel number: every reached number ends in a win or a loss (ties rematch).</summary>
        public long Reached => Wins + Losses;

        /// <summary>P(the player wins this duel number | reached it) = wins / (wins + losses); NaN when never reached.</summary>
        public double WinRate => SimMetrics.Ratio(Wins, Wins + Losses);

        public double MeanPlayerTotal => SimMetrics.Ratio(PlayerTotalSum, Games);
        public double MeanNullTotal => SimMetrics.Ratio(NullTotalSum, Games);

        internal void Add(DuelNumberStats o)
        {
            Games += o.Games;
            Wins += o.Wins;
            Ties += o.Ties;
            Losses += o.Losses;
            PlayerTotalSum += o.PlayerTotalSum;
            NullTotalSum += o.NullTotalSum;
        }
    }

    /// <summary>Shop visits with one visit number (or all visits when <see cref="Visit"/> is 0).</summary>
    public sealed class VisitStats
    {
        public static readonly ShopMachineKind[] Machines =
        {
            ShopMachineKind.Gacha, ShopMachineKind.NumberPencil, ShopMachineKind.SpecialPencil,
            ShopMachineKind.FacePencil, ShopMachineKind.Printer,
        };

        /// <summary>Visit number = the duel just won (1..4); 0 = every visit.</summary>
        public int Visit;
        public long Visits, Uses, VisitsWithCreditsLeft, VisitsWithStrategy;
        public long CreditsLeftSum;
        /// <summary>Σ over visits of the largest W at the visit's end (fixed point, <see cref="SimMetrics.FixedScale"/>).</summary>
        public long MaxWeightSum;
        /// <summary>Per <see cref="Machines"/> entry: uses (free ones included) and credits spent.</summary>
        public readonly long[] MachineUses = new long[Machines.Length], MachineSpend = new long[Machines.Length];
        /// <summary>Per <see cref="SimShop.AllCategories"/> entry: Σ over visits of W at the visit's end (fixed point).</summary>
        public readonly long[] WeightSums = new long[SimShop.AllCategories.Count];

        public double UsesPerVisit => SimMetrics.Ratio(Uses, Visits);
        public double CreditsLeftMean => SimMetrics.Ratio(CreditsLeftSum, Visits);
        public double CreditsLeftShare => SimMetrics.Ratio(VisitsWithCreditsLeft, Visits);
        public double StrategyShare => SimMetrics.Ratio(VisitsWithStrategy, Visits);
        public double MaxWeightMean => SimMetrics.FixedMean(MaxWeightSum, Visits);
        public long Spend => Sum(MachineSpend);

        public double MachineUsesPerVisit(int machine) => SimMetrics.Ratio(MachineUses[machine], Visits);
        public double MachineSpendShare(int machine) => SimMetrics.Ratio(MachineSpend[machine], Spend);
        public double WeightMean(int category) => SimMetrics.FixedMean(WeightSums[category], Visits);

        internal void Add(VisitStats o)
        {
            Visits += o.Visits;
            Uses += o.Uses;
            VisitsWithCreditsLeft += o.VisitsWithCreditsLeft;
            VisitsWithStrategy += o.VisitsWithStrategy;
            CreditsLeftSum += o.CreditsLeftSum;
            MaxWeightSum += o.MaxWeightSum;
            for (int m = 0; m < MachineUses.Length; m++)
            {
                MachineUses[m] += o.MachineUses[m];
                MachineSpend[m] += o.MachineSpend[m];
            }

            for (int c = 0; c < WeightSums.Length; c++)
                WeightSums[c] += o.WeightSums[c];
        }

        static long Sum(long[] values)
        {
            long total = 0;
            foreach (long v in values)
                total += v;
            return total;
        }
    }

    /// <summary>
    /// Spec §5.6 metrics of one simulated configuration: raw counts and sums plus derived rates (see
    /// docs/thesis/data/README.md). Every sum is an integer — fractional values are kept in fixed point
    /// (<see cref="SimMetrics.FixedScale"/>) — so <see cref="Add"/> is exact and order-free: summaries of the same runs
    /// give identical numbers however they were split into batches or threads. Maxima are order-free too.
    /// </summary>
    public sealed class ConditionSummary
    {
        public const int ScoreGapBinWidth = 5;
        /// <summary>DDA |S| bins: S = 0, then (0, 0.25], (0.25, 0.5], (0.5, 0.75], (0.75, 1].</summary>
        public const int DdaBinCount = 5;

        /// <summary>Roll condition (a <see cref="RollConditions.Names"/> entry).</summary>
        public string Condition = string.Empty;
        public string Bot = string.Empty, Policy = string.Empty;
        /// <summary>Offer modules of the shop (<see cref="OfferTuning.ConditionName"/>).</summary>
        public string ShopCondition = string.Empty;

        public long Runs, Cleared, ReachedDuelSum;
        public long Duels;
        /// <summary>Index 0 = duel 1.</summary>
        public readonly DuelNumberStats[] ByDuel = NewDuelStats();
        /// <summary>Final score gap (player − Null) of every duel, by bin: key = lower bound (multiple of 5), value = duels.</summary>
        public readonly SortedDictionary<int, long> ScoreGapBins = new SortedDictionary<int, long>();
        public long ScoreGapSum;

        // Roll adjustment: per die, the largest |final − base| over its faces (sums in fixed point).
        public long PlayerDice, PlayerDiceAdjusted, NullDice, NullDiceAdjusted;
        public long PlayerProbDiffSum, NullProbDiffSum;
        public double PlayerProbDiffMax, NullProbDiffMax;

        /// <summary>Near-miss Adjust calls that applied / were refused as unsafe (DuelRecord counts).</summary>
        public long NearMissApplied, NearMissNoOp;
        /// <summary>
        /// Player dice rolled with exactly one candidate whose face roles have an "almost" set A
        /// (<see cref="NearMissAdjuster.TryFaceRoles"/>) and that missed S; of them, how many showed an A value.
        /// </summary>
        public long NearMissFailedDice, NearMissAlmostDice;

        /// <summary>
        /// Player dice rolled with exactly one candidate that some face helps: realized successes (the shown face has
        /// gain &gt; 0 for the candidate) and Σ of the success probability before / after adjustment (fixed point).
        /// </summary>
        public long CandidateDice, CandidateSuccesses;
        public long CandidateSuccessProbBaseSum, CandidateSuccessProbFinalSum;

        /// <summary>
        /// DDA reading of each Null turn: the turn-start reading, both sides at t − 1 turns (kept in every condition);
        /// |S| sum in fixed point.
        /// </summary>
        public long DdaTurns, DdaBehindTurns, DdaAheadTurns;
        public long DdaAbsSum;
        public readonly long[] DdaBins = new long[DdaBinCount];

        public long NullDecisions, NullSubOptimal;
        /// <summary>Σ of Null's expected-score loss, fixed point.</summary>
        public long NullEvLoss;

        /// <summary>Index 0 = every visit, then visits 1..4.</summary>
        public readonly VisitStats[] ByVisit = NewVisitStats();

        public double ClearRate => SimMetrics.Ratio(Cleared, Runs);
        public double MeanReachedDuel => SimMetrics.Ratio(ReachedDuelSum, Runs);
        public double MeanScoreGap => SimMetrics.Ratio(ScoreGapSum, Duels);
        public double PlayerProbDiffMean => SimMetrics.FixedMean(PlayerProbDiffSum, PlayerDice);
        public double NullProbDiffMean => SimMetrics.FixedMean(NullProbDiffSum, NullDice);
        public double NearMissNoOpShare => SimMetrics.Ratio(NearMissNoOp, NearMissApplied + NearMissNoOp);
        public double NearMissAlmostShare => SimMetrics.Ratio(NearMissAlmostDice, NearMissFailedDice);
        public double CandidateSuccessRate => SimMetrics.Ratio(CandidateSuccesses, CandidateDice);
        public double CandidateSuccessProbBase => SimMetrics.FixedMean(CandidateSuccessProbBaseSum, CandidateDice);
        public double CandidateSuccessProbFinal => SimMetrics.FixedMean(CandidateSuccessProbFinalSum, CandidateDice);
        public double DdaZeroShare => SimMetrics.Ratio(DdaBins[0], DdaTurns);
        public double DdaBehindShare => SimMetrics.Ratio(DdaBehindTurns, DdaTurns);
        public double DdaAheadShare => SimMetrics.Ratio(DdaAheadTurns, DdaTurns);
        public double DdaAbsMean => SimMetrics.FixedMean(DdaAbsSum, DdaTurns);
        public double DdaBinShare(int bin) => SimMetrics.Ratio(DdaBins[bin], DdaTurns);
        public double NullSubOptimalRatio => SimMetrics.Ratio(NullSubOptimal, NullDecisions);
        public double NullEvLossPerSubOptimal => SimMetrics.FixedMean(NullEvLoss, NullSubOptimal);
        public double NullEvLossPerDuel => SimMetrics.FixedMean(NullEvLoss, Duels);

        /// <summary>Adds another summary's counts (its labels are ignored). Exact, so the order of additions does not matter.</summary>
        public void Add(ConditionSummary o)
        {
            if (o == null)
                throw new ArgumentNullException(nameof(o));

            Runs += o.Runs;
            Cleared += o.Cleared;
            ReachedDuelSum += o.ReachedDuelSum;
            Duels += o.Duels;
            for (int i = 0; i < ByDuel.Length; i++)
                ByDuel[i].Add(o.ByDuel[i]);
            foreach (KeyValuePair<int, long> bin in o.ScoreGapBins)
            {
                ScoreGapBins.TryGetValue(bin.Key, out long n);
                ScoreGapBins[bin.Key] = n + bin.Value;
            }

            ScoreGapSum += o.ScoreGapSum;

            PlayerDice += o.PlayerDice;
            PlayerDiceAdjusted += o.PlayerDiceAdjusted;
            NullDice += o.NullDice;
            NullDiceAdjusted += o.NullDiceAdjusted;
            PlayerProbDiffSum += o.PlayerProbDiffSum;
            NullProbDiffSum += o.NullProbDiffSum;
            PlayerProbDiffMax = Math.Max(PlayerProbDiffMax, o.PlayerProbDiffMax);
            NullProbDiffMax = Math.Max(NullProbDiffMax, o.NullProbDiffMax);

            NearMissApplied += o.NearMissApplied;
            NearMissNoOp += o.NearMissNoOp;
            NearMissFailedDice += o.NearMissFailedDice;
            NearMissAlmostDice += o.NearMissAlmostDice;
            CandidateDice += o.CandidateDice;
            CandidateSuccesses += o.CandidateSuccesses;
            CandidateSuccessProbBaseSum += o.CandidateSuccessProbBaseSum;
            CandidateSuccessProbFinalSum += o.CandidateSuccessProbFinalSum;

            DdaTurns += o.DdaTurns;
            DdaBehindTurns += o.DdaBehindTurns;
            DdaAheadTurns += o.DdaAheadTurns;
            DdaAbsSum += o.DdaAbsSum;
            for (int b = 0; b < DdaBins.Length; b++)
                DdaBins[b] += o.DdaBins[b];

            NullDecisions += o.NullDecisions;
            NullSubOptimal += o.NullSubOptimal;
            NullEvLoss += o.NullEvLoss;

            for (int v = 0; v < ByVisit.Length; v++)
                ByVisit[v].Add(o.ByVisit[v]);
        }

        static DuelNumberStats[] NewDuelStats()
        {
            var stats = new DuelNumberStats[RunProgress.DefaultDuelCount];
            for (int i = 0; i < stats.Length; i++)
                stats[i] = new DuelNumberStats { Duel = i + 1 };
            return stats;
        }

        static VisitStats[] NewVisitStats()
        {
            // Visits follow every won duel except the run-clearing one.
            var stats = new VisitStats[RunProgress.DefaultDuelCount];
            for (int i = 0; i < stats.Length; i++)
                stats[i] = new VisitStats { Visit = i };
            return stats;
        }
    }

    /// <summary>Turns simulated runs into the spec §5.6 metrics (<see cref="ConditionSummary"/>).</summary>
    public static class SimMetrics
    {
        // Probability changes below this are rounding, not adjustment.
        const double ProbTolerance = 1e-12;

        public static ConditionSummary Summarize(string condition, IReadOnlyList<RunRecord> runs) =>
            Summarize(condition, runs, string.Empty, string.Empty, string.Empty);

        public static ConditionSummary Summarize(string condition, IReadOnlyList<RunRecord> runs, string bot,
            string policy, string shopCondition)
        {
            if (runs == null)
                throw new ArgumentNullException(nameof(runs));

            ConditionSummary s = Labeled(condition, bot, policy, shopCondition);
            foreach (RunRecord r in runs)
                s.Add(Tally(r));
            return s;
        }

        /// <summary>
        /// Runs <paramref name="runs"/> simulations (seeds <paramref name="firstSeed"/>, +1, …) on several threads and
        /// summarizes them. Each run is tallied on its own and the tallies are added in seed order, so the result is
        /// the same as <see cref="Summarize(string, IReadOnlyList{RunRecord}, string, string, string)"/> over the same
        /// runs, whatever the thread count. <paramref name="setupForSeed"/> must build a fresh setup on every call
        /// (adjusters and bots keep per-run state) and set its Seed to the given seed.
        /// </summary>
        public static ConditionSummary Simulate(string condition, string bot, string policy, string shopCondition,
            int runs, int firstSeed, Func<int, RunSetup> setupForSeed, int maxThreads = 0)
        {
            if (setupForSeed == null)
                throw new ArgumentNullException(nameof(setupForSeed));
            if (runs < 0)
                throw new ArgumentOutOfRangeException(nameof(runs));

            var tallies = new ConditionSummary[runs];
            var options = new ParallelOptions
            {
                MaxDegreeOfParallelism = maxThreads > 0 ? maxThreads : Math.Max(1, Environment.ProcessorCount - 1),
            };
            StickerDatabase.Load()?.Warm(); // load and index the stickers here, not on a worker thread
            Parallel.For(0, runs, options, i => tallies[i] = Tally(RunSimulator.Run(setupForSeed(firstSeed + i))));

            ConditionSummary s = Labeled(condition, bot, policy, shopCondition);
            foreach (ConditionSummary t in tallies)
                s.Add(t);
            return s;
        }

        /// <summary>One run's counts (Runs = 1, no labels).</summary>
        public static ConditionSummary Tally(RunRecord r)
        {
            if (r == null)
                throw new ArgumentNullException(nameof(r));

            var s = new ConditionSummary { Runs = 1, Cleared = r.Cleared ? 1 : 0, ReachedDuelSum = r.ReachedDuel };
            foreach (DuelRecord d in r.Duels)
                TallyDuel(s, d);
            TallyShop(s, r);
            return s;
        }

        /// <summary>
        /// Fractional sums are kept as integers in units of 1 / FixedScale, so adding them is exact and order-free.
        /// Each value is rounded to 1e-9 (far below the CSV's 6 decimals); 2^63 / 1e9 ≈ 9.2e9 leaves ample headroom.
        /// </summary>
        public const double FixedScale = 1e9;

        internal static long Fixed(double value) => (long)Math.Round(value * FixedScale, MidpointRounding.AwayFromZero);

        internal static double FixedMean(long fixedSum, long count) =>
            count > 0 ? fixedSum / FixedScale / count : double.NaN;

        internal static double Ratio(long a, long b) => b > 0 ? (double)a / b : double.NaN;

        static ConditionSummary Labeled(string condition, string bot, string policy, string shopCondition) =>
            new ConditionSummary
            {
                Condition = condition ?? string.Empty,
                Bot = bot ?? string.Empty,
                Policy = policy ?? string.Empty,
                ShopCondition = shopCondition ?? string.Empty,
            };

        static void TallyDuel(ConditionSummary s, DuelRecord d)
        {
            if (d.Duel < 1 || d.Duel > s.ByDuel.Length)
                throw new ArgumentException($"Duel number {d.Duel} is outside 1..{s.ByDuel.Length}.");

            s.Duels++;
            DuelNumberStats n = s.ByDuel[d.Duel - 1];
            n.Games++;
            if (d.Outcome > 0) n.Wins++;
            else if (d.Outcome < 0) n.Losses++;
            else n.Ties++;
            n.PlayerTotalSum += d.PlayerTotal;
            n.NullTotalSum += d.NullTotal;

            int gap = d.PlayerTotal - d.NullTotal;
            s.ScoreGapSum += gap;
            int bin = FloorDiv(gap, ConditionSummary.ScoreGapBinWidth) * ConditionSummary.ScoreGapBinWidth;
            s.ScoreGapBins.TryGetValue(bin, out long count);
            s.ScoreGapBins[bin] = count + 1;

            s.NearMissApplied += d.NearMissApplied;
            s.NearMissNoOp += d.NearMissNoOp;
            s.NullDecisions += d.NullDecisions;
            s.NullSubOptimal += d.NullSubOptimal;
            s.NullEvLoss += Fixed(d.NullEvLoss);

            foreach (double signed in d.DdaStrengths)
            {
                double abs = Math.Abs(signed);
                s.DdaTurns++;
                s.DdaAbsSum += Fixed(abs);
                if (signed < 0) s.DdaBehindTurns++;
                else if (signed > 0) s.DdaAheadTurns++;
                s.DdaBins[DdaBin(abs)]++;
            }

            foreach (RollResolution roll in d.Rolls)
                TallyRoll(s, roll);
        }

        static void TallyRoll(ConditionSummary s, RollResolution roll)
        {
            bool player = roll.Request.Actor == RollActor.Player;
            var resolvedSoFar = new List<int>(roll.Dice.Count);
            for (int i = 0; i < roll.Dice.Count; i++)
            {
                DieRollRecord die = roll.Dice[i];
                double diff = MaxProbDiff(die);
                bool adjusted = die.Modules != null && die.Modules.Length > 0;
                if (player)
                {
                    s.PlayerDice++;
                    if (adjusted) s.PlayerDiceAdjusted++;
                    s.PlayerProbDiffSum += Fixed(diff);
                    s.PlayerProbDiffMax = Math.Max(s.PlayerProbDiffMax, diff);
                    TallyIntent(s, roll.Request, i, resolvedSoFar, die);
                }
                else
                {
                    s.NullDice++;
                    if (adjusted) s.NullDiceAdjusted++;
                    s.NullProbDiffSum += Fixed(diff);
                    s.NullProbDiffMax = Math.Max(s.NullProbDiffMax, diff);
                }

                resolvedSoFar.Add(die.Value);
            }
        }

        /// <summary>Near-miss frequency and candidate success for a player die with exactly one candidate.</summary>
        static void TallyIntent(ConditionSummary s, RollRequest request, int dieIndex, List<int> resolvedSoFar, DieRollRecord die)
        {
            if (!NearMissAdjuster.TryFaceRoles(request, dieIndex, resolvedSoFar, out double[] gains,
                    out HashSet<int> useful, out HashSet<int> almost))
                return;

            s.CandidateDice++;
            if (gains[die.FaceIndex] > 0) s.CandidateSuccesses++;
            for (int f = 0; f < gains.Length; f++)
            {
                if (gains[f] > 0)
                {
                    s.CandidateSuccessProbBaseSum += Fixed(die.BaseProbabilities[f]);
                    s.CandidateSuccessProbFinalSum += Fixed(die.FinalProbabilities[f]);
                }
            }

            if (almost.Count == 0 || useful.Contains(die.Value))
                return;
            s.NearMissFailedDice++;
            if (almost.Contains(die.Value)) s.NearMissAlmostDice++;
        }

        static void TallyShop(ConditionSummary s, RunRecord r)
        {
            int visitCount = r.CreditsLeftPerVisit.Count;
            if (visitCount >= s.ByVisit.Length)
                throw new ArgumentException($"A run has {visitCount} shop visits; at most {s.ByVisit.Length - 1} fit.");

            for (int v = 0; v < visitCount; v++)
            {
                int credits = r.CreditsLeftPerVisit[v];
                Dictionary<YachtPointEnum, double> weights = r.WeightsPerVisit[v];
                foreach (VisitStats stats in new[] { s.ByVisit[0], s.ByVisit[v + 1] })
                {
                    stats.Visits++;
                    stats.CreditsLeftSum += credits;
                    if (credits > 0) stats.VisitsWithCreditsLeft++;

                    double max = double.MinValue;
                    bool strategy = false;
                    for (int c = 0; c < SimShop.AllCategories.Count; c++)
                    {
                        double w = weights[SimShop.AllCategories[c]];
                        stats.WeightSums[c] += Fixed(w);
                        max = Math.Max(max, w);
                        strategy |= w > 1.0;
                    }

                    stats.MaxWeightSum += Fixed(max);
                    if (strategy) stats.VisitsWithStrategy++;
                }
            }

            foreach (ShopEvent e in r.ShopEvents)
            {
                if (e.Visit < 1 || e.Visit > visitCount)
                    throw new ArgumentException($"A shop event has visit {e.Visit}, outside 1..{visitCount}.");
                int m = Array.IndexOf(VisitStats.Machines, e.Machine);
                foreach (VisitStats stats in new[] { s.ByVisit[0], s.ByVisit[e.Visit] })
                {
                    stats.Uses++;
                    stats.MachineUses[m]++;
                    stats.MachineSpend[m] += e.Cost;
                }
            }
        }

        static double MaxProbDiff(DieRollRecord die)
        {
            double max = 0;
            for (int f = 0; f < die.FinalProbabilities.Length; f++)
                max = Math.Max(max, Math.Abs(die.FinalProbabilities[f] - die.BaseProbabilities[f]));
            return max < ProbTolerance ? 0.0 : max;
        }

        static int DdaBin(double abs)
        {
            if (abs <= 0)
                return 0;
            int bin = (int)Math.Ceiling(abs * (ConditionSummary.DdaBinCount - 1));
            return Math.Min(Math.Max(bin, 1), ConditionSummary.DdaBinCount - 1);
        }

        static int FloorDiv(int a, int b) => (int)Math.Floor((double)a / b);
    }
}
