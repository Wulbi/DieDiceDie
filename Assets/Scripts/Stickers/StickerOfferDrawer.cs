using System;
using System.Collections.Generic;

namespace DieDiceDie.Stickers
{
    /// <summary>
    /// Draws the three sticker candidates: weighted sampling without replacement over the full catalog.
    /// weight = baseWeight x strategy x pity x rejection multiplier (disabled modules contribute 1).
    /// </summary>
    public static class StickerOfferDrawer
    {
        public const int OfferCount = 3;

        public static double WeightOf(StickerId id, StrategyProfile profile, int pity, int rejections, StickerTuning t)
        {
            return t.baseWeight
                * StrategyMultiplier(id, profile, t)
                * PityMultiplier(id, profile, pity, t)
                * RejectMultiplier(rejections, t);
        }

        // float tuning fields go through decimal so 0.6f is exactly 0.6 (no float widening noise).
        static double D(float v) => (double)(decimal)v;

        static double StrategyMultiplier(StickerId id, StrategyProfile profile, StickerTuning t)
        {
            if ((t.modules & StickerModules.Strategy) == 0 || !profile.HasStrategy || id.IsCommon) return 1.0;
            int s = profile.Strength(id.Category);
            if (s <= 0) return 1.0;
            return 1.0 + D(t.strategyAlpha) * s / profile.MaxStrength;
        }

        static double PityMultiplier(StickerId id, StrategyProfile profile, int pity, StickerTuning t)
        {
            if ((t.modules & StickerModules.Pity) == 0 || !profile.HasStrategy
                || profile.TierOf(id) != StickerTier.Top) return 1.0;
            return Math.Min(1.0 + D(t.pityStep) * pity, D(t.pityMax));
        }

        static double RejectMultiplier(int rejections, StickerTuning t)
        {
            if ((t.modules & StickerModules.Reject) == 0 || rejections <= 0) return 1.0;
            return Math.Max(Math.Pow(D(t.rejectFactor), rejections), D(t.rejectFloor));
        }

        public static StickerPrint Draw(StrategyProfile profile, int pity,
            IReadOnlyDictionary<StickerId, int> rejections, StickerTuning t, System.Random random,
            IReadOnlyList<StickerId> pool = null)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (t == null) throw new ArgumentNullException(nameof(t));
            if (random == null) throw new ArgumentNullException(nameof(random));

            var all = pool ?? StickerCatalog.All;
            int n = all.Count;
            var finalW = new double[n];
            double finalTotal = 0;
            bool strategyChanged = false, pityChanged = false, rejectChanged = false;
            for (int i = 0; i < n; i++)
            {
                int r = 0;
                if (rejections != null) rejections.TryGetValue(all[i], out r);
                finalW[i] = WeightOf(all[i], profile, pity, r, t);
                finalTotal += finalW[i];
                if (StrategyMultiplier(all[i], profile, t) != 1.0) strategyChanged = true;
                if (PityMultiplier(all[i], profile, pity, t) != 1.0) pityChanged = true;
                if (RejectMultiplier(r, t) != 1.0) rejectChanged = true;
            }

            // First-draw probabilities: weight / total over the full pool. FinalProbs are these plain
            // values; the pity guarantee (first card forced into Top) is deliberately NOT encoded in them.
            double baseP = 1.0 / n;
            double topBase = 0, strategyBase = 0, topFinal = 0, strategyFinal = 0;
            for (int i = 0; i < n; i++)
            {
                StickerTier tier = profile.TierOf(all[i]);
                double pf = finalW[i] / finalTotal;
                if (tier == StickerTier.Top) { topBase += baseP; topFinal += pf; }
                if (tier == StickerTier.Top || tier == StickerTier.Weaker) { strategyBase += baseP; strategyFinal += pf; }
            }

            bool guarantee = (t.modules & StickerModules.Pity) != 0 && t.pityGuaranteeAfter > 0 && profile.HasStrategy && pity >= t.pityGuaranteeAfter;

            var poolIdx = new List<int>(n);
            for (int i = 0; i < n; i++) poolIdx.Add(i);

            var shown = new List<StickerId>(OfferCount);
            var shownIdx = new List<int>(OfferCount);
            while (shown.Count < OfferCount && poolIdx.Count > 0)
            {
                bool topOnly = guarantee && shown.Count == 0;
                int poolPos = Pick(poolIdx, finalW, all, profile, topOnly, random);
                if (poolPos < 0) poolPos = Pick(poolIdx, finalW, all, profile, false, random);
                if (poolPos < 0) break;
                int idx = poolIdx[poolPos];
                shown.Add(all[idx]);
                shownIdx.Add(idx);
                poolIdx.RemoveAt(poolPos);
            }

            var baseProbs = new double[shown.Count];
            var finalProbs = new double[shown.Count];
            for (int k = 0; k < shown.Count; k++)
            {
                baseProbs[k] = baseP;
                finalProbs[k] = finalW[shownIdx[k]] / finalTotal;
            }

            var modules = new List<string>(3);
            if (strategyChanged) modules.Add("strategy");
            if (pityChanged) modules.Add("pity");
            if (guarantee) modules.Add("guarantee");
            if (rejectChanged) modules.Add("reject");

            return new StickerPrint(shown, baseProbs, finalProbs, topBase, topFinal,
                strategyBase, strategyFinal, modules, profile, pity);
        }

        // Same method as CategoryOfferDrawer: ticket = NextDouble * total, cumulative subtraction.
        // Returns the position within poolIdx, or -1 when nothing drawable is left (zero total).
        static int Pick(List<int> poolIdx, double[] weights, IReadOnlyList<StickerId> all,
            StrategyProfile profile, bool topOnly, System.Random random)
        {
            double total = 0;
            foreach (int i in poolIdx)
                if (!topOnly || profile.TierOf(all[i]) == StickerTier.Top) total += weights[i];
            if (total <= 0) return -1;

            double ticket = random.NextDouble() * total;
            int last = -1;
            for (int p = 0; p < poolIdx.Count; p++)
            {
                int i = poolIdx[p];
                if (topOnly && profile.TierOf(all[i]) != StickerTier.Top) continue;
                last = p;
                ticket -= weights[i];
                if (ticket < 0) return p;
            }
            return last;
        }
    }
}
