using System;
using DieDiceDie.Score;
using NUnit.Framework;

public class ScorecardStateTests
{
    [Test]
    public void ZeroIsRecordedAndCannotBeOverwritten()
    {
        var card = new ScorecardState();
        Assert.That(card.SlotCount, Is.EqualTo(6));
        Assert.That(card.GetScore(0), Is.Null);
        Assert.That(card.TryRecord(0, 0), Is.True);
        Assert.That(card.GetScore(0), Is.EqualTo(0));
        Assert.That(card.TryRecord(0, 20), Is.False);
        Assert.That(card.RecordedCount, Is.EqualTo(1));
        Assert.That(card.Total, Is.Zero);
    }

    [Test]
    public void ParticipantsAreIndependentAndResetRestoresEmptySlots()
    {
        var player = new ScorecardState(2);
        var opponent = new ScorecardState(2);
        player.TryRecord(0, 10);
        player.TryRecord(1, 20);
        Assert.That(player.IsComplete, Is.True);
        Assert.That(player.Total, Is.EqualTo(30));
        Assert.That(opponent.GetScore(0), Is.Null);
        Assert.That(opponent.Total, Is.Zero);
        player.Reset();
        Assert.That(player.GetScore(0), Is.Null);
        Assert.That(player.GetScore(1), Is.Null);
        Assert.That(player.IsComplete, Is.False);
        Assert.That(player.RecordedCount, Is.Zero);
        Assert.That(player.Total, Is.Zero);
    }

    [Test]
    public void InvalidSlotsAndOverflowDoNotMutateState()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ScorecardState(0));
        var card = new ScorecardState(2);
        Assert.Throws<ArgumentOutOfRangeException>(() => card.TryRecord(-1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => card.GetScore(2));
        card.TryRecord(0, int.MaxValue);
        Assert.Throws<OverflowException>(() => card.TryRecord(1, 1));
        Assert.That(card.GetScore(1), Is.Null);
        Assert.That(card.RecordedCount, Is.EqualTo(1));
        Assert.That(card.Total, Is.EqualTo(int.MaxValue));
    }

    [Test]
    public void DiceScoreIsKeptApartFromScore()
    {
        var card = new ScorecardState(2);
        card.TryRecord(0, 14, 9);
        card.TryRecord(1, 5);
        Assert.That(card.GetScore(0), Is.EqualTo(14));
        Assert.That(card.GetDiceScore(0), Is.EqualTo(9));
        Assert.That(card.GetDiceScore(1), Is.EqualTo(5));
        Assert.That(card.DiceSubtotal, Is.EqualTo(14));
        Assert.That(card.Total, Is.EqualTo(19));
    }

    [Test]
    public void BonusJoinsTotalWhenDiceSubtotalReachesThreshold()
    {
        var card = new ScorecardState(3);
        card.SetBonus(20, 35);
        card.TryRecord(0, 10, 10);
        Assert.That(card.BonusEarned, Is.False);
        Assert.That(card.Bonus, Is.Zero);
        Assert.That(card.TotalIfRecorded(10, 10), Is.EqualTo(55));
        Assert.That(card.TotalIfRecorded(9, 9), Is.EqualTo(19));
        Assert.That(card.Total, Is.EqualTo(10), "TotalIfRecorded does not record");
        card.TryRecord(1, 10, 10); // exactly at the threshold
        Assert.That(card.BonusEarned, Is.True);
        Assert.That(card.Bonus, Is.EqualTo(35));
        Assert.That(card.Total, Is.EqualTo(55));
    }

    [Test]
    public void StickerScoreAloneDoesNotEarnBonus()
    {
        var card = new ScorecardState(2);
        card.SetBonus(20, 35);
        card.TryRecord(0, 40, 10);
        card.TryRecord(1, 40, 9);
        Assert.That(card.BonusEarned, Is.False);
        Assert.That(card.Total, Is.EqualTo(80));
    }

    [Test]
    public void ResetClearsScoresButKeepsBonusSetup()
    {
        var card = new ScorecardState(1);
        card.SetBonus(5, 35);
        card.TryRecord(0, 6, 6);
        card.Reset();
        Assert.That(card.GetDiceScore(0), Is.Null);
        Assert.That(card.Total, Is.Zero);
        Assert.That(card.DiceSubtotal, Is.Zero);
        Assert.That(card.BonusEarned, Is.False);
        Assert.That(card.BonusThreshold, Is.EqualTo(5));
        Assert.That(card.BonusValue, Is.EqualTo(35));
    }

    [Test]
    public void WithoutSetBonusNothingChanges()
    {
        var card = new ScorecardState(1);
        Assert.That(card.BonusThreshold, Is.Zero);
        card.TryRecord(0, 100, 100);
        Assert.That(card.BonusEarned, Is.False);
        Assert.That(card.Total, Is.EqualTo(100));
    }

    [Test]
    public void BonusOverflowDoesNotRecord()
    {
        var card = new ScorecardState(1);
        card.SetBonus(1, 35);
        Assert.Throws<OverflowException>(() => card.TryRecord(0, int.MaxValue - 10, 1));
        Assert.That(card.GetScore(0), Is.Null);
        Assert.That(card.DiceSubtotal, Is.Zero);
    }

    [Test]
    public void CopyKeepsDiceScoresAndBonus()
    {
        var card = new ScorecardState(2);
        card.SetBonus(10, 35);
        card.TryRecord(0, 14, 9);

        ScorecardState copy = card.Copy();
        Assert.That(copy.Total, Is.EqualTo(14));
        Assert.That(copy.GetDiceScore(0), Is.EqualTo(9));
        Assert.That(copy.TotalIfRecorded(3, 1), Is.EqualTo(14 + 3 + 35));

        copy.TryRecord(1, 1, 1);
        Assert.That(copy.Total, Is.EqualTo(15 + 35));
        Assert.That(card.Total, Is.EqualTo(14), "the original is untouched");
    }
}
