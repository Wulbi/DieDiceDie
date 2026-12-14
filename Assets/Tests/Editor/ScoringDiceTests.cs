using System;
using System.Linq;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class ScoringDiceTests
    {
        [TestCase(YachtPointEnum.ONES, new[] { 1, 1, 6, 6, 6, 6 }, new[] { 1, 1 })]
        [TestCase(YachtPointEnum.SIXES, new[] { 6, 6, 6, 6, 6, 6, 1 }, new[] { 6, 6, 6, 6, 6 })]
        [TestCase(YachtPointEnum.CHOICE, new[] { 1, 2, 3, 4, 5, 6, 6 }, new[] { 3, 4, 5, 6, 6 })]
        [TestCase(YachtPointEnum.FOURKIND, new[] { 4, 4, 4, 4, 1 }, new[] { 1, 4, 4, 4, 4 })]
        [TestCase(YachtPointEnum.FOURKIND, new[] { 2, 2, 2, 2, 6, 6, 6 }, new[] { 2, 2, 2, 2, 6 })]
        [TestCase(YachtPointEnum.FULLHOUSE, new[] { 3, 3, 3, 5, 5, 6 }, new[] { 3, 3, 3, 5, 5 })]
        [TestCase(YachtPointEnum.SSTRAIGHT, new[] { 1, 2, 3, 4, 6 }, new[] { 1, 2, 3, 4 })]
        [TestCase(YachtPointEnum.SSTRAIGHT, new[] { 2, 3, 4, 5, 6 }, new[] { 3, 4, 5, 6 })]
        [TestCase(YachtPointEnum.LSTRAIGHT, new[] { 1, 2, 3, 4, 5, 6 }, new[] { 2, 3, 4, 5, 6 })]
        [TestCase(YachtPointEnum.YACHT, new[] { 5, 5, 5, 5, 5, 2 }, new[] { 5, 5, 5, 5, 5 })]
        [TestCase(YachtPointEnum.YACHT, new[] { 5, 5, 5, 5, 2 }, new int[0])]
        [TestCase(YachtPointEnum.NUM7, new[] { 7, 7, 3 }, new[] { 7, 7 })]
        [TestCase(YachtPointEnum.ONES, new[] { 2, 3 }, new int[0])]
        public void ScoringDice_PerCategory(YachtPointEnum c, int[] dice, int[] expected) =>
            CollectionAssert.AreEqual(expected, YachtScoreRules.ScoringDice(c, dice));

        [Test]
        public void ScoringDice_SumMatchesScoreForSummedCategories()
        {
            var rng = new Random(20261211);
            YachtPointEnum[] summed =
            {
                YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES, YachtPointEnum.FOURS,
                YachtPointEnum.FIVES, YachtPointEnum.SIXES, YachtPointEnum.CHOICE, YachtPointEnum.FOURKIND,
                YachtPointEnum.FULLHOUSE,
            };

            for (int hand = 0; hand < 500; hand++)
            {
                var dice = new int[rng.Next(5, 8)];
                for (int i = 0; i < dice.Length; i++)
                    dice[i] = rng.Next(1, 7);

                foreach (YachtPointEnum c in summed)
                {
                    YachtScoreRules.TryCalculate(c, dice, out int score);
                    Assert.AreEqual(score, YachtScoreRules.ScoringDice(c, dice).Sum(),
                        $"{c} for [{string.Join(",", dice)}]");
                }
            }
        }
    }
}
