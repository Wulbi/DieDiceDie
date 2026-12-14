using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DieDiceDie.Decision;
using DieDiceDie.Dice;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Sim;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    /// <summary>
    /// Band calibration helper (run by full name). With every hidden adjustment off, Null's total in a duel does not
    /// depend on the player and the player's totals do not depend on Null's band, so the two are sampled apart:
    /// player totals per duel number from runs against a band that cannot win, and Null totals per candidate band.
    /// Win rates for any band line-up are then computed from the two files without another simulation.
    /// Folder: environment variable BAND_CALIB_DIR. Input candidates.txt, one band per line:
    /// name|rerolls|epsilon|D6,D6,D6,D6,D4|ONES,TWOS,THREES,FOURS,FIVES,SIXES. Output player_totals.csv, null_totals.csv.
    /// </summary>
    public class BandCalibrationProbe
    {
        static string Folder()
        {
            string dir = Environment.GetEnvironmentVariable("BAND_CALIB_DIR");
            if (string.IsNullOrEmpty(dir))
                Assert.Ignore("Set BAND_CALIB_DIR to the folder holding candidates.txt.");
            return dir;
        }

        static int Count(string variable, int fallback) =>
            int.TryParse(Environment.GetEnvironmentVariable(variable), out int n) && n > 0 ? n : fallback;

        [Test, Explicit("Band calibration: player totals per duel number, none / EV bot / StrategyFollow"), Timeout(int.MaxValue)]
        public void SamplePlayerTotals()
        {
            string dir = Folder();
            int runs = Count("BAND_CALIB_RUNS", 500);
            var harmless = new[]
            {
                new SimBand
                {
                    Name = "Harmless", MinDuel = 1, MaxDuel = 5, SelectionWeight = 1, Rerolls = 0, Epsilon = 0,
                    Dice = new[] { DieKind.D4 },
                    Categories = new[]
                    {
                        YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
                        YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES
                    },
                },
            };

            var csv = new StringBuilder("seed,duel,player_total\n");
            for (int i = 0; i < runs; i++)
            {
                int seed = SimThesisDataGenerators.FirstSeed + i;
                RunRecord run = RunSimulator.Run(SimThesisDataGenerators.Setup("none", SimThesisDataGenerators.EvBotName,
                    SimThesisDataGenerators.FollowPolicyName, seed, harmless));
                foreach (DuelRecord d in run.Duels)
                {
                    if (d.Attempt == 1)
                        csv.Append(seed).Append(',').Append(d.Duel).Append(',').Append(d.PlayerTotal).Append('\n');
                }
            }

            File.WriteAllText(Path.Combine(dir, "player_totals.csv"), csv.ToString());
        }

        [Test, Explicit("Band calibration: Null totals for each candidate band in candidates.txt"), Timeout(int.MaxValue)]
        public void SampleNullTotals()
        {
            string dir = Folder();
            int samples = Count("BAND_CALIB_SAMPLES", 400);
            var dda = new DdaTuning();
            var csv = new StringBuilder("band,sample,null_total,ev_loss,decisions,suboptimal\n");

            foreach (string raw in File.ReadAllLines(Path.Combine(dir, "candidates.txt")))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#"))
                    continue;

                SimBand band = Parse(line);
                for (int i = 0; i < samples; i++)
                {
                    int seed = 900000 + i;
                    DuelRecord d = DuelSimulator.Play(new DuelSetup
                    {
                        Player = PlayerLoadout.Start(),
                        Band = band,
                        Condition = RollConditions.Create("none", dda),
                        Dda = dda,
                        Bot = new RandomBot(new Random(seed * 5 + 4)),
                        Duel = 1,
                        PlayerRolls = new Random(seed * 5 + 1),
                        NullRolls = new Random(seed * 5 + 2),
                        Profile = new Random(seed * 5 + 3),
                    });
                    csv.Append(band.Name).Append(',').Append(i).Append(',').Append(d.NullTotal).Append(',')
                        .Append(d.NullEvLoss.ToString("F3", CultureInfo.InvariantCulture)).Append(',')
                        .Append(d.NullDecisions).Append(',').Append(d.NullSubOptimal).Append('\n');
                }
            }

            File.WriteAllText(Path.Combine(dir, "null_totals.csv"), csv.ToString());
        }

        [Test, Explicit("Band calibration: full runs with one band per duel from bands.txt (five lines, duel 1..5)"), Timeout(int.MaxValue)]
        public void VerifyBandsPerDuel()
        {
            string folder = Folder();
            string[] lines = File.ReadAllLines(Path.Combine(folder, "bands.txt"));
            var bands = new List<SimBand>();
            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                SimBand b = Parse(line);
                b.MinDuel = b.MaxDuel = bands.Count + 1;
                b.SelectionWeight = 1;
                bands.Add(b);
            }
            int runs = Count("BAND_CALIB_RUNS", 500);
            ConditionSummary s = SimThesisDataGenerators.Simulate("none", SimThesisDataGenerators.EvBotName,
                SimThesisDataGenerators.FollowPolicyName, runs, bands.ToArray());
            var log = new StringBuilder();
            log.AppendLine(string.Format(CultureInfo.InvariantCulture, "runs {0} clear {1:P1}", runs, s.ClearRate));
            foreach (DuelNumberStats d in s.ByDuel)
                log.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "duel {0}: win {1:P1} reached {2} W/T/L {3}/{4}/{5} player {6:F1} null {7:F1}",
                    d.Duel, d.WinRate, d.Reached, d.Wins, d.Ties, d.Losses, d.MeanPlayerTotal, d.MeanNullTotal));
            File.WriteAllText(Path.Combine(folder, "verify.txt"), log.ToString());
        }

        [Test, Explicit("Null tolerance: default bands under dda-null-behavior with several ε_dda values (BAND_CALIB_EPS_DDA, comma list)"), Timeout(int.MaxValue)]
        public void CompareNullTolerance()
        {
            string folder = Folder();
            int runs = Count("BAND_CALIB_RUNS", 500);
            string list = Environment.GetEnvironmentVariable("BAND_CALIB_EPS_DDA");
            if (string.IsNullOrWhiteSpace(list)) list = "3,1,0.5,0.25";
            string condition = Environment.GetEnvironmentVariable("BAND_CALIB_CONDITION");
            if (string.IsNullOrWhiteSpace(condition)) condition = "dda-null-behavior";

            var log = new StringBuilder();
            void Line(string label, ConditionSummary s)
            {
                log.Append(string.Format(CultureInfo.InvariantCulture,
                    "{0}: clear {1:P1} subopt {2:P1} lossPerSubopt {3:F2} lossPerDuel {4:F2} behind {5:P1} ahead {6:P1} |",
                    label, s.ClearRate, s.NullSubOptimalRatio, s.NullEvLossPerSubOptimal, s.NullEvLossPerDuel,
                    s.DdaBehindShare, s.DdaAheadShare));
                foreach (DuelNumberStats d in s.ByDuel)
                    log.Append(string.Format(CultureInfo.InvariantCulture, " d{0} {1:P1} ({2}) p{3:F1}/n{4:F1}",
                        d.Duel, d.WinRate, d.Reached, d.MeanPlayerTotal, d.MeanNullTotal));
                log.AppendLine();
                File.WriteAllText(Path.Combine(folder, "tolerance.txt"), log.ToString());
            }

            Line("none", SimThesisDataGenerators.Simulate("none", SimThesisDataGenerators.EvBotName,
                SimThesisDataGenerators.FollowPolicyName, runs));
            foreach (string part in list.Split(','))
            {
                double eps = double.Parse(part, CultureInfo.InvariantCulture);
                ConditionSummary s = SimMetrics.Simulate(condition, SimThesisDataGenerators.EvBotName,
                    SimThesisDataGenerators.FollowPolicyName, "none", runs, SimThesisDataGenerators.FirstSeed, seed =>
                    {
                        RunSetup setup = SimThesisDataGenerators.Setup(condition, SimThesisDataGenerators.EvBotName,
                            SimThesisDataGenerators.FollowPolicyName, seed);
                        setup.Dda.nullEpsilonDda = eps;
                        return setup;
                    });
                Line(condition + " eps_dda " + part, s);
            }
        }

        static SimBand Parse(string line)
        {
            string[] parts = line.Split('|');
            if (parts.Length != 5)
                throw new FormatException($"Expected name|rerolls|epsilon|dice|categories: {line}");

            var dice = new List<DieKind>();
            foreach (string d in parts[3].Split(','))
                dice.Add((DieKind)Enum.Parse(typeof(DieKind), d.Trim()));
            var categories = new List<YachtPointEnum>();
            foreach (string c in parts[4].Split(','))
                categories.Add((YachtPointEnum)Enum.Parse(typeof(YachtPointEnum), c.Trim()));

            return new SimBand
            {
                Name = parts[0].Trim(), MinDuel = 1, MaxDuel = 5, SelectionWeight = 1,
                Rerolls = int.Parse(parts[1], CultureInfo.InvariantCulture),
                Epsilon = double.Parse(parts[2], CultureInfo.InvariantCulture),
                Dice = dice.ToArray(), Categories = categories.ToArray(),
            };
        }
    }
}
