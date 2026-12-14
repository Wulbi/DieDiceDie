using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

public class StickerTotalsTests
{
    [Test]
    public void Totals_AddUpCommonStickers()
    {
        StickerTotals totals = StickerTotals.Of(new[]
        {
            StickerId.FromKey(StickerKeys.DiceReroll), StickerId.FromKey(StickerKeys.DiceReroll),
            StickerId.FromKey(StickerKeys.CreditGain), StickerId.FromKey(StickerKeys.CreditGain),
            StickerId.FromKey(StickerKeys.FreeReprint),
            StickerId.FromKey(StickerKeys.ShopDiscount), StickerId.FromKey(StickerKeys.ShopDiscount),
        });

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
            StickerId.FromKey(StickerKeys.ShopDiscount), StickerId.FromKey(StickerKeys.DiceReroll),
        };
        StickerTotals totals = StickerTotals.Of(applied);
        Assert.That(totals.ShopDiscounts, Is.EqualTo(1));
        Assert.That(totals.ExtraRerolls, Is.EqualTo(1));
        Assert.That(StickerModifiers.Build(applied).Count, Is.EqualTo(2), "one flat, one multiplier");
    }

    [Test]
    public void UnknownKeys_AreSkipped()
    {
        StickerTotals totals = StickerTotals.Of(new[]
        {
            StickerId.FromKey("nope.nothing"), StickerId.FromKey(StickerKeys.DiceReroll),
        });
        Assert.That(totals.ExtraRerolls, Is.EqualTo(1));
        Assert.That(totals.TotalMultiplierFor(null), Is.EqualTo(1.0));
    }
}
