using System;
using System.Collections.Generic;
using GameLogic.Enum;

namespace DieDiceDie.Rolls.Adjust
{
    /// <summary>
    /// Reads which open categories the player's held dice point at (spec §5.3.3). Player-side
    /// adjusters help only these candidates; no held dice means no candidates (no intervention).
    /// At most five dice are held (HoldRules.MaxHeldDice) and each category scores its best five
    /// (YachtScoreRules.ScoredDiceCount), so every held die can belong to the candidate's five.
    /// </summary>
    public static class IntentReader
    {
        const int SmallStraightLength = 4;
        const int LargeStraightLength = 5;
        const int FullHouseMaxSameCount = 3;

        /// <summary>Open categories the held dice fit, in <paramref name="open"/> order, without duplicates.</summary>
        public static List<YachtPointEnum> Candidates(IReadOnlyList<int> held, IReadOnlyList<YachtPointEnum> open)
        {
            if (held == null)
                throw new ArgumentNullException(nameof(held));
            if (open == null)
                throw new ArgumentNullException(nameof(open));

            var result = new List<YachtPointEnum>();
            if (held.Count == 0)
                return result;

            bool choiceAlone = OnlyChoiceOpen(open);
            foreach (YachtPointEnum c in open)
            {
                if (!result.Contains(c) && Fits(c, held, choiceAlone))
                    result.Add(c);
            }

            return result;
        }

        static bool Fits(YachtPointEnum c, IReadOnlyList<int> held, bool choiceAlone)
        {
            if (YachtScoreRules.TryGetNumberFace(c, out int face))
                return AllEqualTo(held, face);

            switch (c)
            {
                case YachtPointEnum.FOURKIND:
                case YachtPointEnum.YACHT:
                    return AllEqualTo(held, held[0]);
                case YachtPointEnum.FULLHOUSE:
                    return FitsFullHouse(held);
                case YachtPointEnum.SSTRAIGHT:
                    return FitsStraight(held, SmallStraightLength);
                case YachtPointEnum.LSTRAIGHT:
                    return FitsStraight(held, LargeStraightLength);
                case YachtPointEnum.CHOICE:
                    // Choice fits any hand, so it says nothing about intent unless it is all that is left.
                    return choiceAlone;
                default:
                    return false;
            }
        }

        static bool OnlyChoiceOpen(IReadOnlyList<YachtPointEnum> open)
        {
            if (open.Count == 0)
                return false;
            foreach (YachtPointEnum c in open)
            {
                if (c != YachtPointEnum.CHOICE)
                    return false;
            }

            return true;
        }

        static bool AllEqualTo(IReadOnlyList<int> held, int value)
        {
            foreach (int v in held)
            {
                if (v != value)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// At most two distinct values, none held more than three times. All-equal holds also fit,
        /// because five of a kind scores as a Full House (YachtScoreRules.TryCalculate).
        /// </summary>
        static bool FitsFullHouse(IReadOnlyList<int> held)
        {
            var counts = new Dictionary<int, int>();
            int maxCount = 0;
            foreach (int v in held)
            {
                counts.TryGetValue(v, out int n);
                counts[v] = ++n;
                maxCount = Math.Max(maxCount, n);
            }

            if (counts.Count == 1)
                return true;
            return counts.Count == 2 && maxCount <= FullHouseMaxSameCount;
        }

        /// <summary>
        /// Held values are distinct and all inside one window start..start+length−1. Windows are the
        /// ones YachtScoreRules.ContainsStraight checks (start 1 .. 7 − length, i.e. values 1..6).
        /// </summary>
        static bool FitsStraight(IReadOnlyList<int> held, int length)
        {
            var distinct = new HashSet<int>();
            int min = int.MaxValue;
            int max = int.MinValue;
            foreach (int v in held)
            {
                if (!distinct.Add(v))
                    return false;
                min = Math.Min(min, v);
                max = Math.Max(max, v);
            }

            for (int start = 1; start <= 7 - length; start++)
            {
                if (min >= start && max <= start + length - 1)
                    return true;
            }

            return false;
        }
    }
}
