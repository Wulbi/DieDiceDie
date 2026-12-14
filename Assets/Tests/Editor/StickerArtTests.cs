using System.Collections.Generic;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;
using UnityEngine;

public class StickerArtTests
{
    // 29 basic stickers, 28 clean sprites: only the shop discount sticker borrows art (the credit purse).
    // The six condition stickers after them borrow art too, so this checks the first 29 only.
    [Test]
    public void BasicCatalogUsesAll28CleanSprites_OnlyDiscountShares()
    {
        Assert.That(StickerCatalog.All.Count, Is.EqualTo(35));
        var sprites = new HashSet<Sprite>();
        var textures = new HashSet<Texture2D>();
        for (int i = 0; i < 29; i++)
        {
            StickerId id = StickerCatalog.All[i];
            Sprite sprite = StickerArt.SpriteFor(id);
            Assert.That(sprite, Is.Not.Null, id.Key);
            Assert.That(sprite.texture.width, Is.EqualTo(sprite.texture.height));
            if (id.Key == StickerKeys.ShopDiscount)
                continue;
            Assert.That(sprites.Add(sprite), Is.True, id.Key + " reused another basic sticker's art.");
            Assert.That(textures.Add(sprite.texture), Is.True, id.Key);
        }
        Assert.That(sprites.Count, Is.EqualTo(28));
        Assert.That(StickerArt.SpriteFor(StickerId.FromKey(StickerKeys.ShopDiscount)),
            Is.SameAs(StickerArt.SpriteFor(StickerId.FromKey(StickerKeys.CreditGain))));
    }

    [Test]
    public void EveryReachableStickerHasMatchingTextureAndUnclippedUv()
    {
        var pool = StickerCatalog.PoolFor(20, null);
        Assert.That(pool.Count, Is.EqualTo(63), "35 basic + flat/mult for 7..20");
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

    [TestCase(StickerKeys.FreeReprint, "13-reprint-ticket")]
    [TestCase(StickerKeys.CreditGain, "14-credit-purse")]
    [TestCase(StickerKeys.DiceReroll, "15-reroll-oath")]
    [TestCase(StickerKeys.AllFlat, "16-devils-seal")]
    [TestCase(StickerKeys.ShopDiscount, "14-credit-purse")]
    public void CommonEffectsKeepTheirOwnSymbols(string key, string name)
    {
        Assert.That(StickerArt.SpriteFor(StickerId.FromKey(key)).name, Is.EqualTo(name));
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
            StickerId.FromKey(StickerKeys.AllFlat),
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
            StickerId.FromKey(StickerKeys.AllFlat),
            StickerId.FromKey(StickerKeys.DiceReroll),
            StickerId.Flat(YachtPointEnum.FIVES),
        };

        CollectionAssert.IsEmpty(StickerArt.RowIcons(YachtPointEnum.ONES, applied));
        CollectionAssert.IsEmpty(StickerArt.RowIcons(YachtPointEnum.NONE, applied));
        CollectionAssert.IsEmpty(StickerArt.RowIcons(YachtPointEnum.ONES, null));
    }
}
