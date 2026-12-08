using System.Collections.Generic;
using System.Globalization;
using GameLogic.Enum;

namespace DieDiceDie
{
    public static class YachtScoreRules
    {
        public const int SmallStraightScore = 15;
        public const int LargeStraightScore = 30;
        public const int YachtScore = 50;
        public const int MaxNumberFace = 20;

        public static bool TryGetNumberFace(YachtPointEnum c, out int face)
        {
            if (c >= YachtPointEnum.ONES && c <= YachtPointEnum.SIXES)
            {
                face = (int)c + 1;
                return true;
            }

            if (c >= YachtPointEnum.NUM7 && c <= YachtPointEnum.NUM20)
            {
                face = (int)c - (int)YachtPointEnum.NUM7 + 7;
                return true;
            }

            face = 0;
            return false;
        }

        public static bool IsNumberCategory(YachtPointEnum c) => TryGetNumberFace(c, out _);

        public static YachtPointEnum NumberCategory(int face)
        {
            if (face >= 1 && face <= 6)
                return (YachtPointEnum)(face - 1);
            if (face >= 7 && face <= MaxNumberFace)
                return (YachtPointEnum)((int)YachtPointEnum.NUM7 + face - 7);
            return YachtPointEnum.NONE;
        }

        public static readonly YachtPointEnum[] ContainerCategories =
        {
            YachtPointEnum.ONES,
            YachtPointEnum.TWOS,
            YachtPointEnum.THREES,
            YachtPointEnum.FOURS,
            YachtPointEnum.FIVES,
            YachtPointEnum.SIXES,
        };

        // Language-independent English name: what play-log CSVs and persisted records store.
        public static string GetLogName(YachtPointEnum pointType)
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
                _ => TryGetNumberFace(pointType, out int face) ? $"{face.ToString(CultureInfo.InvariantCulture)}s" : string.Empty,
            };
        }

        // Translation key (+ format args) for the on-screen name; pass to LocalizedText.SetKey.
        public static (string key, object[] args) GetDisplayText(YachtPointEnum pointType)
        {
            switch (pointType)
            {
                case YachtPointEnum.ONES: return ("category.ones", System.Array.Empty<object>());
                case YachtPointEnum.TWOS: return ("category.twos", System.Array.Empty<object>());
                case YachtPointEnum.THREES: return ("category.threes", System.Array.Empty<object>());
                case YachtPointEnum.FOURS: return ("category.fours", System.Array.Empty<object>());
                case YachtPointEnum.FIVES: return ("category.fives", System.Array.Empty<object>());
                case YachtPointEnum.SIXES: return ("category.sixes", System.Array.Empty<object>());
                case YachtPointEnum.CHOICE: return ("category.choice", System.Array.Empty<object>());
                case YachtPointEnum.FOURKIND: return ("category.four_kind", System.Array.Empty<object>());
                case YachtPointEnum.FULLHOUSE: return ("category.full_house", System.Array.Empty<object>());
                case YachtPointEnum.SSTRAIGHT: return ("category.small_straight", System.Array.Empty<object>());
                case YachtPointEnum.LSTRAIGHT: return ("category.large_straight", System.Array.Empty<object>());
                case YachtPointEnum.YACHT: return ("category.yacht", System.Array.Empty<object>());
            }

            if (TryGetNumberFace(pointType, out int face))
                return ("category.number", new object[] { face.ToString(CultureInfo.InvariantCulture) });
            return (null, System.Array.Empty<object>());
        }

        public static string GetDisplayName(YachtPointEnum pointType)
        {
            var (key, args) = GetDisplayText(pointType);
            return key == null ? string.Empty : Localization.Get(key, args);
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

            if (TryGetNumberFace(pointType, out int numberFace))
            {
                score = SumFace(dice, numberFace);
                return true;
            }

            switch (pointType)
            {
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
