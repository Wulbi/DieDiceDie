using System;
using System.Collections.Generic;
using System.Linq;
using GameLogic.Enum;

namespace DieDiceDie.Shop.Offers
{
    [Serializable]
    public sealed class StrategyTuning
    {
        public double pickGain = 1, pencilPickGain = 2, rejectLoss = 0.25, floor = 0.25;
        public int rejectThreshold = 2;
    }

    /// <summary>Run-level per-category strategy weights, raised by picks and lowered by repeated rejection (spec 5.4.1).</summary>
    public sealed class StrategyWeights
    {
        const double Tolerance = 1e-9;

        readonly StrategyTuning _t;
        readonly Dictionary<YachtPointEnum, double> _w = new Dictionary<YachtPointEnum, double>();
        readonly Dictionary<YachtPointEnum, int> _rejects = new Dictionary<YachtPointEnum, int>();

        public StrategyWeights(StrategyTuning t) => _t = t ?? new StrategyTuning();

        public double Get(YachtPointEnum c) => _w.TryGetValue(c, out double w) ? w : 1.0;

        public int RejectCount(YachtPointEnum c) => _rejects.TryGetValue(c, out int n) ? n : 0;

        public bool HasStrategy => _w.Values.Any(w => w > 1.0);

        public void Pick(CategoryAffinity a, bool pencilSlot)
        {
            double gain = pencilSlot ? _t.pencilPickGain : _t.pickGain;
            foreach (YachtPointEnum c in a.Categories)
            {
                _w[c] = Get(c) + gain * a[c];
                _rejects[c] = 0;
            }
        }

        public void RerollAway(IEnumerable<CategoryAffinity> shown)
        {
            var maxAffinity = new Dictionary<YachtPointEnum, double>();
            foreach (CategoryAffinity item in shown)
                foreach (YachtPointEnum c in item.Categories)
                    if (!maxAffinity.TryGetValue(c, out double m) || item[c] > m) maxAffinity[c] = item[c];

            foreach (var kv in maxAffinity)
            {
                int count = RejectCount(kv.Key) + 1;
                _rejects[kv.Key] = count;
                if (count >= _t.rejectThreshold)
                    _w[kv.Key] = Math.Max(_t.floor, Get(kv.Key) - _t.rejectLoss * kv.Value);
            }
        }

        public IReadOnlyCollection<YachtPointEnum> Strongest(IEnumerable<YachtPointEnum> reachable)
        {
            var candidates = reachable.Distinct().Where(c => Get(c) > 1.0).ToList();
            if (candidates.Count == 0) return Array.Empty<YachtPointEnum>();
            double max = candidates.Max(Get);
            return candidates.Where(c => Get(c) >= max - Tolerance).ToList();
        }

        public static bool IsTop(CategoryAffinity a, IReadOnlyCollection<YachtPointEnum> strongest)
            => a.Categories.Any(strongest.Contains);

        public void Reset()
        {
            _w.Clear();
            _rejects.Clear();
        }
    }
}
