using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using DieDiceDie.Decision;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Shop.Offers;
using DieDiceDie.Sim;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    /// <summary>
    /// Thesis data generators (spec §5.6). Explicit and in their own fixture: Unity runs [Explicit] tests whenever a
    /// class-name filter matches them, so a SimThesisDataTests filter must never reach these. Run them by full name,
    /// e.g. -testFilter "DieDiceDie.Tests.SimThesisDataGenerators.CalibrateBands".
    /// </summary>
    public class SimThesisDataGenerators
    {
        public const int Runs = 2000;
        public const int CalibrationRuns = 500;
        public const int FirstSeed = 12345;

        public const string EvBotName = "ev", RandomBotName = "random";
        public const string FollowPolicyName = "follow", NoShopPolicyName = "noshop";

        /// <summary>
        /// One thesis run: roll condition <paramref name="condition"/>, the EV or random bot, StrategyFollow or NoShop.
        /// The shop's offer modules are all on only in condition "all" and all off otherwise, so "none" is the game
        /// with every hidden adjustment off and each other condition changes only its duel-loop modules.
        /// </summary>
        public static RunSetup Setup(string condition, string bot, string policy, int seed, SimBand[] bands = null)
        {
            var dda = new DdaTuning();
            var setup = new RunSetup
            {
                Roll = RollConditions.Create(condition, dda),
                Offers = Offers(condition),
                Dda = dda,
                Strategy = new StrategyTuning(),
                Pricing = new ShopPricing(),
                Bands = bands ?? SimBands.Default(),
                Policy = policy == NoShopPolicyName ? (IShopPolicy)new NoShopPolicy() : new StrategyFollowPolicy(),
                Seed = seed,
            };
            if (bot == RandomBotName)
                setup.BotFactory = r => new RandomBot(r);
            else
                setup.Bot = new EvBot();
            return setup;
        }

        public static OfferTuning Offers(string condition) =>
            new OfferTuning { modules = condition == "all" ? OfferModules.All : OfferModules.None };

        public static ConditionSummary Simulate(string condition, string bot, string policy, int runs, SimBand[] bands = null) =>
            SimMetrics.Simulate(condition, bot, policy, Offers(condition).ConditionName, runs, FirstSeed,
                seed => Setup(condition, bot, policy, seed, bands));

        [Test, Explicit("Runs all conditions (N per condition) and writes docs/thesis/data/sim_*.csv"), Timeout(int.MaxValue)]
        public void RegenerateThesisData()
        {
            var total = Stopwatch.StartNew();
            var log = new StringBuilder();
            var all = new List<ConditionSummary>();
            var byKey = new Dictionary<string, ConditionSummary>();

            void Run(string condition, string bot)
            {
                var watch = Stopwatch.StartNew();
                ConditionSummary s = Simulate(condition, bot, FollowPolicyName, Runs);
                all.Add(s);
                byKey[condition + "/" + bot] = s;
                log.AppendLine($"{condition}/{bot}: {Runs} runs in {watch.Elapsed.TotalSeconds:F0} s, clear {s.ClearRate:P1}");
            }

            foreach (string condition in RollConditions.Names)
                Run(condition, EvBotName);
            Run("none", RandomBotName);
            Run("all", RandomBotName);

            var bots = new[]
            {
                byKey["none/" + EvBotName], byKey["none/" + RandomBotName],
                byKey["all/" + EvBotName], byKey["all/" + RandomBotName],
            };

            Write("sim_summary.csv", w => SimCsv.WriteSummary(w, all));
            Write("sim_duel_winrates.csv", w => SimCsv.WriteDuelCurve(w, all));
            Write("sim_score_gap_hist.csv", w => SimCsv.WriteScoreGapHistogram(w, all));
            Write("sim_bot_comparison.csv", w => SimCsv.WriteBotComparison(w, bots));
            Write("sim_shop_credits.csv", w => SimCsv.WriteShopCredits(w, all));

            log.AppendLine($"total {total.Elapsed.TotalMinutes:F1} min ({Environment.ProcessorCount} logical processors)");
            Report(log.ToString());
        }

        [Test, Explicit("Band calibration: prints duel win rates for current SimBands.Default()"), Timeout(int.MaxValue)]
        public void CalibrateBands()
        {
            var watch = Stopwatch.StartNew();
            SimBand[] bands = SimBands.Default();
            ConditionSummary s = Simulate("none", EvBotName, FollowPolicyName, CalibrationRuns, bands);

            var log = new StringBuilder();
            foreach (SimBand b in bands)
                log.AppendLine($"band {b.Name}: duels {b.MinDuel}-{b.MaxDuel}, weight {b.SelectionWeight}, rerolls {b.Rerolls}, " +
                    $"epsilon {b.Epsilon}, dice {string.Join("/", b.Dice)}, categories {string.Join("/", b.Categories)}");
            log.AppendLine($"none / EV bot / StrategyFollow, {CalibrationRuns} runs, seeds {FirstSeed}..: " +
                $"clear {s.ClearRate:P1} ({watch.Elapsed.TotalSeconds:F0} s)");
            foreach (DuelNumberStats d in s.ByDuel)
                log.AppendLine($"duel {d.Duel}: win rate {d.WinRate:P1} (reached {d.Reached}, W/T/L {d.Wins}/{d.Ties}/{d.Losses}), " +
                    $"mean player {d.MeanPlayerTotal:F1} vs Null {d.MeanNullTotal:F1}");
            Report(log.ToString());
        }

        static void Write(string name, Action<TextWriter> write)
        {
            string root = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string path = Path.Combine(root, "docs", "thesis", "data", name);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var sw = new StringWriter();
            write(sw);
            File.WriteAllText(path, sw.ToString(), new UTF8Encoding(false));
        }

        static void Report(string text)
        {
            TestContext.WriteLine(text);
            UnityEngine.Debug.Log("[SimThesisData]\n" + text);
        }
    }
}
