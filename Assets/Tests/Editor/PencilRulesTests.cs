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

    [Test]
    public void NumberPencilIsUsableWhenEveryNumberIsOnTheCard()
    {
        var onesToSixes = new[] { YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
            YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES };
        // Any slot can take another slot's number: 1..6 on a 1..6 card still leaves choices.
        Assert.IsTrue(PencilRules.HasNumberChoice(6, onesToSixes));
        Assert.IsTrue(PencilRules.HasNumberChoice(8, onesToSixes));
    }

    [Test]
    public void NumberPencilIsUselessOnlyWhenNothingIsWritable()
    {
        Assert.IsFalse(PencilRules.HasNumberChoice(1, new[] { YachtPointEnum.ONES, YachtPointEnum.ONES }),
            "only 1s exists and every slot already holds it");
        Assert.IsTrue(PencilRules.HasNumberChoice(1, new[] { YachtPointEnum.ONES, YachtPointEnum.CHOICE }));
        Assert.IsFalse(PencilRules.HasNumberChoice(6, new YachtPointEnum[0]));
    }

    [Test]
    public void SpecialPencilNeedsAnOfferThatDiffersFromSomeSlot()
    {
        var card = new[] { YachtPointEnum.ONES, YachtPointEnum.TWOS };
        Assert.IsTrue(PencilRules.HasSpecialChoice(new[] { YachtPointEnum.CHOICE, YachtPointEnum.YACHT }, card));
        Assert.IsFalse(PencilRules.HasSpecialChoice(new YachtPointEnum[0], card));
        Assert.IsFalse(PencilRules.HasSpecialChoice(new[] { YachtPointEnum.YACHT }, new[] { YachtPointEnum.YACHT }));
    }

    static readonly YachtPointEnum[] OnesToSixes = { YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
        YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES };

    [Test]
    public void SpecialPencilWithoutAStripIsUsableForAPaidDraw()
    {
        Assert.IsTrue(PencilRules.IsUsable(ShopAction.SpecialPencil, 6, OnesToSixes, new YachtPointEnum[0], 5));
        Assert.IsTrue(PencilRules.IsUsable(ShopAction.SpecialPencil, 6, OnesToSixes, null, 5));
        // A waiting strip is usable only if some offer differs from some slot.
        Assert.IsTrue(PencilRules.IsUsable(ShopAction.SpecialPencil, 6, OnesToSixes, new[] { YachtPointEnum.YACHT }, 5));
        Assert.IsFalse(PencilRules.IsUsable(ShopAction.SpecialPencil, 6, new[] { YachtPointEnum.YACHT },
            new[] { YachtPointEnum.YACHT }, 5));
        // Nothing to write into.
        Assert.IsFalse(PencilRules.IsUsable(ShopAction.SpecialPencil, 6, new YachtPointEnum[0], new YachtPointEnum[0], 5));
    }

    [Test]
    public void NumberAndFacePencilUsabilityIsUnchanged()
    {
        Assert.IsTrue(PencilRules.IsUsable(ShopAction.NumberPencil, 6, OnesToSixes, null, 5));
        Assert.IsFalse(PencilRules.IsUsable(ShopAction.NumberPencil, 6, new YachtPointEnum[0], null, 5));
        Assert.IsTrue(PencilRules.IsUsable(ShopAction.FacePencil, 6, OnesToSixes, null, 1));
        Assert.IsFalse(PencilRules.IsUsable(ShopAction.FacePencil, 6, OnesToSixes, null, 0));
        Assert.IsFalse(PencilRules.IsUsable(ShopAction.Gacha, 6, OnesToSixes, null, 5), "not a pencil");
    }
}
