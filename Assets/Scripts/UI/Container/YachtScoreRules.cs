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

        /// <summary>
        /// Most dice a category scores (user decision 2026-12-10): with more dice on the table, each category is
        /// scored on its own best five of them, so owning six or seven dice never adds a sixth die's points.
        /// </summary>
        public const int ScoredDiceCount = 5;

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

        /// <summary>
        /// Score of <paramref name="pointType"/> for these dice. With more than <see cref="ScoredDiceCount"/> dice the
        /// category takes its best five: at most five matching dice for numbers, the top five for Choice, and the best
        /// five-dice hand for the patterns. With five dice or fewer every die counts, as always.
        /// </summary>
        public static bool TryCalculate(YachtPointEnum pointType, IReadOnlyList<int> dice, out int score)
        {
            score = 0;

            if (dice == null || dice.Count == 0)
                return false;

            if (RequiresFullHand(pointType) && dice.Count < ScoredDiceCount)
                return false;

            if (TryGetNumberFace(pointType, out int numberFace))
            {
                score = System.Math.Min(CountFace(dice, numberFace), ScoredDiceCount) * numberFace;
                return true;
            }

            switch (pointType)
            {
                case YachtPointEnum.CHOICE:
                    score = SumTop(dice, ScoredDiceCount);
                    return true;
                case YachtPointEnum.FOURKIND:
                    score = BestFourOfAKind(dice);
                    return true;
                case YachtPointEnum.FULLHOUSE:
                    score = BestFullHouse(dice);
                    return true;
                case YachtPointEnum.SSTRAIGHT:
                    // Any five dice holding the run make the straight, and five dice are on the table.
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

        static int CountFace(IReadOnlyList<int> dice, int face)
        {
            int count = 0;
            foreach (int value in dice)
            {
                if (value == face)
                    count++;
            }

            return count;
        }

        /// <summary>Sum of the <paramref name="take"/> highest dice (all of them when there are no more).</summary>
        static int SumTop(IReadOnlyList<int> dice, int take)
        {
            if (dice.Count <= take)
                return SumAll(dice);

            var sorted = new int[dice.Count];
            for (int i = 0; i < sorted.Length; i++)
                sorted[i] = dice[i];
            System.Array.Sort(sorted);

            int sum = 0;
            for (int i = sorted.Length - take; i < sorted.Length; i++)
                sum += sorted[i];
            return sum;
        }

        static int SumAll(IReadOnlyList<int> dice)
        {
            if (dice == null)
                return 0;

            int sum = 0;
            foreach (int value in dice)
                sum += value;

            return sum;
        }

        /// <summary>
        /// The five-dice rule (four alike → the sum of the five dice) on the best five: four of a face plus the
        /// highest other die, for the face that gives the most. Null without four alike.
        /// </summary>
        static int[] PickFourOfAKind(IReadOnlyList<int> dice)
        {
            int[] best = null;
            int bestSum = 0;
            foreach (KeyValuePair<int, int> pair in CountFaces(dice))
            {
                if (pair.Value < 4)
                    continue;

                // The fifth die: the highest die left after setting four of this face aside.
                int fifth = pair.Value > 4 ? pair.Key : int.MinValue;
                foreach (int value in dice)
                {
                    if (value != pair.Key && value > fifth)
                        fifth = value;
                }

                if (fifth == int.MinValue)
                    continue;

                int sum = 4 * pair.Key + fifth;
                if (sum > bestSum)
                {
                    bestSum = sum;
                    best = new[] { pair.Key, pair.Key, pair.Key, pair.Key, fifth };
                }
            }

            return best;
        }

        /// <summary>
        /// The five-dice rule (three of one face and two of another, or five alike → the sum of the five dice) on the
        /// best five: the highest such five. Null when no five dice make one.
        /// </summary>
        static int[] PickFullHouse(IReadOnlyList<int> dice)
        {
            if (dice.Count < ScoredDiceCount)
                return null;

            Dictionary<int, int> counts = CountFaces(dice);
            int[] best = null;
            int bestSum = 0;
            foreach (KeyValuePair<int, int> three in counts)
            {
                // A Yacht (five of a kind) also counts as a Full House.
                if (three.Value >= 5 && 5 * three.Key > bestSum)
                {
                    bestSum = 5 * three.Key;
                    best = new[] { three.Key, three.Key, three.Key, three.Key, three.Key };
                }

                if (three.Value < 3)
                    continue;

                foreach (KeyValuePair<int, int> two in counts)
                {
                    if (two.Key == three.Key || two.Value < 2)
                        continue;

                    int sum = 3 * three.Key + 2 * two.Key;
                    if (sum > bestSum)
                    {
                        bestSum = sum;
                        best = new[] { three.Key, three.Key, three.Key, two.Key, two.Key };
                    }
                }
            }

            return best;
        }

        static int BestFourOfAKind(IReadOnlyList<int> dice) => SumAll(PickFourOfAKind(dice));

        static int BestFullHouse(IReadOnlyList<int> dice) => SumAll(PickFullHouse(dice));

        /// <summary>
        /// The dice that scored <paramref name="category"/>, ascending: the matching dice (at most five) for numbers,
        /// the top five for Choice, the five picked for Four of a Kind / Full House, the run for the straights (the
        /// highest run when there are several), the five alike for Yacht. Empty when the category scores 0 or cannot be
        /// calculated for these dice.
        /// </summary>
        public static int[] ScoringDice(YachtPointEnum category, IReadOnlyList<int> dice)
        {
            if (!TryCalculate(category, dice, out int score) || score == 0)
                return System.Array.Empty<int>();

            int[] result;
            if (TryGetNumberFace(category, out int face))
            {
                result = new int[System.Math.Min(CountFace(dice, face), ScoredDiceCount)];
                for (int i = 0; i < result.Length; i++)
                    result[i] = face;
                return result;
            }

            switch (category)
            {
                case YachtPointEnum.CHOICE:
                    result = Sorted(dice);
                    return result.Length <= ScoredDiceCount
                        ? result
                        : result[(result.Length - ScoredDiceCount)..];
                case YachtPointEnum.FOURKIND:
                    result = PickFourOfAKind(dice);
                    break;
                case YachtPointEnum.FULLHOUSE:
                    result = PickFullHouse(dice);
                    break;
                case YachtPointEnum.SSTRAIGHT:
                    result = HighestRun(dice, 4);
                    break;
                case YachtPointEnum.LSTRAIGHT:
                    result = HighestRun(dice, 5);
                    break;
                case YachtPointEnum.YACHT:
                    foreach (KeyValuePair<int, int> pair in CountFaces(dice))
                    {
                        if (pair.Value >= 5)
                            return new[] { pair.Key, pair.Key, pair.Key, pair.Key, pair.Key };
                    }

                    return System.Array.Empty<int>();
                default:
                    return System.Array.Empty<int>();
            }

            if (result == null)
                return System.Array.Empty<int>();
            System.Array.Sort(result);
            return result;
        }

        static int[] Sorted(IReadOnlyList<int> dice)
        {
            var sorted = new int[dice.Count];
            for (int i = 0; i < sorted.Length; i++)
                sorted[i] = dice[i];
            System.Array.Sort(sorted);
            return sorted;
        }

        /// <summary>The highest run of <paramref name="length"/> consecutive faces (within 1..6, as ContainsStraight), or null.</summary>
        static int[] HighestRun(IReadOnlyList<int> dice, int length)
        {
            var unique = new HashSet<int>();
            foreach (int value in dice)
                unique.Add(value);

            for (int start = 7 - length; start >= 1; start--)
            {
                bool matched = true;
                for (int offset = 0; offset < length && matched; offset++)
                    matched = unique.Contains(start + offset);

                if (!matched)
                    continue;

                var run = new int[length];
                for (int offset = 0; offset < length; offset++)
                    run[offset] = start + offset;
                return run;
            }

            return null;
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
