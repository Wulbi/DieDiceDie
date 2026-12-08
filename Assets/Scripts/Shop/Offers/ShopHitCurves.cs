using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DieDiceDie.Dice;
using DieDiceDie.Score;
using DieDiceDie.Stickers;
using GameLogic.Enum;

namespace DieDiceDie.Shop.Offers
{
    /// <summary>
    /// Monte Carlo hit curves per shop machine: within one visit a virtual player keeps using the machine (unlimited
    /// credits, no free uses, no discount, never picking) until a strip holds a top item. hit[k-1] is the share of
    /// trials whose first hit came by the k-th use; credits[k-1] is the mean credits spent on uses 1..min(k, hit use).
    /// Runs the game's own OfferMachine, ShopOfferDrawer and ShopVisitLedger.
    /// </summary>
    public static class ShopHitCurves
    {
        public const string CsvHeader = "machine,scenario,condition,start_pity,k,hit_rate,mean_credits";

        /// <summary>Gacha: the player picked one D4 (FOURKIND, FULLHOUSE, YACHT strongest).</summary>
        public const string SameValue = "same_value";
        /// <summary>Special pencil: the player wrote SSTRAIGHT into a slot.</summary>
        public const string Straights = "straights";
        /// <summary>Printer: the player wrote FOURKIND and YACHT into slots.</summary>
        public const string FourKindYacht = "fourkind_yacht";

        public static (double[] hit, double[] credits) Compute(ShopMachineKind m, string scenario, OfferTuning t,
            int startPity, int maxUses, int trials, int seed)
        {
            if (t == null) throw new ArgumentNullException(nameof(t));
            if (maxUses < 1) throw new ArgumentOutOfRangeException(nameof(maxUses));
            if (trials < 1) throw new ArgumentOutOfRangeException(nameof(trials));
            StrategyFor(scenario); // fail fast on an unknown scenario

            switch (m)
            {
                case ShopMachineKind.Gacha:
                {
                    var weights = ShopTuning.GachaWeights.ToDictionary(w => w.Kind, w => (double)w.Weight);
                    return Run(m, ShopTuning.GachaWeights.Select(w => w.Kind).ToList(), k => weights[k], ItemAffinity.Of,
                        true, ShopTuning.GachaOfferCount, scenario, t, startPity, maxUses, trials, seed);
                }
                case ShopMachineKind.SpecialPencil:
                {
                    CategoryOfferWeight[] special = PencilRules.SpecialWeights(CategoryOfferDrawer.CreateDefaultWeights());
                    var weights = special.ToDictionary(w => w.category, w => (double)w.weight);
                    return Run(m, special.Select(w => w.category).ToList(), c => weights[c], ItemAffinity.OfSlot,
                        false, CategoryOfferDrawer.DefaultOfferCount, scenario, t, startPity, maxUses, trials, seed);
                }
                case ShopMachineKind.Printer:
                {
                    double baseWeight = new StickerTuning().baseWeight;
                    return Run(m, StickerCatalog.All, _ => baseWeight, ItemAffinity.Of,
                        false, StickerOfferDrawer.OfferCount, scenario, t, startPity, maxUses, trials, seed);
                }
                default:
                    throw new ArgumentOutOfRangeException(nameof(m), m, "only the gacha, special pencil and printer draw offers");
            }
        }

