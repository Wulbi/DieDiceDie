using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DieDiceDie.Shop.Offers;

namespace DieDiceDie.Sim
{
    /// <summary>
    /// Thesis CSV files from <see cref="ConditionSummary"/> rows (docs/thesis/data/sim_*.csv; columns in the README).
    /// Invariant culture, '\n' line ends, rates as plain decimals, an empty cell where a rate has no denominator.
    /// Category names come from YachtScoreRules.GetLogName, condition names are the RollConditions.Names entries.
    /// </summary>
    public static class SimCsv
    {
        const string KeyHeader = "condition,bot,policy,shop_condition";

        public static void WriteSummary(TextWriter w, IEnumerable<ConditionSummary> summaries)
        {
            Check(w, summaries);
            Line(w, KeyHeader, "runs", "clear_rate", "mean_reached_duel", "duels", "mean_score_gap",
                "player_dice", "player_dice_adjusted", "player_prob_diff_mean", "player_prob_diff_max",
                "null_dice", "null_dice_adjusted", "null_prob_diff_mean", "null_prob_diff_max",
                "nearmiss_applied", "nearmiss_noop", "nearmiss_noop_share", "nearmiss_failed_dice", "nearmiss_almost_share",
                "candidate_dice", "candidate_success_rate", "candidate_success_prob_base", "candidate_success_prob_final",
                "dda_turns", "dda_zero_share", "dda_behind_share", "dda_ahead_share", "dda_abs_mean",
                "dda_share_0_25", "dda_share_25_50", "dda_share_50_75", "dda_share_75_100",
                "null_decisions", "null_suboptimal_ratio", "null_ev_loss_per_suboptimal", "null_ev_loss_per_duel",
                "visits", "uses_per_visit", "credits_left_mean", "credits_left_share");
            foreach (ConditionSummary s in summaries)
            {
                VisitStats all = s.ByVisit[0];
                Line(w, Key(s), N(s.Runs), R(s.ClearRate), R(s.MeanReachedDuel), N(s.Duels), R(s.MeanScoreGap),
                    N(s.PlayerDice), N(s.PlayerDiceAdjusted), R(s.PlayerProbDiffMean), R(s.PlayerProbDiffMax),
                    N(s.NullDice), N(s.NullDiceAdjusted), R(s.NullProbDiffMean), R(s.NullProbDiffMax),
                    N(s.NearMissApplied), N(s.NearMissNoOp), R(s.NearMissNoOpShare), N(s.NearMissFailedDice),
                    R(s.NearMissAlmostShare),
                    N(s.CandidateDice), R(s.CandidateSuccessRate), R(s.CandidateSuccessProbBase),
                    R(s.CandidateSuccessProbFinal),
                    N(s.DdaTurns), R(s.DdaZeroShare), R(s.DdaBehindShare), R(s.DdaAheadShare), R(s.DdaAbsMean),
                    R(s.DdaBinShare(1)), R(s.DdaBinShare(2)), R(s.DdaBinShare(3)), R(s.DdaBinShare(4)),
                    N(s.NullDecisions), R(s.NullSubOptimalRatio), R(s.NullEvLossPerSubOptimal), R(s.NullEvLossPerDuel),
                    N(all.Visits), R(all.UsesPerVisit), R(all.CreditsLeftMean), R(all.CreditsLeftShare));
            }
        }

        /// <summary>One row per summary and duel number: games (ties included), wins, ties, losses, win rate.</summary>
        public static void WriteDuelCurve(TextWriter w, IEnumerable<ConditionSummary> summaries)
        {
            Check(w, summaries);
            Line(w, KeyHeader, "duel", "reached", "games", "wins", "ties", "losses", "win_rate",
                "mean_player_total", "mean_null_total");
            foreach (ConditionSummary s in summaries)
            {
                foreach (DuelNumberStats d in s.ByDuel)
                {
                    Line(w, Key(s), N(d.Duel), N(d.Reached), N(d.Games), N(d.Wins), N(d.Ties), N(d.Losses),
                        R(d.WinRate), R(d.MeanPlayerTotal), R(d.MeanNullTotal));
                }
            }
        }

