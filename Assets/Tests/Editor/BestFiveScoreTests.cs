using System;
using System.Collections.Generic;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    /// <summary>
    /// With more than five dice, each category scores its own best five (user decision 2026-12-10). The oracle is the
    /// five-dice rule from before that decision, applied to every five-dice subset.
    /// </summary>
    public class BestFiveScoreTests
    {
        static readonly YachtPointEnum[] Specials =
        {
            YachtPointEnum.CHOICE, YachtPointEnum.FOURKIND, YachtPointEnum.FULLHOUSE,
            YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT, YachtPointEnum.YACHT,
        };

        static int Score(YachtPointEnum c, params int[] dice)
        {
            Assert.That(YachtScoreRules.TryCalculate(c, dice, out int score), Is.True, c.ToString());
            return score;
        }

        [Test] public void SevenSixes_ScoreFiveOfThem()
        {
            int[] sixes = { 6, 6, 6, 6, 6, 6, 6 };
            Assert.That(Score(YachtPointEnum.SIXES, sixes), Is.EqualTo(30));
            Assert.That(Score(YachtPointEnum.YACHT, sixes), Is.EqualTo(YachtScoreRules.YachtScore));
            Assert.That(Score(YachtPointEnum.CHOICE, sixes), Is.EqualTo(30));
            Assert.That(Score(YachtPointEnum.FOURKIND, sixes), Is.EqualTo(30));
            Assert.That(Score(YachtPointEnum.FULLHOUSE, sixes), Is.EqualTo(30));
        }

        [Test] public void NumberCategories_CountAtMostFiveDice()
        {
            Assert.That(Score(YachtPointEnum.ONES, 1, 1, 1, 1, 1, 1, 1), Is.EqualTo(5));
            Assert.That(Score(YachtPointEnum.SIXES, 6, 6, 6, 6, 6, 6, 2), Is.EqualTo(30));
            Assert.That(Score(YachtPointEnum.NUM8, 8, 8, 8, 8, 8, 8), Is.EqualTo(40));
            Assert.That(Score(YachtPointEnum.NUM20, 20, 20, 20, 20, 20, 20), Is.EqualTo(100));
            Assert.That(Score(YachtPointEnum.SIXES, 6, 6, 6, 1, 2, 3, 4), Is.EqualTo(18));
        }

        [Test] public void Choice_SevenDice_SumsTopFive()
        {
            Assert.That(Score(YachtPointEnum.CHOICE, 6, 1, 5, 2, 4, 3, 6), Is.EqualTo(6 + 6 + 5 + 4 + 3));
            Assert.That(Score(YachtPointEnum.CHOICE, 20, 1, 1, 1, 1, 1), Is.EqualTo(24));
        }

        [TestCase(YachtPointEnum.SSTRAIGHT, new[] { 6, 1, 6, 2, 3, 4 }, 15)]
        [TestCase(YachtPointEnum.SSTRAIGHT, new[] { 1, 1, 1, 3, 4, 5, 6 }, 15)]
        [TestCase(YachtPointEnum.SSTRAIGHT, new[] { 1, 1, 2, 2, 5, 6, 6 }, 0)]
        [TestCase(YachtPointEnum.LSTRAIGHT, new[] { 6, 6, 2, 3, 4, 5 }, 30)]
        [TestCase(YachtPointEnum.LSTRAIGHT, new[] { 1, 1, 2, 3, 3, 4, 5 }, 30)]
        [TestCase(YachtPointEnum.LSTRAIGHT, new[] { 1, 2, 3, 4, 6, 6, 6 }, 0)]
        public void Straights_FoundInAnyFiveDice(YachtPointEnum c, int[] dice, int expected)
        {
            Assert.That(Score(c, dice), Is.EqualTo(expected));
        }

        [Test] public void FourOfAKind_SixFours_TakesFiveDice()
        {
            // The five-dice convention: four of a kind scores the sum of its five dice.
            Assert.That(Score(YachtPointEnum.FOURKIND, 4, 4, 4, 4, 4, 4), Is.EqualTo(20));
            Assert.That(Score(YachtPointEnum.FOURKIND, 4, 4, 4, 4, 4, 4, 6), Is.EqualTo(4 * 4 + 6));
            Assert.That(Score(YachtPointEnum.FOURKIND, 4, 4, 4, 4, 1, 2, 6), Is.EqualTo(4 * 4 + 6));
            Assert.That(Score(YachtPointEnum.FOURKIND, 4, 4, 4, 1, 2, 6, 6), Is.EqualTo(0));
            // Two candidate quadruples are impossible with seven dice, but four 2s next to three 6s still take a 6.
            Assert.That(Score(YachtPointEnum.FOURKIND, 2, 2, 2, 2, 6, 6, 6), Is.EqualTo(2 * 4 + 6));
        }

        [Test] public void FullHouse_SevenDice_TakesBestFive()
        {
            Assert.That(Score(YachtPointEnum.FULLHOUSE, 3, 3, 3, 4, 4, 4, 1), Is.EqualTo(3 * 4 + 2 * 3));
            Assert.That(Score(YachtPointEnum.FULLHOUSE, 5, 5, 5, 5, 2, 2, 1), Is.EqualTo(3 * 5 + 2 * 2));
            Assert.That(Score(YachtPointEnum.FULLHOUSE, 2, 2, 6, 6, 6, 6, 6), Is.EqualTo(30)); // five 6s beat 6-6-6-2-2
            Assert.That(Score(YachtPointEnum.FULLHOUSE, 1, 1, 6, 6, 6, 6, 2), Is.EqualTo(3 * 6 + 2 * 1));
            Assert.That(Score(YachtPointEnum.FULLHOUSE, 1, 2, 3, 6, 6, 6, 6), Is.EqualTo(0));
        }

        [Test] public void FewerThanFiveDice_Unchanged()
        {
            Assert.That(Score(YachtPointEnum.CHOICE, 6, 6, 6), Is.EqualTo(18));
            Assert.That(Score(YachtPointEnum.SIXES, 6, 6, 6, 6), Is.EqualTo(24));
            Assert.That(YachtScoreRules.TryCalculate(YachtPointEnum.YACHT, new[] { 6, 6, 6, 6 }, out _), Is.False);
        }

        [Test] public void FiveDice_MatchTheOldFormula_Random()
        {
            var random = new Random(17);
            for (int hand = 0; hand < 20000; hand++)
            {
                int[] dice = RandomHand(random, 5);
                foreach (YachtPointEnum c in Enum.GetValues(typeof(YachtPointEnum)))
                {
                    bool valid = YachtScoreRules.TryCalculate(c, dice, out int score);
                    bool oldValid = OldTryCalculate(c, dice, out int oldScore);
                    Assert.That(valid, Is.EqualTo(oldValid), $"{c} [{string.Join(",", dice)}]");
                    Assert.That(score, Is.EqualTo(oldScore), $"{c} [{string.Join(",", dice)}]");
                }
            }
        }

        [TestCase(6)]
        [TestCase(7)]
        public void MoreDice_EqualTheBestFiveDiceSubset_Random(int count)
        {
            var random = new Random(23 + count);
            for (int hand = 0; hand < 4000; hand++)
            {
                int[] dice = RandomHand(random, count);
                foreach (YachtPointEnum c in Enum.GetValues(typeof(YachtPointEnum)))
                {
                    if (c == YachtPointEnum.NONE)
                        continue;
                    Assert.That(YachtScoreRules.TryCalculate(c, dice, out int score), Is.True, c.ToString());
                    Assert.That(score, Is.EqualTo(BestOfFiveSubsets(c, dice)), $"{c} [{string.Join(",", dice)}]");
                }
            }
        }

        [Test] public void SpecialCategories_NeverExceedTheirFiveDiceMaximum()
        {
            int[] high = { 20, 20, 20, 20, 20, 20, 20 };
            foreach (YachtPointEnum c in Specials)
                Assert.That(Score(c, high), Is.EqualTo(BestOfFiveSubsets(c, high)), c.ToString());
        }

        /// <summary>Mostly D6-range hands (so patterns occur), some with values up to 20 (pencil-written numbers).</summary>
        static int[] RandomHand(Random random, int count)
        {
            int[] tops = { 3, 6, 6, 6, 8, 20 };
            int top = tops[random.Next(tops.Length)];
            var dice = new int[count];
            for (int i = 0; i < count; i++)
                dice[i] = random.Next(1, top + 1);
            return dice;
        }

        /// <summary>Best score of the old five-dice rule over every five-dice subset (the brute-force oracle).</summary>
        public static int BestOfFiveSubsets(YachtPointEnum c, IReadOnlyList<int> dice)
        {
            if (dice.Count <= 5)
                return OldTryCalculate(c, dice, out int all) ? all : 0;

            int best = 0;
            int n = dice.Count;
            var subset = new int[5];
            for (int mask = 0; mask < 1 << n; mask++)
            {
                if (PopCount(mask) != 5)
                    continue;
                int at = 0;
                for (int i = 0; i < n; i++)
                {
                    if ((mask & (1 << i)) != 0)
                        subset[at++] = dice[i];
                }

                if (OldTryCalculate(c, subset, out int score))
                    best = Math.Max(best, score);
            }

            return best;
        }

        static int PopCount(int mask)
        {
            int count = 0;
            for (; mask != 0; mask &= mask - 1)
                count++;
            return count;
        }

        // ---- The rule before Task 17, verbatim (all dice count). Only used on five dice or fewer here. ----

        static bool OldTryCalculate(YachtPointEnum pointType, IReadOnlyList<int> dice, out int score)
        {
            score = 0;
            if (dice == null || dice.Count == 0)
                return false;
            if (YachtScoreRules.RequiresFullHand(pointType) && dice.Count < 5)
                return false;
            if (YachtScoreRules.TryGetNumberFace(pointType, out int numberFace))
            {
                foreach (int v in dice)
                {
                    if (v == numberFace)
                        score += v;
                }

                return true;
            }

            switch (pointType)
            {
                case YachtPointEnum.CHOICE:
                    score = SumAll(dice);
                    return true;
                case YachtPointEnum.FOURKIND:
                    score = MaxSameCount(dice) >= 4 ? SumAll(dice) : 0;
                    return true;
                case YachtPointEnum.FULLHOUSE:
                    score = OldFullHouse(dice) ? SumAll(dice) : 0;
                    return true;
                case YachtPointEnum.SSTRAIGHT:
                    score = OldStraight(dice, 4) ? YachtScoreRules.SmallStraightScore : 0;
                    return true;
                case YachtPointEnum.LSTRAIGHT:
                    score = OldStraight(dice, 5) ? YachtScoreRules.LargeStraightScore : 0;
                    return true;
                case YachtPointEnum.YACHT:
                    score = MaxSameCount(dice) >= 5 ? YachtScoreRules.YachtScore : 0;
                    return true;
                default:
                    return false;
            }
        }

        static int SumAll(IReadOnlyList<int> dice)
        {
            int sum = 0;
            foreach (int v in dice)
                sum += v;
            return sum;
        }

        static Dictionary<int, int> Counts(IReadOnlyList<int> dice)
        {
            var counts = new Dictionary<int, int>();
            foreach (int v in dice)
            {
                if (!counts.TryAdd(v, 1))
                    counts[v]++;
            }

            return counts;
        }

        static int MaxSameCount(IReadOnlyList<int> dice)
        {
            int max = 0;
            foreach (int count in Counts(dice).Values)
                max = Math.Max(max, count);
            return max;
        }

        static bool OldFullHouse(IReadOnlyList<int> dice)
        {
            if (dice.Count < 5)
                return false;
            if (MaxSameCount(dice) >= 5)
                return true;
            bool three = false, two = false;
            foreach (int count in Counts(dice).Values)
            {
                if (count >= 3)
                    three = true;
                else if (count >= 2)
                    two = true;
            }

            return three && two;
        }

        static bool OldStraight(IReadOnlyList<int> dice, int length)
        {
            if (dice.Count < length)
                return false;
            var unique = new HashSet<int>(dice);
            for (int start = 1; start <= 7 - length; start++)
            {
                bool matched = true;
                for (int offset = 0; offset < length && matched; offset++)
                    matched = unique.Contains(start + offset);
                if (matched)
                    return true;
            }

            return false;
        }
    }
}
