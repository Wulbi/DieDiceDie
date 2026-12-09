using System;
using System.Collections.Generic;
using GameLogic.Enum;

namespace DieDiceDie.Score
{
    /// <summary>
    /// The scorecard's subtotal bonus: each slot asks for about half of the best dice score its category can
    /// give (number categories ask for three of their face, as in Yacht), and a card whose dice scores add up
    /// to the sum of those earns the bonus. Sticker-modified scores never count toward it.
    /// </summary>
    public static class SubtotalBonusRules
    {
        public const int BaseBonus = 35;

        /// <summary>Dice score one slot of <paramref name="category"/> adds to the card's threshold.</summary>
        public static int Threshold(YachtPointEnum category)
        {
            if (YachtScoreRules.TryGetNumberFace(category, out int face))
                return face * 3;

            return category switch
            {
                YachtPointEnum.CHOICE => 15,
                YachtPointEnum.FOURKIND => 15,
                YachtPointEnum.FULLHOUSE => 15,
                YachtPointEnum.SSTRAIGHT => 8,
                YachtPointEnum.LSTRAIGHT => 15,
                YachtPointEnum.YACHT => 25,
                _ => 0,
            };
        }

        /// <summary>
        /// Dice subtotal a card with these slots needs. <paramref name="relax"/> lowers it (a future sticker
        /// effect) but never below 1. An empty card has no threshold (0).
        /// </summary>
        public static int Threshold(IReadOnlyList<YachtPointEnum> categories, int relax = 0)
        {
            if (categories == null || categories.Count == 0)
                return 0;

            int sum = 0;
            for (int i = 0; i < categories.Count; i++)
                sum += Threshold(categories[i]);
            return Math.Max(1, sum - relax);
        }

        /// <summary>Bonus points, scaled by <paramref name="multiplier"/> (a future sticker effect).</summary>
        public static int BonusValue(double multiplier = 1.0)
        {
            return (int)Math.Round(BaseBonus * multiplier, MidpointRounding.AwayFromZero);
        }
    }
}
