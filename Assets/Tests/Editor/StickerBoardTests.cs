using DieDiceDie.Score;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;
using UnityEngine;

public class StickerBoardTests
{
    GameObject _go;
    StickerBoard _board;

    [SetUp]
    public void SetUp()
    {
        _go = new GameObject("StickerBoardTest");
        _board = _go.AddComponent<StickerBoard>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_go);
    }

    int Score(YachtPointEnum category, params int[] dice)
    {
        var evaluator = new YachtScoreEvaluator(() => _board.Modifiers);
        return evaluator.Evaluate(new ScoreContext(category, dice)).CategoryScore;
    }

    [Test]
    public void CategoryFlat_OnlyItsCategory()
    {
        _board.Apply(StickerId.Flat(YachtPointEnum.FULLHOUSE));
        Assert.That(Score(YachtPointEnum.FULLHOUSE, 2, 2, 3, 3, 3), Is.EqualTo(18));
        Assert.That(Score(YachtPointEnum.CHOICE, 2, 2, 3, 3, 3), Is.EqualTo(13));
    }

    [Test]
    public void Mult_AfterFlat_RoundsHalfUp()
    {
        _board.Apply(StickerId.Flat(YachtPointEnum.FOURKIND));
        _board.Apply(StickerId.Mult(YachtPointEnum.FOURKIND));
        Assert.That(Score(YachtPointEnum.FOURKIND, 4, 4, 4, 4, 6), Is.EqualTo(41));
    }

    [Test]
    public void NumberMult_Ones()
    {
        _board.Apply(StickerId.Mult(YachtPointEnum.ONES));
        Assert.That(Score(YachtPointEnum.ONES, 1, 1, 1, 5, 6), Is.EqualTo(12));
    }

    [Test]
    public void TwoMultipliers_MultiplyThenRoundOnce()
    {
        _board.Apply(StickerId.Mult(YachtPointEnum.FIVES));
        _board.Apply(StickerId.Mult(YachtPointEnum.FIVES));
        Assert.That(Score(YachtPointEnum.FIVES, 5, 5, 5, 2, 3), Is.EqualTo(38));
    }

    [Test]
    public void AllFlat_EveryNonZeroRecord()
    {
        _board.Apply(StickerId.Common(StickerEffect.AllFlat));
        Assert.That(Score(YachtPointEnum.CHOICE, 1, 2, 3, 4, 6), Is.EqualTo(18));
    }

    [Test]
    public void ZeroBase_NoStickerEffect()
    {
        _board.Apply(StickerId.Flat(YachtPointEnum.YACHT));
        _board.Apply(StickerId.Mult(YachtPointEnum.YACHT));
        _board.Apply(StickerId.Common(StickerEffect.AllFlat));
        Assert.That(Score(YachtPointEnum.YACHT, 1, 2, 3, 4, 6), Is.EqualTo(0));
    }

    [Test]
    public void Count_And_Reset()
    {
        var reroll = StickerId.Common(StickerEffect.DiceReroll);
        _board.Apply(reroll);
        _board.Apply(reroll);
        Assert.That(_board.Count(StickerEffect.DiceReroll), Is.EqualTo(2));
        _board.Reset();
        Assert.That(_board.Count(StickerEffect.DiceReroll), Is.EqualTo(0));
        Assert.That(_board.Applied, Is.Empty);
    }

    [Test]
    public void ModifiersChanged_FiresOnApplyAndReset()
    {
        int fired = 0;
        _board.ModifiersChanged += () => fired++;
        _board.Apply(StickerId.Flat(YachtPointEnum.CHOICE));
        Assert.That(fired, Is.EqualTo(1));
        _board.Reset();
        Assert.That(fired, Is.EqualTo(2));
    }
}
