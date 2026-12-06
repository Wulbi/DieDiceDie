using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    /// <summary>
    /// Monte Carlo hit-rate curves: within one visit, the share of trials in which at least one Top-tier
    /// sticker has been shown by the k-th print (cumulative). Reprints are free of credit limits.
    /// </summary>
    public static class StickerHitCurve
    {
        public const string CsvHeader = "scorecard,condition,start_pity,k,hit_rate";

        public static double[] Compute(StrategyProfile profile, int startPity, StickerTuning t,
            int maxPrints, int trials, int seed)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (t == null) throw new ArgumentNullException(nameof(t));
            if (maxPrints < 1) throw new ArgumentOutOfRangeException(nameof(maxPrints));
            if (trials < 1) throw new ArgumentOutOfRangeException(nameof(trials));

            var firstHitAt = new int[maxPrints + 1]; // index = 1-based print of first hit
            for (int trial = 0; trial < trials; trial++)
            {
                // Per-trial stream from (seed, trial): trial n starts identically in every condition.
                var rng = new System.Random(unchecked(seed * (int)0x9E3779B1 + trial * 0x5851F42D));
                var state = new StickerPrinterState(t);
                state.SetPity(startPity);
                state.BeginVisit(0);
                state.EnsureFirstPrint(profile, rng);
                int prints = 1;
                while (true)
                {
                    if (HasTop(state, profile))
                    {
                        firstHitAt[prints]++;
                        break;
                    }
                    if (prints >= maxPrints) break;
                    if (!state.TryReprint(profile, int.MaxValue, rng, out _)) break;
                    prints++;
                }
            }

            var curve = new double[maxPrints];
            int cumulative = 0;
            for (int k = 1; k <= maxPrints; k++)
            {
                cumulative += firstHitAt[k];
                curve[k - 1] = (double)cumulative / trials;
            }
            return curve;
        }

        static bool HasTop(StickerPrinterState state, StrategyProfile profile)
        {
            foreach (var id in state.Strip)
                if (profile.TierOf(id) == StickerTier.Top) return true;
            return false;
        }

        public static void WriteCsv(TextWriter w,
            IEnumerable<(string scorecard, string condition, int startPity, double[] curve)> rows)
        {
            w.Write(CsvHeader + "\n");
            foreach (var row in rows)
                for (int k = 1; k <= row.curve.Length; k++)
                    w.Write(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4:0.0000}\n",
                        row.scorecard, row.condition, row.startPity, k, row.curve[k - 1]));
        }

        static readonly StickerModules[] Conditions =
        {
            StickerModules.None, StickerModules.Strategy, StickerModules.Pity, StickerModules.Reject, StickerModules.All,
        };

        static readonly int[] StartPities = { 0, 2, 4 };

        /// <summary>The thesis figure data: 3 scorecards x 5 conditions x start pity {0,2,4} x k 1..10.</summary>
        public static void WriteThesisCsv(TextWriter w, int trials, int seed)
        {
            var original = new[]
            {
                YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
                YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES,
            };
            var cards = new List<(string label, YachtPointEnum ones, YachtPointEnum? twos)>
            {
                ("fourkind_yacht", YachtPointEnum.FOURKIND, YachtPointEnum.YACHT),
                ("straights", YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT),
                ("sixes", YachtPointEnum.SIXES, null),
            };

            var rows = new List<(string, string, int, double[])>();
            foreach (var card in cards)
            {
                var current = (YachtPointEnum[])original.Clone();
                current[0] = card.ones;
                if (card.twos.HasValue) current[1] = card.twos.Value;
                foreach (var modules in Conditions)
                {
                    var tuning = new StickerTuning { modules = modules };
                    var profile = StrategyProfile.Evaluate(current, original, tuning);
                    foreach (int pity in StartPities)
                        rows.Add((card.label, tuning.ConditionName, pity,
                            Compute(profile, pity, tuning.Clone(), 10, trials, seed)));
                }
            }
            WriteCsv(w, rows);
        }
    }
}
