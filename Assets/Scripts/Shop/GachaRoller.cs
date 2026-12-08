using System;
using System.Collections.Generic;
using DieDiceDie.Dice;

namespace DieDiceDie.Shop
{
    /// <summary>Draws the gacha's dice offers: weighted sampling with replacement.</summary>
    public static class GachaRoller
    {
        public static DieKind[] Roll(Random random)
        {
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            var weights = new double[ShopTuning.GachaWeights.Count];
            int total = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                int weight = ShopTuning.GachaWeights[i].Weight;
                weights[i] = weight;
                total += Math.Max(0, weight);
            }

            var offers = new DieKind[ShopTuning.GachaOfferCount];
            for (int i = 0; i < offers.Length; i++)
            {
                int index = PickIndex(random, weights, total);
                offers[i] = ShopTuning.GachaWeights[index < 0 ? 0 : index].Kind;
            }
            return offers;
        }

        /// <summary>
        /// One weighted pick, shared with ShopOfferDrawer: ticket = NextDouble() x total, then cumulative
        /// subtraction over the positive weights. Always consumes exactly one NextDouble().
        /// Returns the last positive index on rounding overrun, or -1 when no weight is positive.
        /// </summary>
        internal static int PickIndex(Random random, IReadOnlyList<double> weights, double total)
        {
            double roll = random.NextDouble() * total;
            int last = -1;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0) continue;
                last = i;
                roll -= weights[i];
                if (roll < 0) return i;
            }
            return last;
        }
    }
}
