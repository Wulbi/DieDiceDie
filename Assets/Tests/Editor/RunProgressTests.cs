using System;
using DieDiceDie.Growth;
using NUnit.Framework;

public class RunProgressTests
{
    [Test]
    public void StartsAtFirstDuelOfFive()
    {
        var run = new RunProgress();
        Assert.That(run.DuelCount, Is.EqualTo(5));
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
    public void FinalWinClearsTheRun()
    {
        var run = new RunProgress();
        for (int i = 0; i < run.DuelCount - 1; i++)
            run.RecordWin();
        Assert.That(run.CurrentDuel, Is.EqualTo(run.DuelCount));
        Assert.That(run.IsCleared, Is.False);
        run.RecordWin();
        Assert.That(run.IsCleared, Is.True);
        Assert.That(run.CurrentDuel, Is.EqualTo(run.DuelCount));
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
        for (int i = 0; i < run.DuelCount; i++)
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

    [Test]
    public void RecordTie_IncrementsAttemptWithoutAdvancingDuel()
    {
        var run = new RunProgress();
        Assert.That(run.Attempt, Is.EqualTo(1));
        run.RecordTie();
        run.RecordTie();
        Assert.That(run.Attempt, Is.EqualTo(3));
        Assert.That(run.CurrentDuel, Is.EqualTo(1));
    }

    [Test]
    public void RecordWin_ResetsAttempt()
    {
        var run = new RunProgress();
        run.RecordTie();
        run.RecordWin();
        Assert.That(run.Attempt, Is.EqualTo(1));
    }

    [Test]
    public void Reset_ResetsAttempt()
    {
        var run = new RunProgress();
        run.RecordTie();
        run.Reset();
        Assert.That(run.Attempt, Is.EqualTo(1));
    }
}
