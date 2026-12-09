using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace DieDiceDie.Sim
{
    /// <summary>One batch of a long simulation: one configuration over the seeds FirstSeed .. FirstSeed + Runs − 1.</summary>
    public sealed class SimBatch
    {
        public string Condition, Bot, Policy, ShopCondition;
        public int FirstSeed, Runs;

        /// <summary>Configuration key: batches with the same key are merged into one summary.</summary>
        public string Config => Condition + "/" + Bot + "/" + Policy;

        /// <summary>File name of the batch's part (unique per configuration and seed block).</summary>
        public string PartName => $"{Condition}__{Bot}__{Policy}__{FirstSeed}_{Runs}.part";

        public override string ToString() => $"{Config} seeds {FirstSeed}..{FirstSeed + Runs - 1}";
    }

    /// <summary>
    /// Resumable batched simulation: every finished batch is saved at once as a part file (written to a temporary
    /// name, then renamed), batches whose part exists are skipped, and the parts are merged in batch order. A crash
    /// therefore loses at most the batch that was running. A fingerprint file guards against mixing parts made with
    /// other settings: when it differs, the old parts are deleted and the walk starts fresh.
    /// </summary>
    public static class SimParts
    {
        public const string FingerprintFile = "fingerprint.txt";
        const string PartExtension = ".part";
        const string Header = "DieDiceDie.SimSummary 1";

        public sealed class Result
        {
            /// <summary>One merged summary per configuration, in the order the configurations first appear.</summary>
            public List<ConditionSummary> Summaries = new List<ConditionSummary>();
            /// <summary>Σ of the batch compute times stored in the parts (seconds).</summary>
            public double BatchSeconds;
            /// <summary>Batches computed by this call (the rest came from existing parts).</summary>
            public int Computed, Loaded;
        }

        /// <summary>
        /// Walks <paramref name="batches"/> in order, computing (with <paramref name="simulate"/>) and saving only the
        /// batches without a part, then merges all parts. <paramref name="log"/> gets one line per batch.
        /// </summary>
        public static Result Run(string directory, string fingerprint, IReadOnlyList<SimBatch> batches,
            Func<SimBatch, ConditionSummary> simulate, Action<string> log = null)
        {
            if (batches == null) throw new ArgumentNullException(nameof(batches));
            if (simulate == null) throw new ArgumentNullException(nameof(simulate));
            if (batches.Select(b => b.PartName).Distinct().Count() != batches.Count)
                throw new ArgumentException("Two batches share a part name.", nameof(batches));

            PrepareDirectory(directory, fingerprint, log);
            var result = new Result();
            var byConfig = new Dictionary<string, ConditionSummary>();
            for (int i = 0; i < batches.Count; i++)
            {
                SimBatch batch = batches[i];
                string path = Path.Combine(directory, batch.PartName);
                ConditionSummary part;
                double seconds;
                if (File.Exists(path))
                {
                    using (var reader = new StreamReader(path, Encoding.UTF8))
                        part = Read(reader, out seconds);
                    if (part.Runs != batch.Runs)
                        throw new InvalidDataException($"{path} holds {part.Runs} runs, expected {batch.Runs}.");
                    result.Loaded++;
                    log?.Invoke($"batch {i + 1}/{batches.Count} {batch}: part found ({seconds:F0} s when computed)");
                }
                else
                {
                    var watch = Stopwatch.StartNew();
                    part = simulate(batch);
                    seconds = watch.Elapsed.TotalSeconds;
                    if (part.Runs != batch.Runs)
                        throw new InvalidOperationException($"Batch {batch} gave {part.Runs} runs.");
                    Save(path, part, seconds);
                    result.Computed++;
                    log?.Invoke($"batch {i + 1}/{batches.Count} {batch}: computed in {seconds:F0} s, saved");
                }

                result.BatchSeconds += seconds;
                if (!byConfig.TryGetValue(batch.Config, out ConditionSummary merged))
                {
                    merged = new ConditionSummary
                    {
                        Condition = batch.Condition ?? string.Empty,
                        Bot = batch.Bot ?? string.Empty,
                        Policy = batch.Policy ?? string.Empty,
                        ShopCondition = batch.ShopCondition ?? string.Empty,
                    };
                    byConfig[batch.Config] = merged;
                    result.Summaries.Add(merged);
                }

                merged.Add(part);
            }

            return result;
        }

        /// <summary>Creates the directory and checks the fingerprint; on a mismatch deletes the old parts.</summary>
        static void PrepareDirectory(string directory, string fingerprint, Action<string> log)
        {
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, FingerprintFile);
            string expected = (fingerprint ?? string.Empty).Replace("\r\n", "\n");
            if (File.Exists(path))
            {
                string stored = File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n");
                if (stored == expected)
                    return;
                log?.Invoke($"fingerprint changed: deleting the old parts in {directory}");
            }

            foreach (string part in Directory.GetFiles(directory, "*" + PartExtension))
                File.Delete(part);
            WriteAtomically(path, expected);
        }

        static void Save(string path, ConditionSummary summary, double seconds)
        {
            var text = new StringWriter(CultureInfo.InvariantCulture);
            Write(text, summary, seconds);
            WriteAtomically(path, text.ToString());
        }

        static void WriteAtomically(string path, string text)
        {
            string temp = path + ".tmp";
            byte[] bytes = new UTF8Encoding(false).GetBytes(text);
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                // Through the OS cache to the disk before the rename, so a crash cannot leave a renamed but empty part.
                stream.Flush(true);
            }

            if (File.Exists(path))
                File.Delete(path);
            File.Move(temp, path);
        }

        /// <summary>Writes the summary's raw counts and sums (not the derived rates); maxima as exact bit patterns.</summary>
        public static void Write(TextWriter w, ConditionSummary s, double seconds = 0)
        {
            w.NewLine = "\n";
            w.WriteLine(Header);
            w.WriteLine("seconds " + Bits(seconds));
            w.WriteLine("labels\t" + s.Condition + "\t" + s.Bot + "\t" + s.Policy + "\t" + s.ShopCondition);
            Line(w, "run", s.Runs, s.Cleared, s.ReachedDuelSum, s.Duels, s.ScoreGapSum);
            Line(w, "dice", s.PlayerDice, s.PlayerDiceAdjusted, s.NullDice, s.NullDiceAdjusted,
                s.PlayerProbDiffSum, s.NullProbDiffSum, Bits(s.PlayerProbDiffMax), Bits(s.NullProbDiffMax));
            Line(w, "nearmiss", s.NearMissApplied, s.NearMissNoOp, s.NearMissFailedDice, s.NearMissAlmostDice);
            Line(w, "candidate", s.CandidateDice, s.CandidateSuccesses, s.CandidateSuccessProbBaseSum,
                s.CandidateSuccessProbFinalSum);
            Line(w, "dda", new[] { s.DdaTurns, s.DdaBehindTurns, s.DdaAheadTurns, s.DdaAbsSum }.Concat(s.DdaBins).ToArray());
            Line(w, "null", s.NullDecisions, s.NullSubOptimal, s.NullEvLoss);
            w.WriteLine("gaps" + string.Concat(s.ScoreGapBins.Select(b =>
                " " + b.Key.ToString(CultureInfo.InvariantCulture) + ":" + b.Value.ToString(CultureInfo.InvariantCulture))));
            foreach (DuelNumberStats d in s.ByDuel)
                Line(w, "duel", d.Duel, d.Games, d.Wins, d.Ties, d.Losses, d.PlayerTotalSum, d.NullTotalSum);
            foreach (VisitStats v in s.ByVisit)
                Line(w, "visit", new long[] { v.Visit, v.Visits, v.Uses, v.VisitsWithCreditsLeft, v.VisitsWithStrategy,
                    v.CreditsLeftSum, v.MaxWeightSum }.Concat(v.MachineUses).Concat(v.MachineSpend).Concat(v.WeightSums).ToArray());
            w.WriteLine("end");
        }

        /// <summary>Reads what <see cref="Write"/> wrote; throws on any missing or malformed line.</summary>
        public static ConditionSummary Read(TextReader r, out double seconds)
        {
            if (r.ReadLine() != Header)
                throw new InvalidDataException("Not a simulation part (header mismatch).");

            var s = new ConditionSummary();
            seconds = Double(Fields(r, "seconds", 1)[0]);
            string labels = r.ReadLine();
            string[] l = labels?.Split('\t');
            if (l == null || l.Length != 5 || l[0] != "labels")
                throw new InvalidDataException("Bad labels line.");
            s.Condition = l[1];
            s.Bot = l[2];
            s.Policy = l[3];
            s.ShopCondition = l[4];

            long[] f = Longs(Fields(r, "run", 5));
            s.Runs = f[0]; s.Cleared = f[1]; s.ReachedDuelSum = f[2]; s.Duels = f[3]; s.ScoreGapSum = f[4];
            f = Longs(Fields(r, "dice", 8));
            s.PlayerDice = f[0]; s.PlayerDiceAdjusted = f[1]; s.NullDice = f[2]; s.NullDiceAdjusted = f[3];
            s.PlayerProbDiffSum = f[4]; s.NullProbDiffSum = f[5];
            s.PlayerProbDiffMax = BitConverter.Int64BitsToDouble(f[6]);
            s.NullProbDiffMax = BitConverter.Int64BitsToDouble(f[7]);
            f = Longs(Fields(r, "nearmiss", 4));
            s.NearMissApplied = f[0]; s.NearMissNoOp = f[1]; s.NearMissFailedDice = f[2]; s.NearMissAlmostDice = f[3];
            f = Longs(Fields(r, "candidate", 4));
            s.CandidateDice = f[0]; s.CandidateSuccesses = f[1];
            s.CandidateSuccessProbBaseSum = f[2]; s.CandidateSuccessProbFinalSum = f[3];
            f = Longs(Fields(r, "dda", 4 + s.DdaBins.Length));
            s.DdaTurns = f[0]; s.DdaBehindTurns = f[1]; s.DdaAheadTurns = f[2]; s.DdaAbsSum = f[3];
            Array.Copy(f, 4, s.DdaBins, 0, s.DdaBins.Length);
            f = Longs(Fields(r, "null", 3));
            s.NullDecisions = f[0]; s.NullSubOptimal = f[1]; s.NullEvLoss = f[2];

            foreach (string bin in Fields(r, "gaps", -1))
            {
                string[] kv = bin.Split(':');
                if (kv.Length != 2)
                    throw new InvalidDataException("Bad score-gap bin: " + bin);
                s.ScoreGapBins[(int)Long(kv[0])] = Long(kv[1]);
            }

            foreach (DuelNumberStats d in s.ByDuel)
            {
                f = Longs(Fields(r, "duel", 7));
                if (f[0] != d.Duel)
                    throw new InvalidDataException($"Duel line {f[0]} where {d.Duel} was expected.");
                d.Games = f[1]; d.Wins = f[2]; d.Ties = f[3]; d.Losses = f[4]; d.PlayerTotalSum = f[5]; d.NullTotalSum = f[6];
            }

            foreach (VisitStats v in s.ByVisit)
            {
                int m = v.MachineUses.Length, c = v.WeightSums.Length;
                f = Longs(Fields(r, "visit", 7 + 2 * m + c));
                if (f[0] != v.Visit)
                    throw new InvalidDataException($"Visit line {f[0]} where {v.Visit} was expected.");
                v.Visits = f[1]; v.Uses = f[2]; v.VisitsWithCreditsLeft = f[3]; v.VisitsWithStrategy = f[4];
                v.CreditsLeftSum = f[5]; v.MaxWeightSum = f[6];
                Array.Copy(f, 7, v.MachineUses, 0, m);
                Array.Copy(f, 7 + m, v.MachineSpend, 0, m);
                Array.Copy(f, 7 + 2 * m, v.WeightSums, 0, c);
            }

            if (r.ReadLine() != "end")
                throw new InvalidDataException("Part is truncated (no end line).");
            return s;
        }

        static void Line(TextWriter w, string name, params long[] values) =>
            w.WriteLine(name + string.Concat(values.Select(v => " " + v.ToString(CultureInfo.InvariantCulture))));

        static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);

        static double Double(string bits) => BitConverter.Int64BitsToDouble(Long(bits));

        /// <summary>The next line's values after its name; <paramref name="count"/> −1 = any number.</summary>
        static string[] Fields(TextReader r, string name, int count)
        {
            string line = r.ReadLine();
            string[] parts = line?.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts == null || parts.Length == 0 || parts[0] != name)
                throw new InvalidDataException($"Expected a '{name}' line, found '{line}'.");
            if (count >= 0 && parts.Length - 1 != count)
                throw new InvalidDataException($"'{name}' line has {parts.Length - 1} values, expected {count}.");
            return parts.Skip(1).ToArray();
        }

        static long[] Longs(string[] values) => values.Select(Long).ToArray();

        static long Long(string value) => long.Parse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    }
}
