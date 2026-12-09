using DieDiceDie.Score;
using NUnit.Framework;

public class BonusProgressTests
{
    [Test]
    public void MissingCardOrBonusReadsAsEmpty()
    {
        BonusProgress none = BonusProgress.From(null);
        Assert.That(none.Threshold, Is.Zero);
        Assert.That(none.Fill, Is.Zero);
        Assert.That(none.Earned, Is.False);

        var card = new ScorecardState(1);
        card.TryRecord(0, 10, 10);
        BonusProgress unset = BonusProgress.From(card);
        Assert.That(unset.Threshold, Is.Zero);
        Assert.That(unset.Subtotal, Is.EqualTo(10));
        Assert.That(unset.Fill, Is.Zero, "no threshold must not divide by zero");
    }

    [Test]
    public void TracksSubtotalTowardThreshold()
    {
        var card = new ScorecardState(2);
        card.SetBonus(20, 35);
        card.TryRecord(0, 14, 10);
        BonusProgress half = BonusProgress.From(card);
        Assert.That(half.Subtotal, Is.EqualTo(10));
        Assert.That(half.Threshold, Is.EqualTo(20));
        Assert.That(half.Value, Is.EqualTo(35));
        Assert.That(half.Fill, Is.EqualTo(0.5f));
        Assert.That(half.Earned, Is.False);

        card.TryRecord(1, 30, 30);
        BonusProgress done = BonusProgress.From(card);
        Assert.That(done.Subtotal, Is.EqualTo(40));
        Assert.That(done.Fill, Is.EqualTo(1f), "fill is capped once the threshold is passed");
        Assert.That(done.Earned, Is.True);
    }
}
