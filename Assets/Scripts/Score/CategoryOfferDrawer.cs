using System;
using System.Collections.Generic;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Score
{
    [Serializable]
    public struct CategoryOfferWeight
    {
        public YachtPointEnum category;
        [Min(0)] public int weight;
    }

    /// <summary>
    /// Draws the pencil shop's category offers: weighted sampling without replacement.
    /// </summary>
    public static class CategoryOfferDrawer
    {
        public const int DefaultOfferCount = 3;

        public static CategoryOfferWeight[] CreateDefaultWeights() => new[]
        {
            new CategoryOfferWeight { category = YachtPointEnum.ONES, weight = 10 },
            new CategoryOfferWeight { category = YachtPointEnum.TWOS, weight = 10 },
            new CategoryOfferWeight { category = YachtPointEnum.THREES, weight = 10 },
            new CategoryOfferWeight { category = YachtPointEnum.FOURS, weight = 10 },
            new CategoryOfferWeight { category = YachtPointEnum.FIVES, weight = 10 },
            new CategoryOfferWeight { category = YachtPointEnum.SIXES, weight = 10 },
            new CategoryOfferWeight { category = YachtPointEnum.CHOICE, weight = 6 },
            new CategoryOfferWeight { category = YachtPointEnum.SSTRAIGHT, weight = 4 },
            new CategoryOfferWeight { category = YachtPointEnum.FOURKIND, weight = 3 },
            new CategoryOfferWeight { category = YachtPointEnum.FULLHOUSE, weight = 3 },
            new CategoryOfferWeight { category = YachtPointEnum.LSTRAIGHT, weight = 2 },
            new CategoryOfferWeight { category = YachtPointEnum.YACHT, weight = 1 },
        };

        /// <param name="playerCategories">
        /// The player's current scorecard categories. Not used yet: reserved for a later
        /// strategy-based adjustment of the weights.
        /// </param>
        public static List<YachtPointEnum> Draw(IReadOnlyList<CategoryOfferWeight> weights,
            IReadOnlyList<YachtPointEnum> playerCategories, int count, System.Random random)
        {
            if (random == null)
                throw new ArgumentNullException(nameof(random));

            var pool = new List<YachtPointEnum>();
            var poolWeights = new List<int>();
            if (weights != null)
            {
                foreach (CategoryOfferWeight entry in weights)
                {
                    if (entry.weight <= 0 || entry.category == YachtPointEnum.NONE
                        || !Enum.IsDefined(typeof(YachtPointEnum), entry.category))
                        continue;
                    int index = pool.IndexOf(entry.category);
                    if (index >= 0)
                    {
                        poolWeights[index] += entry.weight;
                        continue;
                    }

                    pool.Add(entry.category);
                    poolWeights.Add(entry.weight);
                }
            }

            var offers = new List<YachtPointEnum>(Math.Max(0, count));
            while (offers.Count < count && pool.Count > 0)
            {
                long total = 0;
                foreach (int w in poolWeights)
                    total += w;

                double ticket = random.NextDouble() * total;
                int pick = pool.Count - 1;
                for (int i = 0; i < pool.Count; i++)
                {
                    ticket -= poolWeights[i];
                    if (ticket < 0)
                    {
                        pick = i;
                        break;
                    }
                }

                offers.Add(pool[pick]);
                pool.RemoveAt(pick);
                poolWeights.RemoveAt(pick);
            }

            return offers;
        }
    }
}
