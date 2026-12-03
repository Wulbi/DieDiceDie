using System.Collections.Generic;
using GameLogic.Enum;

namespace DieDiceDie
{
    public static class YachtScoreRules
    {
        public const int SmallStraightScore = 15;
        public const int LargeStraightScore = 30;
        public const int YachtScore = 50;

        public static readonly YachtPointEnum[] ContainerCategories =
        {
            YachtPointEnum.ONES,
            YachtPointEnum.TWOS,
            YachtPointEnum.THREES,
            YachtPointEnum.FOURS,
            YachtPointEnum.FIVES,
            YachtPointEnum.SIXES,
        };

        public static bool IsContainerCategory(YachtPointEnum pointType)
        {
            foreach (YachtPointEnum category in ContainerCategories)
            {
                if (category == pointType)
                    return true;
            }

            return false;
        }

        public static string GetDisplayName(YachtPointEnum pointType)
        {
            return pointType switch
            {
                YachtPointEnum.ONES => "Ones",
                YachtPointEnum.TWOS => "Twos",
                YachtPointEnum.THREES => "Threes",
                YachtPointEnum.FOURS => "Fours",
                YachtPointEnum.FIVES => "Fives",
                YachtPointEnum.SIXES => "Sixes",
                YachtPointEnum.CHOICE => "Choice",
                YachtPointEnum.FOURKIND => "4 of a Kind",
                YachtPointEnum.FULLHOUSE => "Full House",
                YachtPointEnum.SSTRAIGHT => "Small Straight",
                YachtPointEnum.LSTRAIGHT => "Large Straight",
                YachtPointEnum.YACHT => "Yacht",
                _ => string.Empty,
            };
        }

        public static bool RequiresFullHand(YachtPointEnum pointType)
        {
            return pointType is YachtPointEnum.FOURKIND
                or YachtPointEnum.FULLHOUSE
                or YachtPointEnum.SSTRAIGHT
                or YachtPointEnum.LSTRAIGHT
                or YachtPointEnum.YACHT;
        }

        public static bool TryCalculate(YachtPointEnum pointType, IReadOnlyList<int> dice, out int score)
        {
            score = 0;

            if (dice == null || dice.Count == 0)
                return false;

            if (RequiresFullHand(pointType) && dice.Count < 5)
                return false;

            switch (pointType)
            {
                case YachtPointEnum.ONES:
                    score = SumFace(dice, 1);
                    return true;
                case YachtPointEnum.TWOS:
                    score = SumFace(dice, 2);
                    return true;
                case YachtPointEnum.THREES:
                    score = SumFace(dice, 3);
                    return true;
                case YachtPointEnum.FOURS:
                    score = SumFace(dice, 4);
                    return true;
                case YachtPointEnum.FIVES:
                    score = SumFace(dice, 5);
                    return true;
                case YachtPointEnum.SIXES:
                    score = SumFace(dice, 6);
                    return true;
                case YachtPointEnum.CHOICE:
                    score = SumAll(dice);
                    return true;
                case YachtPointEnum.FOURKIND:
                    score = HasFourOfAKind(dice) ? SumAll(dice) : 0;
                    return true;
                case YachtPointEnum.FULLHOUSE:
                    score = HasFullHouse(dice) ? SumAll(dice) : 0;
                    return true;
                case YachtPointEnum.SSTRAIGHT:
                    score = HasSmallStraight(dice) ? SmallStraightScore : 0;
                    return true;
                case YachtPointEnum.LSTRAIGHT:
                    score = HasLargeStraight(dice) ? LargeStraightScore : 0;
                    return true;
                case YachtPointEnum.YACHT:
                    score = HasYacht(dice) ? YachtScore : 0;
                    return true;
                default:
                    return false;
            }
        }

        static int SumFace(IReadOnlyList<int> dice, int face)
        {
            int sum = 0;
            foreach (int value in dice)
            {
                if (value == face)
                    sum += value;
            }

            return sum;
        }

        static int SumAll(IReadOnlyList<int> dice)
        {
            int sum = 0;
            foreach (int value in dice)
                sum += value;

            return sum;
        }

        static bool HasFourOfAKind(IReadOnlyList<int> dice)
        {
            return GetMaxSameCount(dice) >= 4;
        }

        static bool HasFullHouse(IReadOnlyList<int> dice)
        {
            if (dice.Count < 5)
                return false;

            // A Yacht (five of a kind) also counts as a Full House.
            if (HasYacht(dice))
                return true;

            var counts = CountFaces(dice);
            bool hasThree = false;
            bool hasTwo = false;

            foreach (int count in counts.Values)
            {
                if (count >= 3)
                    hasThree = true;
                else if (count >= 2)
                    hasTwo = true;
            }

            return hasThree && hasTwo;
        }

        static bool HasSmallStraight(IReadOnlyList<int> dice)
        {
            return ContainsStraight(dice, 4);
        }

        static bool HasLargeStraight(IReadOnlyList<int> dice)
        {
            return ContainsStraight(dice, 5);
        }

        static bool ContainsStraight(IReadOnlyList<int> dice, int length)
        {
            if (dice.Count < length)
                return false;

            var unique = new HashSet<int>();
            foreach (int value in dice)
                unique.Add(value);

            for (int start = 1; start <= 7 - length; start++)
            {
                bool matched = true;
                for (int offset = 0; offset < length; offset++)
                {
                    if (unique.Contains(start + offset))
                        continue;

                    matched = false;
                    break;
                }

                if (matched)
                    return true;
            }

            return false;
        }

        static bool HasYacht(IReadOnlyList<int> dice)
        {
            return GetMaxSameCount(dice) >= 5;
        }

        static int GetMaxSameCount(IReadOnlyList<int> dice)
        {
            int maxCount = 0;
            foreach (int count in CountFaces(dice).Values)
            {
                if (count > maxCount)
                    maxCount = count;
            }

            return maxCount;
        }

        static Dictionary<int, int> CountFaces(IReadOnlyList<int> dice)
        {
            var counts = new Dictionary<int, int>();
            foreach (int value in dice)
            {
                if (!counts.TryAdd(value, 1))
                    counts[value]++;
            }

            return counts;
        }
    }
}
