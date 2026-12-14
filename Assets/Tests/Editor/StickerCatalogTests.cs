using System.Linq;
using System.Collections.Generic;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

public class StickerCatalogTests
{
    [Test]
    public void Catalog_Has35UniqueStickers()
    {
        Assert.AreEqual(35, StickerCatalog.All.Count);
        var keys = new HashSet<string>();
        int common = 0;
        foreach (var id in StickerCatalog.All)
        {
            Assert.IsTrue(keys.Add(id.Key), "duplicate key " + id.Key);
            if (id.IsCommon) common++;
        }
        Assert.AreEqual(11, common, "5 common effects + 6 condition stickers carry no category");
        Assert.AreEqual("ONES.flat", StickerCatalog.All[0].Key);
        Assert.AreEqual("ONES.mult", StickerCatalog.All[1].Key);
        Assert.AreEqual("common.free_reprint", StickerCatalog.All[24].Key);
        Assert.AreEqual("common.all_flat", StickerCatalog.All[27].Key);
        Assert.AreEqual("common.shop_discount", StickerCatalog.All[28].Key);
    }

    static readonly string[] NewKeys =
    {
        "cond.rerolls_1.mult", "cond.rerolls_2.mult", "cond.rerolls_3.mult",
        "cond.last_slot.mult", "cond.all_number.total", "cond.six_x3.flat",
    };

    [Test]
    public void Catalog_EndsWithNewStickers()
    {
        Assert.That(StickerCatalog.All.Skip(29).Select(id => id.Key), Is.EqualTo(NewKeys));
    }

    [Test]
    public void Catalog_FollowsADatabaseSwap()
    {
        StickerDatabase database = StickerDatabase.Load();
        StickerDefinition[] original = database.Definitions.ToArray();
        int before = StickerCatalog.All.Count;
        try
        {
            database.EditorSet(original.Take(3).ToArray());
            Assert.That(StickerCatalog.All.Count, Is.EqualTo(3));
        }
        finally
        {
            database.EditorSet(original);
        }

        Assert.That(StickerCatalog.All.Count, Is.EqualTo(before));
    }

    [Test]
    public void Catalog_HasDiscountSticker() =>
        Assert.That(StickerCatalog.All.Select(id => id.Key), Does.Contain(StickerKeys.ShopDiscount));

    [Test]
    public void Discount_HasOwnKeyAndText()
    {
        var discount = StickerId.FromKey(StickerKeys.ShopDiscount);
        var allFlat = StickerId.FromKey(StickerKeys.AllFlat);
        Assert.AreEqual("common.shop_discount", discount.Key);
        Assert.AreNotEqual(allFlat.Key, discount.Key);
        // Until the table has a sticker.shop_discount row, Localization returns the key itself: still not AllFlat's text.
        Assert.AreNotEqual(StickerText.Describe(allFlat), StickerText.Describe(discount));
    }

    static double Factor(YachtPointEnum c) => StickerId.Mult(c).Spec.Reward.FactorFor(c);

    [Test]
    public void Catalog_KeepsLegacyOrder()
    {
        var expected = new List<string>();
        for (var c = YachtPointEnum.ONES; c <= YachtPointEnum.YACHT; c++)
        {
            expected.Add(c + ".flat");
            expected.Add(c + ".mult");
        }

        expected.AddRange(new[]
        {
            StickerKeys.FreeReprint, StickerKeys.CreditGain, StickerKeys.DiceReroll, StickerKeys.AllFlat,
            StickerKeys.ShopDiscount,
        });
        Assert.That(StickerCatalog.All.Take(expected.Count).Select(id => id.Key), Is.EqualTo(expected));
    }

    [Test]
    public void NumberMultipliers_MatchSpec()
    {
        Assert.AreEqual(4.0, Factor(YachtPointEnum.ONES), 1e-9);
        Assert.AreEqual(2.5, Factor(YachtPointEnum.TWOS), 1e-9);
        Assert.AreEqual(2.0, Factor(YachtPointEnum.THREES), 1e-9);
        Assert.AreEqual(1.75, Factor(YachtPointEnum.FOURS), 1e-9);
        Assert.AreEqual(1.6, Factor(YachtPointEnum.FIVES), 1e-9);
        Assert.AreEqual(1.5, Factor(YachtPointEnum.SIXES), 1e-9);
    }

    [Test]
    public void NumberEightMultiplier()
    {
        Assert.AreEqual(1.375, Factor(YachtPointEnum.NUM8), 1e-9);
        Assert.AreEqual(1.15, Factor(YachtPointEnum.NUM20), 1e-9);
        Assert.AreEqual(8, StickerCatalog.NumberFace(YachtPointEnum.NUM8));
        Assert.AreEqual(0, StickerCatalog.NumberFace(YachtPointEnum.YACHT));
    }

    [Test]
    public void PoolIncludesNum8OnlyWhenReachable()
    {
        var d6Card = StickerTestProfiles.Original;
        Assert.IsFalse(Contains(StickerCatalog.PoolFor(6, d6Card), StickerId.Flat(YachtPointEnum.NUM8)));
        Assert.IsFalse(Contains(StickerCatalog.PoolFor(6, d6Card), StickerId.Mult(YachtPointEnum.NUM8)));
        Assert.IsFalse(Contains(StickerCatalog.PoolFor(7, d6Card), StickerId.Flat(YachtPointEnum.NUM8)));

        var byDie = StickerCatalog.PoolFor(8, d6Card);
        Assert.IsTrue(Contains(byDie, StickerId.Flat(YachtPointEnum.NUM8)));
        Assert.IsTrue(Contains(byDie, StickerId.Mult(YachtPointEnum.NUM8)));
        Assert.IsTrue(Contains(byDie, StickerId.Flat(YachtPointEnum.NUM7)));
        Assert.IsFalse(Contains(byDie, StickerId.Flat(YachtPointEnum.NUM9)));

        var onCard = (YachtPointEnum[])d6Card.Clone();
        onCard[0] = YachtPointEnum.NUM8;
        var byCard = StickerCatalog.PoolFor(6, onCard);
        Assert.IsTrue(Contains(byCard, StickerId.Flat(YachtPointEnum.NUM8)));
        Assert.IsTrue(Contains(byCard, StickerId.Mult(YachtPointEnum.NUM8)));
        Assert.IsFalse(Contains(byCard, StickerId.Flat(YachtPointEnum.NUM7)));
    }

