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
        // rejectFactor is a float field (0.6f), so the reject results differ from 6 by ~2e-7
        Assert.AreEqual(6.0, StickerOfferDrawer.WeightOf(StickerId.Flat(YachtPointEnum.CHOICE), p, 1, 1, Default), 1e-5);
        Assert.AreEqual(2.0, StickerOfferDrawer.WeightOf(StickerId.Flat(YachtPointEnum.CHOICE), p, 1, 5, Default), 1e-5);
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
        for (int i = 0; i < 1000; i++)
        {
            var print = StickerOfferDrawer.Draw(p, 2, null, t, rng);
            Assert.AreEqual(StickerTier.Top, p.TierOf(print.Shown[0]));
            Assert.AreEqual(3, new HashSet<StickerId>(print.Shown).Count);
        }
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
}
