using DieDiceDie;
using GameLogic.Enum;
using NUnit.Framework;

public class YachtScoreRulesTests
{
    [TestCase(YachtPointEnum.ONES, new[] { 1, 1, 2, 3, 1 }, 3)]
    [TestCase(YachtPointEnum.TWOS, new[] { 2, 2, 2, 3, 1 }, 6)]
    [TestCase(YachtPointEnum.THREES, new[] { 3, 1, 2, 3, 1 }, 6)]
    [TestCase(YachtPointEnum.FOURS, new[] { 4, 1, 2, 3, 1 }, 4)]
    [TestCase(YachtPointEnum.FIVES, new[] { 5, 5, 2, 5, 5 }, 20)]
    [TestCase(YachtPointEnum.SIXES, new[] { 6, 6, 6, 2, 1 }, 18)]
    [TestCase(YachtPointEnum.SIXES, new[] { 1, 2, 3, 4, 5 }, 0)]
    [TestCase(YachtPointEnum.CHOICE, new[] { 1, 2, 3, 4, 6 }, 16)]
    [TestCase(YachtPointEnum.FOURKIND, new[] { 3, 3, 3, 3, 5 }, 17)]
    [TestCase(YachtPointEnum.FOURKIND, new[] { 3, 3, 3, 5, 5 }, 0)]
    [TestCase(YachtPointEnum.FOURKIND, new[] { 4, 4, 4, 4, 4 }, 20)]
    [TestCase(YachtPointEnum.FULLHOUSE, new[] { 2, 2, 5, 5, 5 }, 19)]
    [TestCase(YachtPointEnum.FULLHOUSE, new[] { 2, 2, 5, 5, 6 }, 0)]
    [TestCase(YachtPointEnum.FULLHOUSE, new[] { 4, 4, 4, 4, 6 }, 0)]
    [TestCase(YachtPointEnum.FULLHOUSE, new[] { 4, 4, 4, 4, 4 }, 20)]
    [TestCase(YachtPointEnum.SSTRAIGHT, new[] { 1, 2, 3, 4, 6 }, 15)]
    [TestCase(YachtPointEnum.SSTRAIGHT, new[] { 3, 4, 5, 6, 6 }, 15)]
    [TestCase(YachtPointEnum.SSTRAIGHT, new[] { 2, 3, 4, 5, 6 }, 15)]
    [TestCase(YachtPointEnum.SSTRAIGHT, new[] { 1, 2, 3, 5, 6 }, 0)]
    [TestCase(YachtPointEnum.LSTRAIGHT, new[] { 1, 2, 3, 4, 5 }, 30)]
    [TestCase(YachtPointEnum.LSTRAIGHT, new[] { 6, 5, 4, 3, 2 }, 30)]
    [TestCase(YachtPointEnum.LSTRAIGHT, new[] { 1, 2, 3, 4, 6 }, 0)]
    [TestCase(YachtPointEnum.YACHT, new[] { 6, 6, 6, 6, 6 }, 50)]
    [TestCase(YachtPointEnum.YACHT, new[] { 6, 6, 6, 6, 5 }, 0)]
    public void TryCalculate_ScoresCategory(YachtPointEnum category, int[] dice, int expected)
    {
        Assert.That(YachtScoreRules.TryCalculate(category, dice, out int score), Is.True);
        Assert.That(score, Is.EqualTo(expected));
    }

    [TestCase(YachtPointEnum.FOURKIND)]
    [TestCase(YachtPointEnum.FULLHOUSE)]
    [TestCase(YachtPointEnum.SSTRAIGHT)]
    [TestCase(YachtPointEnum.LSTRAIGHT)]
    [TestCase(YachtPointEnum.YACHT)]
    public void TryCalculate_FullHandCategoryRejectsFourDice(YachtPointEnum category)
    {
        Assert.That(YachtScoreRules.TryCalculate(category, new[] { 1, 2, 3, 4 }, out _), Is.False);
    }

    [Test]
    public void TryCalculate_NoneIsInvalid()
    {
        Assert.That(YachtScoreRules.TryCalculate(YachtPointEnum.NONE, new[] { 1, 2, 3, 4, 5 }, out _), Is.False);
    }

    [Test]
    public void Yacht_FillsEveryNonStraightCategory()
    {
        int[] yacht = { 5, 5, 5, 5, 5 };
        foreach (YachtPointEnum category in System.Enum.GetValues(typeof(YachtPointEnum)))
        {
            if (category is YachtPointEnum.NONE or YachtPointEnum.SSTRAIGHT or YachtPointEnum.LSTRAIGHT
                || (YachtScoreRules.IsNumberCategory(category) && category != YachtPointEnum.FIVES))
                continue;
            Assert.That(YachtScoreRules.TryCalculate(category, yacht, out int score), Is.True, category.ToString());
            Assert.That(score, Is.GreaterThan(0), category.ToString());
        }
    }

