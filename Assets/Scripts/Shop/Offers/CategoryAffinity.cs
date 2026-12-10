using System.Collections.Generic;
using GameLogic.Enum;

namespace DieDiceDie.Shop.Offers
{
    /// <summary>How strongly an item points at each scoring category (0 = not at all, 1 = fully).</summary>
    public sealed class CategoryAffinity
    {
        public static readonly CategoryAffinity None = new CategoryAffinity(new Dictionary<YachtPointEnum, double>());

        readonly Dictionary<YachtPointEnum, double> _values;

        CategoryAffinity(Dictionary<YachtPointEnum, double> values) => _values = values;

        public double this[YachtPointEnum c] => _values.TryGetValue(c, out double a) ? a : 0.0;

        public IEnumerable<YachtPointEnum> Categories => _values.Keys;

        /// <summary>Builds an affinity; entries with a non-positive value are dropped, repeats keep the larger value.</summary>
        public static CategoryAffinity Of(params (YachtPointEnum c, double a)[] items)
        {
            var values = new Dictionary<YachtPointEnum, double>();
            foreach (var (c, a) in items)
            {
                if (a <= 0) continue;
                if (!values.TryGetValue(c, out double old) || a > old) values[c] = a;
            }
            return values.Count == 0 ? None : new CategoryAffinity(values);
        }
    }
}
