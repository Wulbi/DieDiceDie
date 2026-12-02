using System;
using DieDiceDie.Growth;
using NUnit.Framework;

public class RunProgressTests
{
    [Test]
    public void StartsAtFirstDuelOfTen()
    {
        var run = new RunProgress();
        Assert.That(run.DuelCount, Is.EqualTo(10));
        Assert.That(run.CurrentDuel, Is.EqualTo(1));
        Assert.That(run.Wins, Is.Zero);
        Assert.That(run.IsCleared, Is.False);
    }

    [Test]
    public void WinAdvancesToNextDuel()
    {
        var run = new RunProgress();
        run.RecordWin();
        Assert.That(run.CurrentDuel, Is.EqualTo(2));
        Assert.That(run.IsCleared, Is.False);
    }

    [Test]
    public void TenthWinClearsTheRun()
    {
        var run = new RunProgress();
        for (int i = 0; i < 9; i++)
            run.RecordWin();
        Assert.That(run.CurrentDuel, Is.EqualTo(10));
        Assert.That(run.IsCleared, Is.False);
        run.RecordWin();
        Assert.That(run.IsCleared, Is.True);
        Assert.That(run.CurrentDuel, Is.EqualTo(10));
    }

    [Test]
    public void WinsNeverExceedDuelCount()
    {
        var run = new RunProgress(2);
        for (int i = 0; i < 5; i++)
            run.RecordWin();
        Assert.That(run.Wins, Is.EqualTo(2));
        Assert.That(run.CurrentDuel, Is.EqualTo(2));
    }

    [Test]
    public void ResetReturnsToFirstDuel()
    {
        var run = new RunProgress();
        for (int i = 0; i < 10; i++)
            run.RecordWin();
        run.Reset();
        Assert.That(run.CurrentDuel, Is.EqualTo(1));
        Assert.That(run.Wins, Is.Zero);
        Assert.That(run.IsCleared, Is.False);
    }

    [Test]
    public void DuelCountMustBePositive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RunProgress(0));
    }
}
