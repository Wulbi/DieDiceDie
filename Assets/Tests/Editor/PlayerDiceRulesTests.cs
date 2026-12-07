using DieDiceDie.Shop;
using NUnit.Framework;

public class PlayerDiceRulesTests
{
    [Test]
    public void CanAdd_BelowMaxOnly()
    {
        Assert.IsTrue(PlayerDiceRules.CanAdd(6));
        Assert.IsFalse(PlayerDiceRules.CanAdd(7));
    }

    [Test]
    public void CanReplace_IndexInRange()
    {
        // Replacing keeps the count, so a single die can still be replaced (the minimum of 1 holds).
        Assert.IsTrue(PlayerDiceRules.CanReplace(1, 0));
        Assert.IsFalse(PlayerDiceRules.CanReplace(5, 5));
        Assert.IsFalse(PlayerDiceRules.CanReplace(5, -1));
    }

    [Test]
    public void MaxFace_IsLargestFaceCount()
    {
        Assert.AreEqual(8, PlayerDiceRules.MaxFace(new[] { 6, 6, 8 }));
    }
}
