using System.Linq;
using DieDiceDie.Score;
using DieDiceDie.Shop;
using GameLogic.Enum;
using NUnit.Framework;

public class PencilRulesTests
{
    [Test]
    public void NumberUpToMaxFace()
    {
        Assert.IsTrue(PencilRules.IsValidNumber(8, 8));
        Assert.IsFalse(PencilRules.IsValidNumber(9, 8));
        Assert.IsFalse(PencilRules.IsValidNumber(0, 20));
        Assert.IsFalse(PencilRules.IsValidNumber(21, 20));
    }

    [Test]
    public void NumberPencilMayRepeatANumberFromAnotherSlot()
    {
        var card = new[] { YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES };
        Assert.IsTrue(PencilRules.CanWriteNumber(card, 0, 3, 6), "3s is in another slot only");
    }

    [Test]
    public void NumberPencilRefusesTheTargetSlotsOwnNumber()
    {
        var card = new[] { YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES };
        Assert.IsFalse(PencilRules.CanWriteNumber(card, 2, 3, 6));
        Assert.IsTrue(PencilRules.CanWriteNumber(card, 2, 4, 6));
        Assert.IsFalse(PencilRules.CanWriteNumber(card, 2, 7, 6), "above the largest face");
        Assert.IsFalse(PencilRules.CanWriteNumber(card, 3, 4, 6), "no such slot");
    }

    [Test]
    public void FaceValueWithinDie()
    {
        Assert.IsTrue(PencilRules.IsValidFaceValue(8, 8));
        Assert.IsFalse(PencilRules.IsValidFaceValue(7, 6));
    }

    [Test]
    public void SpecialWeightsDropNumbers()
    {
        var special = PencilRules.SpecialWeights(CategoryOfferDrawer.CreateDefaultWeights());
        var cats = special.Select(w => w.category).ToList();
        foreach (var n in new[] { YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
                     YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES })
            Assert.IsFalse(cats.Contains(n), n.ToString());
        Assert.IsTrue(cats.Contains(YachtPointEnum.CHOICE));
    }
}
