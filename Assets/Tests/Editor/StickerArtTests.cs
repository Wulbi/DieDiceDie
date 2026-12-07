using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;
using UnityEngine;

public class StickerArtTests
{
    static readonly Rect Star = new(0f, 0.5f, 0.5f, 0.5f);
    static readonly Rect Rainbow = new(0.5f, 0.5f, 0.5f, 0.5f);
    static readonly Rect Clover = new(0f, 0f, 0.475f, 0.5f);
    static readonly Rect Devil = new(0.475f, 0f, 0.525f, 0.5f);

    [Test]
    public void EachEffectHasItsOwnQuarterOfTheAtlas()
    {
        Assert.AreEqual(Star, StickerArt.Uv(StickerId.Flat(YachtPointEnum.ONES)));
        Assert.AreEqual(Rainbow, StickerArt.Uv(StickerId.Mult(YachtPointEnum.ONES)));
        Assert.AreEqual(Devil, StickerArt.Uv(StickerId.Common(StickerEffect.AllFlat)));
        Assert.AreEqual(Clover, StickerArt.Uv(StickerId.Common(StickerEffect.ShopFreeReprint)));
        Assert.AreEqual(Clover, StickerArt.Uv(StickerId.Common(StickerEffect.CreditGain)));
        Assert.AreEqual(Clover, StickerArt.Uv(StickerId.Common(StickerEffect.DiceReroll)));
    }

    [Test]
    public void TheArtDependsOnTheEffectNotTheCategory()
    {
        Assert.AreEqual(StickerArt.Uv(StickerId.Flat(YachtPointEnum.ONES)), StickerArt.Uv(StickerId.Flat(YachtPointEnum.YACHT)));
        Assert.AreEqual(StickerArt.Uv(StickerId.Mult(YachtPointEnum.SIXES)), StickerArt.Uv(StickerId.Mult(YachtPointEnum.NUM20)));
    }

    [Test]
    public void ARowShowsTheCategoryStickersAppliedToIt()
    {
        StickerId[] applied =
        {
            StickerId.Flat(YachtPointEnum.THREES),
            StickerId.Common(StickerEffect.AllFlat),
            StickerId.Mult(YachtPointEnum.CHOICE),
            StickerId.Mult(YachtPointEnum.THREES),
            StickerId.Flat(YachtPointEnum.THREES),
        };

        CollectionAssert.AreEqual(
            new[] { StickerId.Flat(YachtPointEnum.THREES), StickerId.Mult(YachtPointEnum.THREES), StickerId.Flat(YachtPointEnum.THREES) },
            StickerArt.RowIcons(YachtPointEnum.THREES, applied));
        CollectionAssert.AreEqual(new[] { StickerId.Mult(YachtPointEnum.CHOICE) },
            StickerArt.RowIcons(YachtPointEnum.CHOICE, applied));
    }

    [Test]
    public void CommonStickersAndOtherRowsShowNoIcon()
    {
        StickerId[] applied =
        {
            StickerId.Common(StickerEffect.AllFlat),
            StickerId.Common(StickerEffect.DiceReroll),
            StickerId.Flat(YachtPointEnum.FIVES),
        };

        CollectionAssert.IsEmpty(StickerArt.RowIcons(YachtPointEnum.ONES, applied));
        CollectionAssert.IsEmpty(StickerArt.RowIcons(YachtPointEnum.NONE, applied));
        CollectionAssert.IsEmpty(StickerArt.RowIcons(YachtPointEnum.ONES, null));
    }
}
