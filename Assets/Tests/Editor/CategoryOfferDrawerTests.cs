using System;
using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;
using NUnit.Framework;

public class CategoryOfferDrawerTests
{
    static readonly YachtPointEnum[] Numbers =
    {
        YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
        YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES
    };

    static int WeightOf(CategoryOfferWeight[] weights, YachtPointEnum category)
    {
        foreach (var w in weights)
            if (w.category == category)
                return w.weight;
        return -1;
    }

    [Test]
    public void DefaultWeights_MatchDesignTable()
    {
        CategoryOfferWeight[] weights = CategoryOfferDrawer.CreateDefaultWeights();
        Assert.That(weights.Length, Is.EqualTo(12));
        foreach (var number in Numbers)
            Assert.That(WeightOf(weights, number), Is.EqualTo(10), number.ToString());
        Assert.That(WeightOf(weights, YachtPointEnum.CHOICE), Is.EqualTo(6));
        Assert.That(WeightOf(weights, YachtPointEnum.SSTRAIGHT), Is.EqualTo(4));
        Assert.That(WeightOf(weights, YachtPointEnum.FOURKIND), Is.EqualTo(3));
        Assert.That(WeightOf(weights, YachtPointEnum.FULLHOUSE), Is.EqualTo(3));
        Assert.That(WeightOf(weights, YachtPointEnum.LSTRAIGHT), Is.EqualTo(2));
        Assert.That(WeightOf(weights, YachtPointEnum.YACHT), Is.EqualTo(1));
    }

    [Test]
    public void Draw_ReturnsThreeDistinctCategories()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            List<YachtPointEnum> offers = CategoryOfferDrawer.Draw(CategoryOfferDrawer.CreateDefaultWeights(),
                Numbers, CategoryOfferDrawer.DefaultOfferCount, new Random(seed));
            Assert.That(offers.Count, Is.EqualTo(3));
            CollectionAssert.AllItemsAreUnique(offers);
            CollectionAssert.DoesNotContain(offers, YachtPointEnum.NONE);
        }
    }

    [Test]
    public void Draw_SameSeedSameOffers()
    {
        var a = CategoryOfferDrawer.Draw(CategoryOfferDrawer.CreateDefaultWeights(), Numbers, 3, new Random(7));
        var b = CategoryOfferDrawer.Draw(CategoryOfferDrawer.CreateDefaultWeights(), Numbers, 3, new Random(7));
        CollectionAssert.AreEqual(a, b);
    }

    [Test]
    public void Draw_ReturnsOnlyAvailableWhenFewerThanCount()
    {
        var weights = new[]
        {
            new CategoryOfferWeight { category = YachtPointEnum.YACHT, weight = 1 },
            new CategoryOfferWeight { category = YachtPointEnum.CHOICE, weight = 5 },
            new CategoryOfferWeight { category = YachtPointEnum.ONES, weight = 0 },
            new CategoryOfferWeight { category = YachtPointEnum.NONE, weight = 9 },
        };
        var offers = CategoryOfferDrawer.Draw(weights, Numbers, 3, new Random(1));
        CollectionAssert.AreEquivalent(new[] { YachtPointEnum.YACHT, YachtPointEnum.CHOICE }, offers);
    }

    [Test]
    public void Draw_NeverPicksZeroWeight()
    {
        CategoryOfferWeight[] weights = CategoryOfferDrawer.CreateDefaultWeights();
        for (int i = 0; i < weights.Length; i++)
            if (weights[i].category == YachtPointEnum.YACHT)
                weights[i].weight = 0;
        for (int seed = 0; seed < 1000; seed++)
            CollectionAssert.DoesNotContain(CategoryOfferDrawer.Draw(weights, Numbers, 3, new Random(seed)),
                YachtPointEnum.YACHT);
    }

    [Test]
    public void Draw_FrequencyFollowsWeights()
    {
        const int draws = 20000;
        var random = new Random(123);
        int ones = 0, yacht = 0;
        for (int i = 0; i < draws; i++)
        {
            YachtPointEnum pick = CategoryOfferDrawer.Draw(CategoryOfferDrawer.CreateDefaultWeights(), Numbers, 1,
                random)[0];
            if (pick == YachtPointEnum.ONES) ones++;
            if (pick == YachtPointEnum.YACHT) yacht++;
        }

        Assert.That((double)ones / draws, Is.EqualTo(10.0 / 79).Within(0.015));
        Assert.That((double)yacht / draws, Is.EqualTo(1.0 / 79).Within(0.015));
    }
}