        /// <summary>Final score gap (player − Null) of every duel in 5-point bins, empty bins between filled ones included.</summary>
        public static void WriteScoreGapHistogram(TextWriter w, IEnumerable<ConditionSummary> summaries)
        {
            Check(w, summaries);
            Line(w, KeyHeader, "gap_from", "gap_to", "duels", "share");
            foreach (ConditionSummary s in summaries)
            {
                if (s.ScoreGapBins.Count == 0)
                    continue;
                int first = s.ScoreGapBins.Keys.First(), last = s.ScoreGapBins.Keys.Last();
                for (int bin = first; bin <= last; bin += ConditionSummary.ScoreGapBinWidth)
                {
                    s.ScoreGapBins.TryGetValue(bin, out long count);
                    Line(w, Key(s), N(bin), N(bin + ConditionSummary.ScoreGapBinWidth - 1), N(count),
                        R(SimMetrics.Ratio(count, s.Duels)));
                }
            }
        }

        /// <summary>Bot comparison: run-level results plus duel 1 (same band pool and starting loadout for every bot).</summary>
        public static void WriteBotComparison(TextWriter w, IEnumerable<ConditionSummary> summaries)
        {
            Check(w, summaries);
            Line(w, KeyHeader, "runs", "clear_rate", "mean_reached_duel", "duel1_win_rate", "duel1_mean_player_total",
                "duel1_mean_null_total", "duel1_mean_score_gap");
            foreach (ConditionSummary s in summaries)
            {
                DuelNumberStats d1 = s.ByDuel[0];
                Line(w, Key(s), N(s.Runs), R(s.ClearRate), R(s.MeanReachedDuel), R(d1.WinRate), R(d1.MeanPlayerTotal),
                    R(d1.MeanNullTotal), R(d1.MeanPlayerTotal - d1.MeanNullTotal));
            }
        }

        /// <summary>
        /// Shop credits and strategy weights by visit ("all", then 1..4): uses per visit, credits left at the visit's
        /// end, per machine uses per visit and share of the credits spent, and the mean W of every category.
        /// </summary>
        public static void WriteShopCredits(TextWriter w, IEnumerable<ConditionSummary> summaries)
        {
            Check(w, summaries);
            var header = new List<string>
            {
                KeyHeader, "visit", "visits", "uses_per_visit", "credits_left_mean", "credits_left_share", "spend_total",
                "strategy_share", "max_w_mean",
            };
            foreach (ShopMachineKind m in VisitStats.Machines)
                header.Add("uses_per_visit_" + MachineName(m));
            foreach (ShopMachineKind m in VisitStats.Machines)
                header.Add("spend_share_" + MachineName(m));
            foreach (var c in SimShop.AllCategories)
                header.Add("w_" + YachtScoreRules.GetLogName(c));
            Line(w, header.ToArray());

            foreach (ConditionSummary s in summaries)
            {
                foreach (VisitStats v in s.ByVisit)
                {
                    var row = new List<string>
                    {
                        Key(s), v.Visit == 0 ? "all" : N(v.Visit), N(v.Visits), R(v.UsesPerVisit), R(v.CreditsLeftMean),
                        R(v.CreditsLeftShare), N(v.Spend), R(v.StrategyShare), R(v.MaxWeightMean),
                    };
                    for (int m = 0; m < VisitStats.Machines.Length; m++)
                        row.Add(R(v.MachineUsesPerVisit(m)));
                    for (int m = 0; m < VisitStats.Machines.Length; m++)
                        row.Add(R(v.MachineSpendShare(m)));
                    for (int c = 0; c < SimShop.AllCategories.Count; c++)
                        row.Add(R(v.WeightMean(c)));
                    Line(w, row.ToArray());
                }
            }
        }

        public static string MachineName(ShopMachineKind m)
        {
            switch (m)
            {
                case ShopMachineKind.Gacha: return "gacha";
                case ShopMachineKind.NumberPencil: return "number_pencil";
                case ShopMachineKind.SpecialPencil: return "special_pencil";
                case ShopMachineKind.FacePencil: return "face_pencil";
                case ShopMachineKind.Printer: return "printer";
                default: throw new ArgumentOutOfRangeException(nameof(m));
            }
        }

        static void Check(TextWriter w, IEnumerable<ConditionSummary> summaries)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (summaries == null) throw new ArgumentNullException(nameof(summaries));
        }

        static string Key(ConditionSummary s) =>
            string.Join(",", Text(s.Condition), Text(s.Bot), Text(s.Policy), Text(s.ShopCondition));

        static void Line(TextWriter w, params string[] cells) => w.Write(string.Join(",", cells) + "\n");

        static string N(long v) => v.ToString(CultureInfo.InvariantCulture);

        /// <summary>A rate or mean with up to six decimals; empty when undefined.</summary>
        static string R(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return string.Empty;
            double rounded = Math.Round(v, 6);
            return rounded == 0 ? "0" : rounded.ToString("0.######", CultureInfo.InvariantCulture); // never "-0"
        }

        static string Text(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
