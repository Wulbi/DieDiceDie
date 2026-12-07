using System;
using System.Collections.Generic;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

public class StickerOfferDrawerTests
{
    static readonly StickerTuning Default = new StickerTuning();

    [Test]
    public void Weights_MatchSpecFormula()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        Assert.AreEqual(30.0, StickerOfferDrawer.WeightOf(StickerId.Flat(YachtPointEnum.YACHT), p, 1, 0, Default), 1e-9);
        Assert.AreEqual(15.0, StickerOfferDrawer.WeightOf(StickerId.Mult(YachtPointEnum.SIXES), p, 1, 0, Default), 1e-9);
        Assert.AreEqual(10.0, StickerOfferDrawer.WeightOf(StickerId.Flat(YachtPointEnum.CHOICE), p, 1, 0, Default), 1e-9);
        Assert.AreEqual(10.0, StickerOfferDrawer.WeightOf(StickerId.Common(StickerEffect.CreditGain), p, 1, 0, Default), 1e-9);
        Assert.AreEqual(6.0, StickerOfferDrawer.WeightOf(StickerId.Flat(YachtPointEnum.CHOICE), p, 1, 1, Default), 1e-9);
        Assert.AreEqual(2.0, StickerOfferDrawer.WeightOf(StickerId.Flat(YachtPointEnum.CHOICE), p, 1, 5, Default), 1e-9);
    }

    [Test]
    public void Draw_WithWidenedPool_CanOfferNum8AndNothingElseNew()
    {
        var p = StickerTestProfiles.RunStart();
        var pool = StickerCatalog.PoolFor(8, StickerTestProfiles.Original);
        Assert.AreEqual(28 + 4, pool.Count);
        var seen = new HashSet<StickerId>();
        for (int seed = 0; seed < 300; seed++)
            foreach (var id in StickerOfferDrawer.Draw(p, 0, null, Default, new Random(seed), pool).Shown)
                seen.Add(id);
        Assert.IsTrue(seen.Contains(StickerId.Flat(YachtPointEnum.NUM8)));
        Assert.IsFalse(seen.Contains(StickerId.Flat(YachtPointEnum.NUM9)));
    }

    [Test]
    public void Draw_DefaultPool_SameAsExplicitAllD6Pool()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var pool = StickerCatalog.PoolFor(6, StickerTestProfiles.Original);
        for (int seed = 0; seed < 50; seed++)
        {
            var a = StickerOfferDrawer.Draw(p, 1, null, Default, new Random(seed));
            var b = StickerOfferDrawer.Draw(p, 1, null, Default, new Random(seed), pool);
            for (int i = 0; i < 3; i++) Assert.AreEqual(a.Shown[i], b.Shown[i]);
            for (int i = 0; i < 3; i++) Assert.AreEqual(a.FinalProbs[i], b.FinalProbs[i], 0.0);
        }
    }

    [Test]
    public void PityCapped()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        // strategy 2 x pity cap 3.0 x base 10 = 60
        Assert.AreEqual(60.0, StickerOfferDrawer.WeightOf(StickerId.Flat(YachtPointEnum.YACHT), p, 10, 0, Default), 1e-9);
    }

    [Test]
    public void NoStrategy_AllEqual()
    {
        var p = StickerTestProfiles.RunStart();
        foreach (var id in StickerCatalog.All)
            Assert.AreEqual(10.0, StickerOfferDrawer.WeightOf(id, p, 3, 0, Default), 1e-9, id.Key);
    }

    [Test]
    public void ModulesOff_Base()
    {
        var t = new StickerTuning { modules = StickerModules.None };
        var p = StickerTestProfiles.PencilTwoSlots();
        foreach (var id in StickerCatalog.All)
            Assert.AreEqual(10.0, StickerOfferDrawer.WeightOf(id, p, 3, 2, t), 1e-9, id.Key);
        var print = StickerOfferDrawer.Draw(p, 3, null, t, new Random(1));
        Assert.AreEqual(0, print.Modules.Count);
    }

    [Test]
    public void Draw_ThreeDistinct_SeedReproducible()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var a = StickerOfferDrawer.Draw(p, 1, null, Default, new Random(7));
        var b = StickerOfferDrawer.Draw(p, 1, null, Default, new Random(7));
        Assert.AreEqual(3, a.Shown.Count);
        for (int i = 0; i < 3; i++) Assert.AreEqual(a.Shown[i], b.Shown[i]);
        Assert.AreEqual(3, new HashSet<StickerId>(a.Shown).Count);
    }

    [Test]
    public void Draw_NoneCondition_IsUniform()
    {
        var p = StickerTestProfiles.RunStart();
        var t = new StickerTuning { modules = StickerModules.None };
        var rng = new Random(12345);
        var counts = new Dictionary<StickerId, int>();
        const int n = 28000;
        for (int i = 0; i < n; i++)
        {
            var first = StickerOfferDrawer.Draw(p, 0, null, t, rng).Shown[0];
            counts[first] = counts.TryGetValue(first, out int c) ? c + 1 : 1;
        }
        foreach (var id in StickerCatalog.All)
        {
            counts.TryGetValue(id, out int c);
            Assert.AreEqual(1.0 / 28, (double)c / n, 0.006, id.Key);
        }
    }

    [Test]
    public void Guarantee_FirstCardTop()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var t = new StickerTuning { pityGuaranteeAfter = 2 };
        var rng = new Random(99);
        bool nonTopLater = false;
        for (int i = 0; i < 1000; i++)
        {
            var print = StickerOfferDrawer.Draw(p, 2, null, t, rng);
            Assert.AreEqual(StickerTier.Top, p.TierOf(print.Shown[0]));
            Assert.AreEqual(3, new HashSet<StickerId>(print.Shown).Count);
            CollectionAssert.Contains(new List<string>(print.Modules), "guarantee");
            if (p.TierOf(print.Shown[1]) != StickerTier.Top || p.TierOf(print.Shown[2]) != StickerTier.Top) nonTopLater = true;
        }
        Assert.IsTrue(nonTopLater, "cards 2 and 3 should come from the full pool");
    }

    [Test]
    public void TopProb_Reported()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var t = new StickerTuning { modules = StickerModules.None };
        var print = StickerOfferDrawer.Draw(p, 0, null, t, new Random(3));
        Assert.AreEqual(4.0 / 28, print.TopProbBase, 1e-9);
        Assert.AreEqual(4.0 / 28, print.TopProbFinal, 1e-9);
    }

    [Test]
    public void Reported_FinalProbs_AndModules()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var rej = new Dictionary<StickerId, int> { { StickerId.Flat(YachtPointEnum.CHOICE), 1 } };
        var print = StickerOfferDrawer.Draw(p, 1, rej, Default, new Random(5));
        CollectionAssert.AreEqual(new[] { "strategy", "pity", "reject" }, new List<string>(print.Modules));
        Assert.AreEqual(1, print.PityAtPrint);
        Assert.AreSame(p, print.Profile);
        double total = 0;
        foreach (var id in StickerCatalog.All) total += StickerOfferDrawer.WeightOf(id, p, 1, id.Equals(StickerId.Flat(YachtPointEnum.CHOICE)) ? 1 : 0, Default);
        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(10.0 / 280, print.BaseProbs[i], 1e-9);
            double w = StickerOfferDrawer.WeightOf(print.Shown[i], p, 1, rej.TryGetValue(print.Shown[i], out int r) ? r : 0, Default);
            Assert.AreEqual(w / total, print.FinalProbs[i], 1e-9);
        }
        Assert.Greater(print.TopProbFinal, print.TopProbBase);
    }

    [Test]
    public void Guarantee_RequiresPityModule()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var t = new StickerTuning { modules = StickerModules.Strategy, pityGuaranteeAfter = 2 };
        var rng = new Random(99);
        bool nonTopFirst = false;
        for (int i = 0; i < 200; i++)
        {
            var print = StickerOfferDrawer.Draw(p, 2, null, t, rng);
            CollectionAssert.DoesNotContain(new List<string>(print.Modules), "guarantee");
            if (p.TierOf(print.Shown[0]) != StickerTier.Top) nonTopFirst = true;
        }
        Assert.IsTrue(nonTopFirst, "without Pity the first card is not forced Top");
    }

    [Test]
    public void Draw_WeightedFirstCard_MatchesTopProbFinal()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var rng = new Random(2024);
        const int n = 28000;
        int top = 0;
        double reported = 0;
        for (int i = 0; i < n; i++)
        {
            var print = StickerOfferDrawer.Draw(p, 1, null, Default, rng);
            reported = print.TopProbFinal;
            if (p.TierOf(print.Shown[0]) == StickerTier.Top) top++;
        }
        Assert.AreEqual(reported, (double)top / n, 0.01);
    }
}