        static (double[] hit, double[] credits) Run<T>(ShopMachineKind m, IReadOnlyList<T> pool, Func<T, double> baseWeight,
            Func<T, CategoryAffinity> affinity, bool allowRepeats, int count, string scenario, OfferTuning t,
            int startPity, int maxUses, int trials, int seed)
        {
            List<YachtPointEnum> reachable = pool.SelectMany(i => (affinity(i) ?? CategoryAffinity.None).Categories)
                .Distinct().ToList();
            var pricing = new ShopPricing();
            var firstHitAt = new int[maxUses + 1]; // index = 1-based use of the first hit
            var creditSums = new long[maxUses];

            for (int trial = 0; trial < trials; trial++)
            {
                // Per-trial stream from (seed, trial) only: trial n starts identically in every condition.
                var random = new Random(unchecked(seed * (int)0x9E3779B1 + trial * 0x5851F42D));
                StrategyWeights weights = StrategyFor(scenario);
                var machine = new OfferMachine<T>(m, affinity);
                machine.SetPity(startPity); // stands in for earlier visits
                var ledger = new ShopVisitLedger(pricing);
                ledger.BeginVisit(0, 0);
                int credits = int.MaxValue;
                long spent = 0;

                OfferStrip<T> Draw(int pity, Func<T, int> rejections)
                    => ShopOfferDrawer.Draw(pool, baseWeight, affinity, weights, pity, rejections, t, allowRepeats, count, random);

                for (int use = 1; use <= maxUses; use++)
                {
                    if (!ledger.TryCharge(m, ref credits, out int cost))
                        throw new InvalidOperationException("ran out of credits");
                    spent += cost;
                    bool hasStrategy = weights.Strongest(reachable).Count > 0;
                    bool hit = machine.Use(weights, Draw, hasStrategy).HadTop;
                    if (!hit)
                    {
                        creditSums[use - 1] += spent;
                        continue;
                    }

                    firstHitAt[use]++;
                    for (int k = use; k <= maxUses; k++) creditSums[k - 1] += spent; // stops paying after the hit
                    break;
                }
            }

            var hitCurve = new double[maxUses];
            var creditCurve = new double[maxUses];
            int cumulative = 0;
            for (int k = 1; k <= maxUses; k++)
            {
                cumulative += firstHitAt[k];
                hitCurve[k - 1] = (double)cumulative / trials;
                creditCurve[k - 1] = (double)creditSums[k - 1] / trials;
            }
            return (hitCurve, creditCurve);
        }

        static StrategyWeights StrategyFor(string scenario)
        {
            var w = new StrategyWeights(new StrategyTuning());
            switch (scenario)
            {
                case SameValue:
                    w.Pick(ItemAffinity.Of(DieKind.D4), false);
                    break;
                case Straights:
                    w.Pick(ItemAffinity.OfSlot(YachtPointEnum.SSTRAIGHT), true);
                    break;
                case FourKindYacht:
                    w.Pick(ItemAffinity.OfSlot(YachtPointEnum.FOURKIND), true);
                    w.Pick(ItemAffinity.OfSlot(YachtPointEnum.YACHT), true);
                    break;
                default:
                    throw new ArgumentException($"unknown scenario '{scenario}'", nameof(scenario));
            }
            return w;
        }

        static readonly (ShopMachineKind kind, string name, string scenario)[] ThesisMachines =
        {
            (ShopMachineKind.Gacha, "gacha", SameValue),
            (ShopMachineKind.SpecialPencil, "special_pencil", Straights),
            (ShopMachineKind.Printer, "printer", FourKindYacht),
        };

        static readonly OfferModules[] Conditions =
        {
            OfferModules.None, OfferModules.Strategy, OfferModules.Pity, OfferModules.Reject, OfferModules.All,
        };

        static readonly int[] StartPities = { 0, 2, 4 };

        /// <summary>The thesis figure data: 3 machines x 5 conditions x start pity {0,2,4} x k 1..10.</summary>
        public static void WriteThesisCsv(TextWriter w, int trials, int seed)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            const int maxUses = 10;
            w.Write(CsvHeader + "\n");
            foreach (var machine in ThesisMachines)
                foreach (OfferModules modules in Conditions)
                {
                    var tuning = new OfferTuning { modules = modules };
                    foreach (int pity in StartPities)
                    {
                        var (hit, credits) = Compute(machine.kind, machine.scenario, tuning, pity, maxUses, trials, seed);
                        for (int k = 1; k <= maxUses; k++)
                            w.Write(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5:0.0000},{6:0.00}\n",
                                machine.name, machine.scenario, tuning.ConditionName, pity, k, hit[k - 1], credits[k - 1]));
                    }
                }
        }
    }
}
