using DieDiceDie;
using DieDiceDie.Score;
using GameLogic.Enum;
using NUnit.Framework;

public class SubtotalBonusRulesTests
{
    [TestCase(YachtPointEnum.ONES, 3)]
    [TestCase(YachtPointEnum.SIXES, 18)]
    [TestCase(YachtPointEnum.CHOICE, 15)]
    [TestCase(YachtPointEnum.FOURKIND, 15)]
    [TestCase(YachtPointEnum.FULLHOUSE, 15)]
    [TestCase(YachtPointEnum.SSTRAIGHT, 8)]
    [TestCase(YachtPointEnum.LSTRAIGHT, 15)]
    [TestCase(YachtPointEnum.YACHT, 25)]
    [TestCase(YachtPointEnum.NONE, 0)]
    public void CategoryThreshold(YachtPointEnum category, int expected)
        => Assert.That(SubtotalBonusRules.Threshold(category), Is.EqualTo(expected));

    [Test]
    public void NumberCategoriesUseFaceTimesThree()
    {
        for (int face = 1; face <= YachtScoreRules.MaxNumberFace; face++)
            Assert.That(SubtotalBonusRules.Threshold(YachtScoreRules.NumberCategory(face)), Is.EqualTo(face * 3));
    }

    [Test]
    public void DefaultCardNeeds63()
        => Assert.That(SubtotalBonusRules.Threshold(YachtScoreRules.ContainerCategories), Is.EqualTo(63));

    [Test]
    public void DuplicatesAndShortCardsSumAsListed()
        => Assert.That(SubtotalBonusRules.Threshold(
            new[] { YachtPointEnum.YACHT, YachtPointEnum.YACHT, YachtPointEnum.SSTRAIGHT }), Is.EqualTo(58));

    [Test]
    public void RelaxLowersThresholdButNotBelowOne()
    {
        Assert.That(SubtotalBonusRules.Threshold(YachtScoreRules.ContainerCategories, 5), Is.EqualTo(58));
        Assert.That(SubtotalBonusRules.Threshold(YachtScoreRules.ContainerCategories, 500), Is.EqualTo(1));
        Assert.That(SubtotalBonusRules.Threshold(null), Is.Zero);
    }

    [Test]
    public void BonusValueScalesAndRounds()
    {
        Assert.That(SubtotalBonusRules.BonusValue(), Is.EqualTo(35));
        Assert.That(SubtotalBonusRules.BonusValue(1.5), Is.EqualTo(53)); // 52.5 rounds away from zero
    }
}
