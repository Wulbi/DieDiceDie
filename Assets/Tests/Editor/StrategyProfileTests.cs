using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

public class StrategyProfileTests
{
    [Test]
    public void RunStart_NoStrategy()
    {
        var p = StickerTestProfiles.RunStart();
        Assert.IsFalse(p.HasStrategy);
        Assert.AreEqual(1, p.MaxStrength);
        Assert.AreEqual("none", p.Describe());
        foreach (var id in StickerCatalog.All)
            if (!id.IsCommon) Assert.AreEqual(StickerTier.Off, p.TierOf(id), id.Key);
        Assert.AreEqual(StickerTier.Common, p.TierOf(StickerId.Common(StickerEffect.CreditGain)));
    }

    [Test]
    public void PencilTwoSlots_TopAndWeaker()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        Assert.IsTrue(p.HasStrategy);
        Assert.AreEqual(2, p.MaxStrength);
        Assert.AreEqual(2, p.Strength(YachtPointEnum.FOURKIND));
        Assert.AreEqual(2, p.Strength(YachtPointEnum.YACHT));
        Assert.AreEqual(1, p.Strength(YachtPointEnum.THREES));
        Assert.AreEqual(1, p.Strength(YachtPointEnum.SIXES));
        Assert.AreEqual(0, p.Strength(YachtPointEnum.ONES));
        Assert.AreEqual(StickerTier.Top, p.TierOf(StickerId.Flat(YachtPointEnum.YACHT)));
        Assert.AreEqual(StickerTier.Weaker, p.TierOf(StickerId.Mult(YachtPointEnum.SIXES)));
        Assert.AreEqual(StickerTier.Off, p.TierOf(StickerId.Flat(YachtPointEnum.CHOICE)));
        Assert.AreEqual(StickerTier.Common, p.TierOf(StickerId.Common(StickerEffect.CreditGain)));
        Assert.AreEqual("FOURKIND:2;YACHT:2;THREES:1;FOURS:1;FIVES:1;SIXES:1", p.Describe());
    }

    [Test]
    public void DuplicateCategory_Sums()
    {
        var original = StickerTestProfiles.Original;
        var current = (YachtPointEnum[])original.Clone();
        current[0] = YachtPointEnum.SIXES;
        var p = StrategyProfile.Evaluate(current, original, new StickerTuning());
        Assert.AreEqual(3, p.Strength(YachtPointEnum.SIXES));
        Assert.AreEqual(3, p.MaxStrength);
        Assert.AreEqual(StickerTier.Top, p.TierOf(StickerId.Flat(YachtPointEnum.SIXES)));
    }

    [Test]
    public void LongerScorecard_ExtraSlotsCountAsPencil()
    {
        var original = StickerTestProfiles.Original;
        var current = new[]
        {
            YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
            YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES, YachtPointEnum.YACHT,
        };
        var p = StrategyProfile.Evaluate(current, original, new StickerTuning());
        Assert.AreEqual(2, p.Strength(YachtPointEnum.YACHT));
        Assert.IsTrue(p.HasStrategy);
    }

    [Test]
    public void NoneSlotsIgnored()
    {
        var original = StickerTestProfiles.Original;
        var current = (YachtPointEnum[])original.Clone();
        current[0] = YachtPointEnum.NONE;
        var p = StrategyProfile.Evaluate(current, original, new StickerTuning());
        Assert.AreEqual(0, p.Strength(YachtPointEnum.NONE));
        Assert.AreEqual(0, p.Strength(YachtPointEnum.ONES));
        Assert.IsFalse(p.HasStrategy);
        Assert.AreEqual("none", p.Describe());

        var allNone = new[] { YachtPointEnum.NONE, YachtPointEnum.NONE };
        var q = StrategyProfile.Evaluate(allNone, original, new StickerTuning());
        Assert.IsFalse(q.HasStrategy);
        Assert.AreEqual(0, q.MaxStrength);
    }
}
