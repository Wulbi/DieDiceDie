using System;
using System.Collections.Generic;
using DieDiceDie;
using DieDiceDie.Score;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

public class StickerBlockTests
{
    static StickerSpec Spec(string key, StickerReward reward, params StickerCondition[] conditions) =>
        new StickerSpec(key, conditions, reward, "name", "desc", null);

    static int Score(IReadOnlyList<StickerSpec> specs, YachtPointEnum category, int[] dice,
        int rerolls = 0, bool last = false)
    {
        var evaluator = new YachtScoreEvaluator(() => StickerSlotModifiers.Build(specs));
        var context = new ScoreContext(category, dice, rerolls, last, null);
        return evaluator.Evaluate(context).CategoryScore;
    }

    [Test]
    public void CategoryFlat_MatchesLegacy()
    {
        var specs = new[] { Spec("ONES.flat", new SlotFlatReward(5), new CategoryIsCondition(YachtPointEnum.ONES)) };
        int[] dice = { 1, 1, 1, 2, 3 };
        Assert.AreEqual(8, Score(specs, YachtPointEnum.ONES, dice));
        Assert.AreEqual(2, Score(specs, YachtPointEnum.TWOS, dice));
    }

    [Test]
    public void SlotMultByFace_EqualsLegacyFormula()
    {
        var reward = new SlotMultByFaceReward(3);
        for (int n = 1; n <= 20; n++)
        {
            YachtPointEnum c = YachtScoreRules.NumberCategory(n);
            Assert.AreEqual(1.0 + 3.0 / n, reward.FactorFor(c), "face " + n);
        }
        Assert.AreEqual(1.0, reward.FactorFor(YachtPointEnum.CHOICE));
    }

    [Test]
    public void FaceCount_CountsOnlyScoringDice()
    {
        var specs = new[] { Spec("x", new SlotFlatReward(10), new FaceCountAtLeastCondition(6, 3)) };
        int[] dice = { 1, 1, 6, 6, 6 };
        Assert.AreEqual(2, Score(specs, YachtPointEnum.ONES, dice));
        Assert.AreEqual(28, Score(specs, YachtPointEnum.SIXES, dice));
        Assert.AreEqual(30, Score(specs, YachtPointEnum.CHOICE, dice));
    }

    [Test]
    public void RerollStickers_StackMultiplicativelyRoundOnce()
    {
        var specs = new[]
        {
            Spec("a", new SlotMultReward(1.2), new RerollsRemainingAtLeastCondition(1)),
            Spec("b", new SlotMultReward(1.5), new RerollsRemainingAtLeastCondition(2)),
            Spec("c", new SlotMultReward(2.0), new RerollsRemainingAtLeastCondition(3)),
        };
        int[] dice = { 1, 2, 3, 4, 6 };
        Assert.AreEqual((int)Math.Round(16 * 1.2 * 1.5 * 2.0, MidpointRounding.AwayFromZero), Score(specs, YachtPointEnum.CHOICE, dice, 3));
        Assert.AreEqual(58, Score(specs, YachtPointEnum.CHOICE, dice, 3));
        Assert.AreEqual(19, Score(specs, YachtPointEnum.CHOICE, dice, 1));
        Assert.AreEqual(16, Score(specs, YachtPointEnum.CHOICE, dice, 0));
    }

    [Test]
    public void ZeroBase_NoRewardEvenWhenConditionsMet()
    {
        var specs = new[]
        {
            Spec("m", new SlotMultReward(2), new LastEmptySlotCondition()),
            Spec("f", new SlotFlatReward(5), new LastEmptySlotCondition()),
        };
        Assert.AreEqual(0, Score(specs, YachtPointEnum.YACHT, new[] { 1, 2, 3, 4, 6 }, 0, true));
    }

