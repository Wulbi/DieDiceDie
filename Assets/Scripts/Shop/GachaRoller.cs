using System;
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

            int total = 0;
            foreach (var (_, weight) in ShopTuning.GachaWeights)
                total += Math.Max(0, weight);

            var offers = new DieKind[ShopTuning.GachaOfferCount];
            for (int i = 0; i < offers.Length; i++)
                offers[i] = Pick(random, total);
            return offers;
        }

        static DieKind Pick(Random random, int total)
        {
            double roll = random.NextDouble() * total;
            DieKind last = ShopTuning.GachaWeights[0].Kind;
            foreach (var (kind, weight) in ShopTuning.GachaWeights)
            {
                if (weight <= 0) continue;
                last = kind;
                roll -= weight;
                if (roll < 0) return kind;
            }
            return last;
        }
    }
}
