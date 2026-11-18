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
}
