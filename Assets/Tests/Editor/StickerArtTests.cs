using System.Collections.Generic;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;
using UnityEngine;

public class StickerArtTests
{
    // 29 basic stickers, 28 clean sprites: only the shop discount sticker borrows art (the credit purse).
    [Test]
    public void BasicCatalogUsesAll28CleanSprites_OnlyDiscountShares()
    {
        Assert.That(StickerCatalog.All.Count, Is.EqualTo(29));
        var sprites = new HashSet<Sprite>();
        var textures = new HashSet<Texture2D>();
        foreach (StickerId id in StickerCatalog.All)
        {
            Sprite sprite = StickerArt.SpriteFor(id);
            Assert.That(sprite, Is.Not.Null, id.Key);
            Assert.That(sprite.texture.width, Is.EqualTo(sprite.texture.height));
            if (id.Effect == StickerEffect.ShopDiscount)
                continue;
            Assert.That(sprites.Add(sprite), Is.True, id.Key + " reused another basic sticker's art.");
            Assert.That(textures.Add(sprite.texture), Is.True, id.Key);
        }
        Assert.That(sprites.Count, Is.EqualTo(28));
        Assert.That(StickerArt.SpriteFor(StickerId.Common(StickerEffect.ShopDiscount)),
            Is.SameAs(StickerArt.SpriteFor(StickerId.Common(StickerEffect.CreditGain))));
    }

    [Test]
    public void EveryReachableStickerHasMatchingTextureAndUnclippedUv()
    {
        var pool = StickerCatalog.PoolFor(20, null);
        Assert.That(pool.Count, Is.EqualTo(57), "29 basic + flat/mult for 7..20");
        foreach (StickerId id in pool)
        {
            Sprite sprite = StickerArt.SpriteFor(id);
            Assert.That(sprite, Is.Not.Null, id.Key);
            Assert.That(StickerArt.TextureFor(id), Is.SameAs(sprite.texture), id.Key);
            Assert.That(StickerArt.Uv(id), Is.EqualTo(new Rect(0f, 0f, 1f, 1f)),
                id.Key + " must not keep the old atlas-quarter clipping.");
            if (!id.IsCommon)
                Assert.That(StickerArt.SpriteFor(StickerId.Flat(id.Category)),
                    Is.Not.SameAs(StickerArt.SpriteFor(StickerId.Mult(id.Category))), id.Key);
        }
    }

    [TestCase(StickerEffect.ShopFreeReprint, "13-reprint-ticket")]
    [TestCase(StickerEffect.CreditGain, "14-credit-purse")]
    [TestCase(StickerEffect.DiceReroll, "15-reroll-oath")]
    [TestCase(StickerEffect.AllFlat, "16-devils-seal")]
    [TestCase(StickerEffect.ShopDiscount, "14-credit-purse")]
    public void CommonEffectsKeepTheirOwnSymbols(StickerEffect effect, string name)
    {
        Assert.That(StickerArt.SpriteFor(StickerId.Common(effect)).name, Is.EqualTo(name));
    }

    [TestCase(YachtPointEnum.NUM7)]
    [TestCase(YachtPointEnum.NUM20)]
    public void ExtendedNumbersUseNeutralSymbolsRatherThanAnIncorrectDieFace(YachtPointEnum category)
    {
        Assert.That(StickerArt.SpriteFor(StickerId.Flat(category)).name, Is.EqualTo("24-soul-contract"));
        Assert.That(StickerArt.SpriteFor(StickerId.Mult(category)).name, Is.EqualTo("23-last-bet-chip"));
    }

    [Test]
    public void InvalidCategoryDoesNotBorrowAnotherCategoriesArtwork()
    {
        Assert.That(StickerArt.SpriteFor(StickerId.Flat(YachtPointEnum.NONE)), Is.Null);
        Assert.That(StickerArt.SpriteFor(StickerId.Mult((YachtPointEnum)999)), Is.Null);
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