    [Test]
    public void AllD6PoolUnchanged()
    {
        var pool = StickerCatalog.PoolFor(6, StickerTestProfiles.Original);
        Assert.AreEqual(35, pool.Count);
        for (int i = 0; i < 35; i++) Assert.AreEqual(StickerCatalog.All[i], pool[i]);
        Assert.AreEqual(35, StickerCatalog.PoolFor(6, null).Count);
    }

    [Test]
    public void StrategyProfile_TreatsHighNumbersAsStrategy()
    {
        var current = (YachtPointEnum[])StickerTestProfiles.Original.Clone();
        current[0] = YachtPointEnum.NUM12;
        current[1] = YachtPointEnum.NUM12;
        var p = StrategyProfile.Evaluate(current, StickerTestProfiles.Original, new StickerTuning());
        Assert.IsTrue(p.HasStrategy);
        Assert.AreEqual(StickerTier.Top, p.TierOf(StickerId.Flat(YachtPointEnum.NUM12)));
        Assert.AreEqual(StickerTier.Off, p.TierOf(StickerId.Flat(YachtPointEnum.NUM13)));
    }

    static bool Contains(IReadOnlyList<StickerId> pool, StickerId id)
    {
        foreach (var x in pool) if (x.Equals(id)) return true;
        return false;
    }

    [Test]
    public void SpecialMultiplier_Is1Point5()
    {
        foreach (var c in new[]
                 {
                     YachtPointEnum.CHOICE, YachtPointEnum.FOURKIND, YachtPointEnum.FULLHOUSE,
                     YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT, YachtPointEnum.YACHT
                 })
            Assert.AreEqual(1.5, Factor(c), 1e-9, c.ToString());
    }

    [Test]
    public void ConditionNames()
    {
        var t = new StickerTuning();
        t.modules = StickerModules.None; Assert.AreEqual("none", t.ConditionName);
        t.modules = StickerModules.Strategy; Assert.AreEqual("strategy", t.ConditionName);
        t.modules = StickerModules.Pity; Assert.AreEqual("pity", t.ConditionName);
        t.modules = StickerModules.Reject; Assert.AreEqual("reject", t.ConditionName);
        t.modules = StickerModules.All; Assert.AreEqual("all", t.ConditionName);
        t.modules = StickerModules.Strategy | StickerModules.Pity;
        Assert.AreEqual("strategy+pity", t.ConditionName);
    }

    [Test]
    public void Describe_Examples()
    {
        // Sentences follow the language: check both against the real table.
        DieDiceDie.Localization.Unload();
        try
        {
            DescribeExamples();
        }
        finally
        {
            DieDiceDie.Localization.Unload();
            DieDiceDie.Localization.Language = "ko";
        }
    }

    static void DescribeExamples()
    {
        DieDiceDie.Localization.Language = "en";
        Assert.AreEqual("4 of a Kind +5", StickerText.Describe(StickerId.Flat(YachtPointEnum.FOURKIND)));
        Assert.AreEqual("Ones ×4", StickerText.Describe(StickerId.Mult(YachtPointEnum.ONES)));
        Assert.AreEqual("Fives ×1.6", StickerText.Describe(StickerId.Mult(YachtPointEnum.FIVES)));
        Assert.AreEqual("Credit gain +25%", StickerText.Describe(StickerId.FromKey(StickerKeys.CreditGain)));
        Assert.AreEqual("Free shop use +1", StickerText.Describe(StickerId.FromKey(StickerKeys.FreeReprint)));
        Assert.AreEqual("Shop prices −25%", StickerText.Describe(StickerId.FromKey(StickerKeys.ShopDiscount)));
        DieDiceDie.Localization.Language = "ko";
        Assert.AreEqual("포 카드 +5", StickerText.Describe(StickerId.Flat(YachtPointEnum.FOURKIND)));
        Assert.AreEqual("에이스 ×4", StickerText.Describe(StickerId.Mult(YachtPointEnum.ONES)));
        Assert.AreEqual("파이브 ×1.6", StickerText.Describe(StickerId.Mult(YachtPointEnum.FIVES)));
        Assert.AreEqual("크레딧 획득 +25%", StickerText.Describe(StickerId.FromKey(StickerKeys.CreditGain)));
        Assert.AreEqual("상점 무료 이용 +1", StickerText.Describe(StickerId.FromKey(StickerKeys.FreeReprint)));
        Assert.AreEqual("상점 가격 −25%", StickerText.Describe(StickerId.FromKey(StickerKeys.ShopDiscount)));
        // The live pricing decides the percentage (GameManager passes its ShopPricing).
        var pricing = new DieDiceDie.Shop.Offers.ShopPricing { discountPercentPerSticker = 30 };
        Assert.AreEqual("상점 가격 −30%", StickerText.Describe(StickerId.FromKey(StickerKeys.ShopDiscount), pricing));
    }
}