    [Test]
    public void FlatThenMult()
    {
        var specs = new[]
        {
            Spec("f", new SlotFlatReward(5), new CategoryIsCondition(YachtPointEnum.SIXES)),
            Spec("m", new SlotMultByFaceReward(3), new CategoryIsCondition(YachtPointEnum.SIXES)),
        };
        Assert.AreEqual(26, Score(specs, YachtPointEnum.SIXES, new[] { 6, 6, 1, 2, 3 }));
    }

    [Test]
    public void ScorecardAllNumber()
    {
        var cond = new ScorecardAllNumberCondition();
        bool Met(IReadOnlyList<YachtPointEnum> card) =>
            cond.IsMet(new ScoreContext(YachtPointEnum.ONES, new[] { 1, 1, 1, 1, 1 }, 0, false, card));

        Assert.IsTrue(Met(new[] { YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
            YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES }));
        Assert.IsFalse(Met(new[] { YachtPointEnum.ONES, YachtPointEnum.CHOICE }));
        Assert.IsFalse(Met(null));
        Assert.IsFalse(Met(new[] { YachtPointEnum.ONES, YachtPointEnum.NONE }));
        Assert.AreEqual(ConditionScope.Scorecard, cond.Scope);
    }

    [Test]
    public void Validate_RejectsBadCombinations()
    {
        Assert.IsNotEmpty(Spec("a", new TotalMultReward(1.5), new RerollsRemainingAtLeastCondition(1)).Validate());
        Assert.IsNotEmpty(Spec("b", new ExtraRerollsReward(1), new LastEmptySlotCondition()).Validate());
        Assert.IsNotEmpty(Spec("c", new SlotFlatReward(1),
            new CategoryIsCondition(YachtPointEnum.ONES), new CategoryIsCondition(YachtPointEnum.TWOS)).Validate());
        Assert.IsEmpty(Spec("d", new TotalMultReward(1.5), new ScorecardAllNumberCondition()).Validate());
        Assert.IsNotEmpty(Spec("", new SlotFlatReward(1)).Validate());
        Assert.IsNotEmpty(Spec("e", null).Validate());
    }

    [Test]
    public void Validate_RejectsNonPositiveTotalMultiplier()
    {
        foreach (double f in new[] { 0.0, -1.0, double.NaN, double.PositiveInfinity })
            Assert.IsNotEmpty(Spec("t", new TotalMultReward(f), new ScorecardAllNumberCondition()).Validate(), f.ToString());
    }

    [Test]
    public void Validate_RejectsFaceMultiplierOnNonNumberCategory()
    {
        Assert.IsNotEmpty(Spec("f", new SlotMultByFaceReward(3), new CategoryIsCondition(YachtPointEnum.CHOICE)).Validate());
        Assert.IsEmpty(Spec("g", new SlotMultByFaceReward(3), new CategoryIsCondition(YachtPointEnum.FIVES)).Validate());
    }

    [Test]
    public void DescriptionArgs_ConditionsThenReward()
    {
        var a = Spec("a", new SlotFlatReward(10), new FaceCountAtLeastCondition(6, 3));
        CollectionAssert.AreEqual(new object[] { 6, 3, 10 }, a.DescriptionArgs(null));

        var b = Spec("b", new SlotMultByFaceReward(3), new CategoryIsCondition(YachtPointEnum.FIVES));
        CollectionAssert.AreEqual(new object[] { YachtScoreRules.GetDisplayName(YachtPointEnum.FIVES), "1.6" },
            b.DescriptionArgs(null));
    }

    [Test]
    public void SpecFlags()
    {
        var common = Spec("c", new SlotFlatReward(2), new RerollsRemainingAtLeastCondition(1));
        Assert.IsTrue(common.IsCommon);
        Assert.IsTrue(common.UsesSituation);
        var cat = Spec("d", new SlotFlatReward(5), new CategoryIsCondition(YachtPointEnum.ONES));
        Assert.AreEqual(YachtPointEnum.ONES, cat.Category);
        Assert.IsFalse(cat.UsesSituation);
    }
}
