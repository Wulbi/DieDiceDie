using DieDiceDie.Growth;
using NUnit.Framework;

public class RunGrowthStateTests
{
    static RunGrowthState WithCredits(int credits)
    {
        var growth = new RunGrowthState();
        growth.AwardCredits(credits);
        return growth;
    }

    [Test]
    public void TrySpendCredits_DeductsWhenAffordable()
    {
        var growth = WithCredits(10);
        int changed = 0;
        growth.Changed += () => changed++;

        Assert.IsTrue(growth.TrySpendCredits(4));
        Assert.AreEqual(6, growth.Credits);
        Assert.AreEqual(1, changed);
    }

    [Test]
    public void TrySpendCredits_RejectsMoreThanBalance()
    {
        var growth = WithCredits(10);
        Assert.IsTrue(growth.TrySpendCredits(4));
        int changed = 0;
        growth.Changed += () => changed++;

        Assert.IsFalse(growth.TrySpendCredits(7));
        Assert.AreEqual(6, growth.Credits);
        Assert.AreEqual(0, changed);
    }

    [Test]
    public void TrySpendCredits_RejectsNegative()
    {
        var growth = WithCredits(10);
        int changed = 0;
        growth.Changed += () => changed++;

        Assert.IsFalse(growth.TrySpendCredits(-1));
        Assert.AreEqual(10, growth.Credits);
        Assert.AreEqual(0, changed);
    }
}
