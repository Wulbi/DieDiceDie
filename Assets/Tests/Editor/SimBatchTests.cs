using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DieDiceDie.Sim;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    /// <summary>
    /// Resumable batched generation (SimParts): chunked, saved and merged output must equal one single-shot simulation.
    /// Kept apart from SimThesisDataTests so its class filter (which also runs Explicit tests it matches) stays small.
    /// </summary>
    public class SimBatchTests
    {
        const int Runs = 4, Block = 2;
        string dir;

        [SetUp] public void CreateDirectory() =>
            dir = Path.Combine(Path.GetTempPath(), "DieDiceDie-SimBatchTests-" + Guid.NewGuid().ToString("N"));

        [TearDown] public void DeleteDirectory()
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, true);
        }

        /// <summary>The default Standard band for every duel: keeps shopping runs cheap (no big Null dice).</summary>
        static SimBand[] StandardOnly()
        {
            SimBand b = SimBands.Default()[0];
            b.MinDuel = 1;
            b.MaxDuel = 5;
            return new[] { b };
        }

        static string Csv(IReadOnlyList<ConditionSummary> s)
        {
            var writers = new Action<TextWriter, IEnumerable<ConditionSummary>>[]
            {
                SimCsv.WriteSummary, SimCsv.WriteDuelCurve, SimCsv.WriteScoreGapHistogram, SimCsv.WriteBotComparison,
                SimCsv.WriteShopCredits,
            };
            var sw = new StringWriter();
            foreach (var write in writers)
                write(sw, s);
            return sw.ToString();
        }

        static ConditionSummary SimulateBatch(SimBatch b, SimBand[] bands) =>
            SimThesisDataGenerators.Simulate(b.Condition, b.Bot, b.Policy, b.FirstSeed, b.Runs, bands);

        [Test] public void Chunked_MergedParts_EqualSingleShot_AndResume()
        {
            SimBand[] bands = StandardOnly();
            List<SimBatch> batches = SimThesisDataGenerators.Batches(Runs, Block, new[] { "all" });
            Assert.AreEqual(new[] { 12345, 12347, 12345, 12345 }, batches.Select(b => b.FirstSeed).ToArray());
            string fingerprint = SimThesisDataGenerators.Fingerprint(Runs, Block, bands);

            SimParts.Result chunked = SimParts.Run(dir, fingerprint, batches, b => SimulateBatch(b, bands));
            Assert.AreEqual(4, chunked.Computed);
            Assert.AreEqual(4, Directory.GetFiles(dir, "*.part").Length, "one part per batch");
            Assert.IsEmpty(Directory.GetFiles(dir, "*.tmp"), "temporary files are renamed");

            var single = new List<ConditionSummary>
            {
                SimThesisDataGenerators.Simulate("all", SimThesisDataGenerators.EvBotName,
                    SimThesisDataGenerators.FollowPolicyName, Runs, bands),
                SimThesisDataGenerators.Simulate("none", SimThesisDataGenerators.RandomBotName,
                    SimThesisDataGenerators.FollowPolicyName, Runs, bands),
                SimThesisDataGenerators.Simulate("all", SimThesisDataGenerators.RandomBotName,
                    SimThesisDataGenerators.FollowPolicyName, Runs, bands),
            };
            Assert.Greater(single[0].PlayerProbDiffSum, 0, "the check must cover adjusted rolls");
            Assert.Greater(single[0].ByVisit[0].Visits, 0, "the check must cover shop visits");
            Assert.AreEqual(Csv(single), Csv(chunked.Summaries), "chunked + merged CSV text equals single-shot");

            SimParts.Result resumed = SimParts.Run(dir, fingerprint, batches,
                b => throw new AssertionException("every batch has a part; nothing may be recomputed"));
            Assert.AreEqual(4, resumed.Loaded);
            Assert.AreEqual(Csv(single), Csv(resumed.Summaries), "merging saved parts equals single-shot");
            Assert.AreEqual(chunked.BatchSeconds, resumed.BatchSeconds, "batch times are kept in the parts");
        }

        [Test] public void Resume_ComputesOnlyMissingBatches()
        {
            List<SimBatch> batches = SimThesisDataGenerators.Batches(Runs, Block, new[] { "none" });
            var computed = new List<string>();
            ConditionSummary Fake(SimBatch b)
            {
                computed.Add(b.PartName);
                return new ConditionSummary { Runs = b.Runs, Cleared = b.FirstSeed % 2 };
            }

            SimParts.Run(dir, "f1", batches, Fake);
            File.Delete(Path.Combine(dir, batches[1].PartName)); // as if the crash hit during batch 2
            computed.Clear();

            SimParts.Result r = SimParts.Run(dir, "f1", batches, Fake);
            CollectionAssert.AreEqual(new[] { batches[1].PartName }, computed);
            Assert.AreEqual(3, r.Loaded);
            Assert.AreEqual(Runs, r.Summaries[0].Runs, "both seed blocks of none/ev merged");
        }

        [Test] public void FingerprintChange_StartsFresh()
        {
            List<SimBatch> batches = SimThesisDataGenerators.Batches(Runs, Block, new[] { "none" });
            int calls = 0;
            ConditionSummary Fake(SimBatch b)
            {
                calls++;
                return new ConditionSummary { Runs = b.Runs };
            }

            SimParts.Run(dir, "old settings", batches, Fake);
            calls = 0;
            SimParts.Result r = SimParts.Run(dir, "new settings", batches, Fake);
            Assert.AreEqual(batches.Count, calls, "stale parts are never mixed in");
            Assert.AreEqual(0, r.Loaded);
            Assert.AreEqual("new settings", File.ReadAllText(Path.Combine(dir, SimParts.FingerprintFile)));
        }

        [Test] public void Config_SeparatesPolicies()
        {
            var batches = new List<SimBatch>
            {
                new SimBatch { Condition = "none", Bot = "ev", Policy = "follow", FirstSeed = 1, Runs = 1 },
                new SimBatch { Condition = "none", Bot = "ev", Policy = "noshop", FirstSeed = 1, Runs = 1 },
            };
            SimParts.Result r = SimParts.Run(dir, "f", batches, b => new ConditionSummary { Runs = b.Runs });
            Assert.AreEqual(2, r.Summaries.Count, "another policy is another configuration, never merged");
            CollectionAssert.AreEqual(new[] { "follow", "noshop" }, r.Summaries.Select(s => s.Policy).ToArray());
        }

        [Test] public void Fingerprint_CoversCodeVersionAndTuning()
        {
            string f = SimThesisDataGenerators.Fingerprint(Runs, Block, StandardOnly());
            StringAssert.Contains("code_version " + SimThesisDataGenerators.SimCodeVersion + "\n", f);
            StringAssert.Contains("dda ", f);
            StringAssert.Contains("nullEpsilonDda=3", f);
            StringAssert.Contains("strategy ", f);
            StringAssert.Contains("pickGain=1", f);
            StringAssert.Contains("pricing ", f);
            StringAssert.Contains("gachaBase=12", f);
            StringAssert.Contains("offers all: ", f);
            StringAssert.Contains("modules=All", f);
            StringAssert.Contains("offers none: ", f);
            StringAssert.Contains("modules=None", f);
        }

        [Test] public void Part_RoundTripsExactly()
        {
            ConditionSummary s = SimThesisDataGenerators.Simulate("all", SimThesisDataGenerators.EvBotName,
                SimThesisDataGenerators.FollowPolicyName, 12345, 1, StandardOnly());
            s.ScoreGapBins[-15] = 3;
            var first = new StringWriter();
            SimParts.Write(first, s, 1.25);

            ConditionSummary back = SimParts.Read(new StringReader(first.ToString()), out double seconds);
            var second = new StringWriter();
            SimParts.Write(second, back, seconds);

            Assert.AreEqual(first.ToString(), second.ToString());
            Assert.AreEqual(1.25, seconds);
            Assert.AreEqual(s.PlayerProbDiffMax, back.PlayerProbDiffMax);
            Assert.Throws<InvalidDataException>(() =>
                SimParts.Read(new StringReader(first.ToString().Replace("end\n", "")), out _), "truncated part");
        }
    }
}
