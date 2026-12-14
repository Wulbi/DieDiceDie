using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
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
        /// <summary>Seed block of one resumable batch (EV-bot configurations; random-bot ones run as one batch).</summary>
        public const int BlockSize = 500;
        /// <summary>Batch parts folder under the project root (outside Assets and Temp; not committed).</summary>
        public const string PartsFolder = "SimParts";

        /// <summary>
        /// Bump by hand whenever a code change alters simulation results. It is part of the fingerprint, so resuming
        /// never mixes parts made before and after the change. 2: turn-start DDA reading for Null, behaviour-knob-gated
        /// "ahead = tolerance 0", sub-optimal loss epsilon. 3: each category scores its best five dice, at most five
        /// dice held (Task 17). 4: the subtotal bonus counts in both totals. 5: stickers run from condition/reward blocks; six
        /// stickers added to the offer pool.
        /// </summary>
        public const int SimCodeVersion = 5;

        public const string EvBotName = "ev", RandomBotName = "random";
        public const string FollowPolicyName = "follow", NoShopPolicyName = "noshop";

        /// <summary>
        /// One thesis run: roll condition <paramref name="condition"/>, the EV or random bot, StrategyFollow or NoShop.
        /// The shop's offer modules are all on only in condition "all" and all off otherwise, so "none" is the game
        /// with every hidden adjustment off and each other condition changes only its duel-loop modules.
        /// </summary>
        public static RunSetup Setup(string condition, string bot, string policy, int seed, SimBand[] bands = null)
        {
            DdaTuning dda = Dda();
            var setup = new RunSetup
            {
                Roll = RollConditions.Create(condition, dda),
                Offers = Offers(condition),
                Dda = dda,
                Strategy = Strategy(),
                Pricing = Pricing(),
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

        // The tuning every thesis run uses (code defaults). Setup and Fingerprint both read these.
        public static DdaTuning Dda() => new DdaTuning();
        public static StrategyTuning Strategy() => new StrategyTuning();
        public static ShopPricing Pricing() => new ShopPricing();

        public static ConditionSummary Simulate(string condition, string bot, string policy, int runs, SimBand[] bands = null) =>
            Simulate(condition, bot, policy, FirstSeed, runs, bands);

        public static ConditionSummary Simulate(string condition, string bot, string policy, int firstSeed, int runs,
            SimBand[] bands) =>
            SimMetrics.Simulate(condition, bot, policy, Offers(condition).ConditionName, runs, firstSeed,
                seed => Setup(condition, bot, policy, seed, bands));

        /// <summary>
        /// The thesis batches in their fixed order: every roll condition with the EV bot in seed blocks of
        /// <paramref name="blockSize"/> (FirstSeed + blockSize·k ..), then none and all with the random bot, one batch
        /// each (they are fast). All use the StrategyFollow policy.
        /// </summary>
        public static List<SimBatch> Batches(int runs, int blockSize, IEnumerable<string> conditions = null)
        {
            var batches = new List<SimBatch>();
            void Add(string condition, string bot, int first, int count) =>
                batches.Add(new SimBatch
                {
                    Condition = condition, Bot = bot, Policy = FollowPolicyName,
                    ShopCondition = Offers(condition).ConditionName, FirstSeed = first, Runs = count,
                });

            foreach (string condition in conditions ?? RollConditions.Names)
                for (int done = 0; done < runs; done += blockSize)
                    Add(condition, EvBotName, FirstSeed + done, Math.Min(blockSize, runs - done));
            Add("none", RandomBotName, FirstSeed, runs);
            Add("all", RandomBotName, FirstSeed, runs);
            return batches;
        }

        /// <summary>
        /// What the parts depend on: code version, N, block size, first seed, fixed-point scale, conditions, band values
        /// and every tuning object the runs use (DDA, strategy, pricing, offers per roll condition).
        /// </summary>
        public static string Fingerprint(int runs, int blockSize, SimBand[] bands)
        {
            var sb = new StringBuilder();
            sb.Append("code_version ").Append(SimCodeVersion).Append('\n');
            sb.Append("runs ").Append(runs).Append('\n');
            sb.Append("block ").Append(blockSize).Append('\n');
            sb.Append("first_seed ").Append(FirstSeed).Append('\n');
            sb.Append("fixed_scale ").Append(SimMetrics.FixedScale.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("conditions ").Append(string.Join(",", RollConditions.Names)).Append('\n');
            foreach (SimBand b in bands)
                sb.Append("band ").Append(Describe(b)).Append('\n');
            sb.Append("dda ").Append(Fields(Dda())).Append('\n');
            sb.Append("strategy ").Append(Fields(Strategy())).Append('\n');
            sb.Append("pricing ").Append(Fields(Pricing())).Append('\n');
            foreach (string condition in RollConditions.Names)
                sb.Append("offers ").Append(condition).Append(": ").Append(Fields(Offers(condition))).Append('\n');
            return sb.ToString();
        }

        /// <summary>Public instance fields as "name=value", by name; doubles round-trip ("R").</summary>
        static string Fields(object o) =>
            string.Join(", ", o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance)
                .OrderBy(f => f.Name, StringComparer.Ordinal)
                .Select(f => f.Name + "=" + Value(f.GetValue(o))));

        static string Value(object v) =>
            v is double d ? d.ToString("R", CultureInfo.InvariantCulture) : Convert.ToString(v, CultureInfo.InvariantCulture);

        static string Describe(SimBand b) =>
            $"{b.Name}: duels {b.MinDuel}-{b.MaxDuel}, weight {b.SelectionWeight}, rerolls {b.Rerolls}, " +
            $"epsilon {b.Epsilon.ToString("R", CultureInfo.InvariantCulture)}, dice {string.Join("/", b.Dice)}, " +
            $"categories {string.Join("/", b.Categories)}";

        /// <summary>
        /// Resumable: each finished batch is saved in &lt;project root&gt;/SimParts/ (never committed) and skipped on the
        /// next call, so after a crash the same command picks up where it stopped and loses at most one batch. Once every
        /// part exists they are merged in batch order and the five CSVs are written. SimParts is left in place; delete
        /// it by hand once the CSVs are final.
        /// </summary>
        [Test, Explicit("Runs all conditions (N per condition) and writes docs/thesis/data/sim_*.csv"), Timeout(int.MaxValue)]
        public void RegenerateThesisData()
        {
            var total = Stopwatch.StartNew();
            var log = new StringBuilder();
            SimBand[] bands = SimBands.Default();
            string root = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            string parts = Path.Combine(root, PartsFolder);

            void Progress(string line)
            {
                log.AppendLine(line);
                UnityEngine.Debug.Log("[SimThesisData] " + line); // progress in the Unity log while the run goes on
            }

            SimParts.Result result = SimParts.Run(parts, Fingerprint(Runs, BlockSize, bands), Batches(Runs, BlockSize),
                b => Simulate(b.Condition, b.Bot, b.Policy, b.FirstSeed, b.Runs, bands), Progress);

            List<ConditionSummary> all = result.Summaries;
            ConditionSummary Find(string condition, string bot) => all.Single(s => s.Condition == condition && s.Bot == bot);
            var bots = new[]
            {
                Find("none", EvBotName), Find("none", RandomBotName), Find("all", EvBotName), Find("all", RandomBotName),
            };

            Write("sim_summary.csv", w => SimCsv.WriteSummary(w, all));
            Write("sim_duel_winrates.csv", w => SimCsv.WriteDuelCurve(w, all));
            Write("sim_score_gap_hist.csv", w => SimCsv.WriteScoreGapHistogram(w, all));
            Write("sim_bot_comparison.csv", w => SimCsv.WriteBotComparison(w, bots));
            Write("sim_shop_credits.csv", w => SimCsv.WriteShopCredits(w, all));

            foreach (ConditionSummary s in all)
                log.AppendLine($"{s.Condition}/{s.Bot}: {s.Runs} runs, clear {s.ClearRate:P1}, duel win rates " +
                    string.Join(" / ", s.ByDuel.Select(d => d.WinRate.ToString("P1", CultureInfo.InvariantCulture))));
            log.AppendLine($"batches: {result.Computed} computed now, {result.Loaded} from parts; compute time " +
                $"(sum of batch times) {result.BatchSeconds / 60:F1} min; this call {total.Elapsed.TotalMinutes:F1} min " +
                $"({Environment.ProcessorCount} logical processors); parts kept in {parts}");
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
                log.AppendLine("band " + Describe(b));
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