    [TestCase(1, YachtPointEnum.ONES)] [TestCase(6, YachtPointEnum.SIXES)]
    [TestCase(7, YachtPointEnum.NUM7)] [TestCase(20, YachtPointEnum.NUM20)]
    public void NumberCategoryRoundTrips(int face, YachtPointEnum expected)
    {
        Assert.That(YachtScoreRules.NumberCategory(face), Is.EqualTo(expected));
        Assert.That(YachtScoreRules.TryGetNumberFace(expected, out int f) && f == face);
    }

    [TestCase(0)] [TestCase(21)]
    public void NumberCategoryOutOfRangeIsNone(int face) =>
        Assert.That(YachtScoreRules.NumberCategory(face), Is.EqualTo(YachtPointEnum.NONE));

    [Test]
    public void EightsSumOnlyEights()
    {
        Assert.That(YachtScoreRules.TryCalculate(YachtPointEnum.NUM8, new[] { 8, 8, 3, 7, 1 }, out int s));
        Assert.That(s, Is.EqualTo(16));
    }

    [Test]
    public void SpecialCategoriesAreNotNumbers() =>
        Assert.That(YachtScoreRules.IsNumberCategory(YachtPointEnum.FULLHOUSE), Is.False);

    [Test]
    public void HighNumberLogName() =>
        Assert.That(YachtScoreRules.GetLogName(YachtPointEnum.NUM12), Is.EqualTo("12s"));

    [Test]
    public void GetLogName_IgnoresLanguage()
    {
        var english = new System.Collections.Generic.Dictionary<YachtPointEnum, string>
        {
            { YachtPointEnum.ONES, "Ones" }, { YachtPointEnum.TWOS, "Twos" }, { YachtPointEnum.THREES, "Threes" },
            { YachtPointEnum.FOURS, "Fours" }, { YachtPointEnum.FIVES, "Fives" }, { YachtPointEnum.SIXES, "Sixes" },
            { YachtPointEnum.CHOICE, "Choice" }, { YachtPointEnum.FOURKIND, "4 of a Kind" },
            { YachtPointEnum.FULLHOUSE, "Full House" }, { YachtPointEnum.SSTRAIGHT, "Small Straight" },
            { YachtPointEnum.LSTRAIGHT, "Large Straight" }, { YachtPointEnum.YACHT, "Yacht" },
        };
        try
        {
            foreach (YachtPointEnum category in System.Enum.GetValues(typeof(YachtPointEnum)))
            {
                Localization.Language = "ko";
                string ko = YachtScoreRules.GetLogName(category);
                Localization.Language = "en";
                string en = YachtScoreRules.GetLogName(category);
                Assert.That(ko, Is.EqualTo(en), category.ToString());
                if (english.TryGetValue(category, out string expected))
                    Assert.That(ko, Is.EqualTo(expected), category.ToString());
            }
        }
        finally
        {
            Localization.Language = "ko";
        }
    }

    [Test]
    public void GetDisplayName_FollowsLanguage()
    {
        Localization.Unload();
        try
        {
            Localization.Language = "ko";
            Assert.That(YachtScoreRules.GetDisplayName(YachtPointEnum.THREES), Is.EqualTo("트레이"));
            Assert.That(YachtScoreRules.GetDisplayName(YachtPointEnum.NUM12), Is.EqualTo("12 칸"));
            Localization.Language = "en";
            Assert.That(YachtScoreRules.GetDisplayName(YachtPointEnum.THREES), Is.EqualTo("Threes"));
            Assert.That(YachtScoreRules.GetDisplayName(YachtPointEnum.NUM12), Is.EqualTo("12s"));
            Assert.That(YachtScoreRules.GetDisplayName(YachtPointEnum.FOURKIND), Is.EqualTo("4 of a Kind"));
        }
        finally
        {
            Localization.Unload();
            Localization.Language = "ko";
        }
    }

    [Test]
    public void SerializedValuesOfExistingCategoriesAreUnchanged()
    {
        Assert.That((int)YachtPointEnum.YACHT, Is.EqualTo(11));
        Assert.That((int)YachtPointEnum.NONE, Is.EqualTo(12));
        Assert.That((int)YachtPointEnum.NUM7, Is.EqualTo(13));
        Assert.That((int)YachtPointEnum.NUM20, Is.EqualTo(26));
    }
}
