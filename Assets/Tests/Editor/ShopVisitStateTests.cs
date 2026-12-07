using DieDiceDie.Shop;
using NUnit.Framework;

public class ShopVisitStateTests
{
    [Test]
    public void EachActionUsableOncePerVisit()
    {
        var s = new ShopVisitState();
        Assert.IsFalse(s.IsUsed(ShopAction.Gacha));
        Assert.IsTrue(s.TryUse(ShopAction.Gacha));
        Assert.IsTrue(s.IsUsed(ShopAction.Gacha));
        Assert.IsFalse(s.TryUse(ShopAction.Gacha));
        Assert.IsTrue(s.TryUse(ShopAction.NumberPencil));
        Assert.IsTrue(s.TryUse(ShopAction.SpecialPencil));
        Assert.IsTrue(s.TryUse(ShopAction.FacePencil));
    }

    [Test]
    public void ResetMakesAllUsable()
    {
        var s = new ShopVisitState();
        foreach (ShopAction a in System.Enum.GetValues(typeof(ShopAction))) s.TryUse(a);
        s.Reset();
        foreach (ShopAction a in System.Enum.GetValues(typeof(ShopAction)))
            Assert.IsFalse(s.IsUsed(a));
    }

    [Test]
    public void ChangedFiresOnUse()
    {
        var s = new ShopVisitState();
        int n = 0;
        s.Changed += () => n++;
        s.TryUse(ShopAction.Gacha);
        s.TryUse(ShopAction.Gacha);
        Assert.AreEqual(1, n);
        s.Reset();
        Assert.AreEqual(2, n);
    }
}
