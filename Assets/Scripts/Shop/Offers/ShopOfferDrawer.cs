using System;
using System.Collections.Generic;
using System.Linq;
using GameLogic.Enum;

namespace DieDiceDie.Shop.Offers
{
    /// <summary>
    /// Shared offer draw for the gacha, special pencil and printer (spec 5.4.2):
    /// weight = base x strategy x pity x rejection (a disabled module contributes 1).
    /// With every module off and repeats allowed this consumes Random exactly like GachaRoller.Roll.
    /// </summary>
    public static class ShopOfferDrawer
    {
        const double Tolerance = 1e-9;

        /// <param name="weights">Run strategy weights; null means no strategy.</param>
        /// <param name="rejections">Times each item was passed over this visit; null means none.</param>
        public static OfferStrip<T> Draw<T>(IReadOnlyList<T> pool, Func<T, double> baseWeight, Func<T, CategoryAffinity> affinity,
            StrategyWeights weights, int pity, Func<T, int> rejections, OfferTuning t, bool allowRepeats, int count, Random random)
        {
            if (pool == null) throw new ArgumentNullException(nameof(pool));
            if (baseWeight == null) throw new ArgumentNullException(nameof(baseWeight));
            if (affinity == null) throw new ArgumentNullException(nameof(affinity));
            if (t == null) throw new ArgumentNullException(nameof(t));
            if (random == null) throw new ArgumentNullException(nameof(random));

            int n = pool.Count;
            var affinities = new CategoryAffinity[n];
            for (int i = 0; i < n; i++) affinities[i] = affinity(pool[i]) ?? CategoryAffinity.None;

            // The machine has a strategy only if its pool can reach a category raised above 1 (spec 5.4.1).
            IReadOnlyCollection<YachtPointEnum> strongest = weights == null
                ? Array.Empty<YachtPointEnum>()
                : weights.Strongest(affinities.SelectMany(a => a.Categories));
            bool hasStrategy = strongest.Count > 0;

            bool useStrategy = hasStrategy && (t.modules & OfferModules.Strategy) != 0;
            bool usePity = hasStrategy && (t.modules & OfferModules.Pity) != 0 && pity > 0;
            bool useReject = rejections != null && (t.modules & OfferModules.Reject) != 0;
            double[] strategy = useStrategy ? StrategyMultipliers(affinities, weights, t.alpha) : null;
            double pityMultiplier = Math.Min(1.0 + t.pityStep * pity, t.pityMax);

            var isTop = new bool[n];
            var baseW = new double[n];
            var finalW = new double[n];
            double baseTotal = 0, finalTotal = 0;
            bool strategyChanged = false, pityChanged = false, rejectChanged = false;
            for (int i = 0; i < n; i++)
            {
                isTop[i] = hasStrategy && StrategyWeights.IsTop(affinities[i], strongest);

                double s = strategy != null ? strategy[i] : 1.0;
                double p = usePity && isTop[i] ? pityMultiplier : 1.0;
                double r = useReject ? RejectMultiplier(rejections(pool[i]), t) : 1.0;
                strategyChanged |= s != 1.0;
                pityChanged |= p != 1.0;
                rejectChanged |= r != 1.0;

                baseW[i] = Math.Max(0.0, baseWeight(pool[i]));
                finalW[i] = baseW[i] * s * p * r;
                baseTotal += baseW[i];
                finalTotal += finalW[i];
            }

            double topBase = 0, topFinal = 0;
            for (int i = 0; i < n; i++)
            {
                if (!isTop[i]) continue;
                topBase += Share(baseW[i], baseTotal);
                topFinal += Share(finalW[i], finalTotal);
            }

            var shownIdx = DrawIndices(finalW, allowRepeats, count, random);
            var shown = new T[shownIdx.Count];
            var baseProbs = new double[shownIdx.Count];
            var finalProbs = new double[shownIdx.Count];
            bool hadTop = false;
            for (int k = 0; k < shownIdx.Count; k++)
            {
                int i = shownIdx[k];
                shown[k] = pool[i];
                baseProbs[k] = Share(baseW[i], baseTotal);
                finalProbs[k] = Share(finalW[i], finalTotal);
                hadTop |= isTop[i];
            }

            var modules = new List<string>(3);
            if (strategyChanged) modules.Add("strategy");
            if (pityChanged) modules.Add("pity");
            if (rejectChanged) modules.Add("reject");

            return new OfferStrip<T>
            {
                Shown = shown,
                BaseProbs = baseProbs,
                FinalProbs = finalProbs,
                TopProbBase = topBase,
                TopProbFinal = topFinal,
                Modules = modules,
                PityAtDraw = pity,
                HadTop = hadTop,
            };
        }

        // Item score = sum_c a_c * W_c, min-max normalized over the pool -> 1 + alpha * normalized (1 if all equal).
        static double[] StrategyMultipliers(CategoryAffinity[] affinities, StrategyWeights weights, double alpha)
        {
            int n = affinities.Length;
            var score = new double[n];
            for (int i = 0; i < n; i++)
                foreach (YachtPointEnum c in affinities[i].Categories)
                    score[i] += affinities[i][c] * weights.Get(c);

            var multipliers = new double[n];
            double min = n > 0 ? score.Min() : 0, max = n > 0 ? score.Max() : 0;
            for (int i = 0; i < n; i++)
                multipliers[i] = max - min <= Tolerance ? 1.0 : 1.0 + alpha * (score[i] - min) / (max - min);
            return multipliers;
        }

        static double RejectMultiplier(int rejections, OfferTuning t)
            => rejections <= 0 ? 1.0 : Math.Max(Math.Pow(t.rejectFactor, rejections), t.rejectFloor);

        static double Share(double weight, double total) => total > 0 ? weight / total : 0.0;

        // Weighted picks via GachaRoller.PickIndex (one NextDouble per pick). Without repeats a drawn item's
        // weight drops to 0; drawing stops early once nothing drawable is left.
        static List<int> DrawIndices(double[] finalW, bool allowRepeats, int count, Random random)
        {
            var remaining = (double[])finalW.Clone();
            int draws = Math.Max(0, allowRepeats ? count : Math.Min(count, remaining.Length));
            var shown = new List<int>(draws);
            for (int k = 0; k < draws; k++)
            {
                double total = 0;
                foreach (double w in remaining) total += Math.Max(0.0, w);
                if (total <= 0) break;

                int i = GachaRoller.PickIndex(random, remaining, total);
                shown.Add(i);
                if (!allowRepeats) remaining[i] = 0;
            }
            return shown;
        }
    }
}
