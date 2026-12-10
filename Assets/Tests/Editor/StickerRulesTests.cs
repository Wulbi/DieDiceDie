using System;
using System.Linq;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

public class StickerRulesTests
{
    [Test]
    public void EveryEffect_HasExactlyOneRule()
    {
        foreach (StickerEffect effect in Enum.GetValues(typeof(StickerEffect)))
            Assert.That(StickerRules.All.Count(rule => rule.Effect == effect), Is.EqualTo(1), effect.ToString());
    }

    // These keys are written to the play logs and thesis CSV files: they must not change.
    [TestCase(StickerEffect.CategoryFlat, YachtPointEnum.SIXES, "SIXES.flat")]
    [TestCase(StickerEffect.CategoryMult, YachtPointEnum.YACHT, "YACHT.mult")]
    [TestCase(StickerEffect.CategoryMult, YachtPointEnum.NUM12, "NUM12.mult")]
    [TestCase(StickerEffect.ShopFreeReprint, YachtPointEnum.ONES, "common.free_reprint")]
    [TestCase(StickerEffect.CreditGain, YachtPointEnum.NONE, "common.credit_gain")]
    [TestCase(StickerEffect.DiceReroll, YachtPointEnum.NONE, "common.dice_reroll")]
    [TestCase(StickerEffect.AllFlat, YachtPointEnum.NONE, "common.all_flat")]
    [TestCase(StickerEffect.ShopDiscount, YachtPointEnum.NONE, "common.shop_discount")]
    public void Key_IsStable(StickerEffect effect, YachtPointEnum category, string expected)
    {
        Assert.That(StickerId.Of(effect, category).Key, Is.EqualTo(expected));
    }

    [Test]
    public void Of_DropsTheCategoryOfCommonEffects()
    {
        Assert.That(StickerId.Of(StickerEffect.CreditGain, YachtPointEnum.SIXES),
            Is.EqualTo(StickerId.Common(StickerEffect.CreditGain)));
        Assert.That(StickerId.Of(StickerEffect.CategoryFlat, YachtPointEnum.SIXES),
            Is.EqualTo(StickerId.Flat(YachtPointEnum.SIXES)));
    }

    [Test]
    public void Catalog_KeepsItsOrder()
    {
        var all = StickerCatalog.All;
        Assert.That(all.Count, Is.EqualTo(29));
        Assert.That(all[0], Is.EqualTo(StickerId.Flat(YachtPointEnum.ONES)));
        Assert.That(all[1], Is.EqualTo(StickerId.Mult(YachtPointEnum.ONES)));
        Assert.That(all.Skip(24).Select(id => id.Effect), Is.EqualTo(new[]
        {
            StickerEffect.ShopFreeReprint, StickerEffect.CreditGain, StickerEffect.DiceReroll, StickerEffect.AllFlat,
            StickerEffect.ShopDiscount
        }));
    }

    [Test]
    public void Totals_AddUpCommonStickers()
    {
        var tuning = new StickerTuning { creditGainPercent = 25 };
        var totals = new StickerTotals();
        foreach (StickerId id in new[]
                 {
                     StickerId.Common(StickerEffect.DiceReroll), StickerId.Common(StickerEffect.DiceReroll),
                     StickerId.Common(StickerEffect.CreditGain), StickerId.Common(StickerEffect.CreditGain),
                     StickerId.Common(StickerEffect.ShopFreeReprint),
                     StickerId.Common(StickerEffect.ShopDiscount), StickerId.Common(StickerEffect.ShopDiscount),
                 })
            id.Rule.Contribute(id, tuning, totals);

        Assert.That(totals.ExtraRerolls, Is.EqualTo(2));
        Assert.That(totals.CreditGainPercent, Is.EqualTo(50));
        Assert.That(totals.ExtraFreeReprints, Is.EqualTo(1));
        Assert.That(totals.ShopDiscounts, Is.EqualTo(2));
    }

    [Test]
    public void Of_MatchesContributingEachSticker()
    {
        StickerId[] applied =
        {
            StickerId.Flat(YachtPointEnum.SIXES), StickerId.Mult(YachtPointEnum.SIXES),
            StickerId.Common(StickerEffect.ShopDiscount), StickerId.Common(StickerEffect.DiceReroll),
        };
        StickerTotals totals = StickerTotals.Of(applied, null);
        Assert.That(totals.ShopDiscounts, Is.EqualTo(1));
        Assert.That(totals.ExtraRerolls, Is.EqualTo(1));
        Assert.That(StickerModifiers.Build(applied, null).Count, Is.EqualTo(2), "one flat, one multiplier");
    }
}
