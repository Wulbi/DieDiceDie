using System;
using System.Diagnostics;
using DieDiceDie.Decision;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Shop.Offers;
using DieDiceDie.Sim;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    /// <summary>
    /// Timing of simulated runs (EvBot + StrategyFollowPolicy), reported, never asserted (machine-dependent).
    /// Explicit: run it by name. The fingerprint covers every recorded result of the runs, so two engine
    /// versions can be compared run for run.
    /// </summary>
    [Explicit("Timing report, machine-dependent; run by name.")]
    public class SimSpeedReport
    {
        const int Runs = 20;

        [TestCase("all")]
        [TestCase("none")]
        public void TwentyRuns(string condition)
        {
            ulong combined = Offset;
            long slowest = 0;
            var total = Stopwatch.StartNew();
            for (int seed = 0; seed < Runs; seed++)
            {
                var dda = new DdaTuning();
                var setup = new RunSetup
                {
                    Roll = RollConditions.Create(condition, dda),
                    Offers = new OfferTuning(),
                    Dda = dda,
                    Strategy = new StrategyTuning(),
                    Pricing = new ShopPricing(),
                    Bands = SimBands.Default(),
                    Bot = new EvBot(),
                    Policy = new StrategyFollowPolicy(),
                    Seed = seed,
                };

                var run = Stopwatch.StartNew();
                RunRecord r = RunSimulator.Run(setup);
                slowest = Math.Max(slowest, run.ElapsedMilliseconds);
                combined = Mix(combined, (long)Fingerprint(r));
            }

            TestContext.WriteLine($"condition {condition}: {Runs} runs in {total.ElapsedMilliseconds} ms " +
                $"(average {total.ElapsedMilliseconds / (double)Runs:F0} ms, slowest {slowest} ms), fingerprint {combined:X16}");
        }

        const ulong Offset = 14695981039346656037UL;

        static ulong Mix(ulong h, long v)
        {
            unchecked
            {
                h ^= (ulong)v;
                h *= 1099511628211UL;
            }

            return h;
        }

        static ulong Fingerprint(RunRecord r)
        {
            ulong h = Mix(Offset, r.Cleared ? 1 : 0);
            h = Mix(h, r.ReachedDuel);
            foreach (DuelRecord d in r.Duels)
            {
                h = Mix(h, d.PlayerTotal);
                h = Mix(h, d.NullTotal);
                h = Mix(h, d.Outcome);
                h = Mix(h, d.NullDecisions);
                h = Mix(h, d.NullSubOptimal);
                h = Mix(h, BitConverter.DoubleToInt64Bits(d.NullEvLoss));
                h = Mix(h, d.NearMissApplied);
                h = Mix(h, d.NearMissNoOp);
                foreach (double s in d.DdaStrengths)
                    h = Mix(h, BitConverter.DoubleToInt64Bits(s));
                foreach (RollResolution roll in d.Rolls)
                {
                    foreach (int f in roll.FaceIndices)
                        h = Mix(h, f);
                }
            }

            foreach (int c in r.CreditsLeftPerVisit)
                h = Mix(h, c);
            foreach (ShopEvent e in r.ShopEvents)
                h = Mix(h, e.Cost);
            return h;
        }
    }
}
