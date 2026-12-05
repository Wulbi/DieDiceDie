using System;
using System.Collections.Generic;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

public class StickerPrinterStateTests
{
    static readonly StickerTuning Default = new StickerTuning();

    static StickerPrinterState NewState() => new StickerPrinterState(Default);

    static StickerPrint MakePrint(StrategyProfile profile, int pity, params StickerId[] shown)
    {
        return new StickerPrint(shown, new double[shown.Length], new double[shown.Length],
            0, 0, 0, 0, new List<string>(), profile, pity);
    }

    [Test]
    public void EnsureFirstPrint_SecondCallKeepsStrip()
    {
        var s = NewState();
        var p = StickerTestProfiles.PencilTwoSlots();
        var r = new Random(1);
        s.BeginVisit(0);
        Assert.IsTrue(s.EnsureFirstPrint(p, r));
        var first = new List<StickerId>(s.Strip);
        Assert.IsFalse(s.EnsureFirstPrint(p, r));
        CollectionAssert.AreEqual(first, new List<StickerId>(s.Strip));
        Assert.AreEqual(1, s.FreeReprintsLeft);
        Assert.AreEqual(0, s.PityCount);
        Assert.AreEqual(3, s.Strip.Count);
    }

    [Test]
    public void FirstReprintFree_ThenCost4_6_8()
    {
        var s = NewState();
        var p = StickerTestProfiles.PencilTwoSlots();
        var r = new Random(2);
        s.BeginVisit(0);
        s.EnsureFirstPrint(p, r);
        int cost;
        foreach (int expected in new[] { 0, 4, 6, 8 })
        {
            Assert.AreEqual(expected, s.NextReprintCost);
            Assert.IsTrue(s.CanReprint(100));
            Assert.IsTrue(s.TryReprint(p, 100, r, out cost));
            Assert.AreEqual(expected, cost);
        }

        var s2 = NewState();
        s2.BeginVisit(1);
        s2.EnsureFirstPrint(p, r);
        Assert.AreEqual(2, s2.FreeReprintsLeft);
        Assert.AreEqual(0, s2.NextReprintCost);
        s2.TryReprint(p, 100, r, out cost);
        Assert.AreEqual(0, s2.NextReprintCost);
        s2.TryReprint(p, 100, r, out cost);
        Assert.AreEqual(4, s2.NextReprintCost);
    }

    [Test]
    public void TryReprint_NotEnoughCredits_ChangesNothing()
    {
        var s = NewState();
        var p = StickerTestProfiles.PencilTwoSlots();
        var r = new Random(3);
        s.BeginVisit(0);
        s.EnsureFirstPrint(p, r);
        s.TryReprint(p, 100, r, out _);
        var strip = new List<StickerId>(s.Strip);
        int pity = s.PityCount;
        var rej = new Dictionary<StickerId, int>();
        foreach (var id in StickerCatalog.All) rej[id] = s.RejectionCount(id);
        int events = 0;
        s.PrintResolved += _ => events++;

        Assert.IsFalse(s.CanReprint(3));
        Assert.IsFalse(s.TryReprint(p, 3, r, out int cost));
        Assert.AreEqual(0, cost);
        CollectionAssert.AreEqual(strip, new List<StickerId>(s.Strip));
        Assert.AreEqual(pity, s.PityCount);
        Assert.AreEqual(0, s.PaidReprintsThisVisit);
        foreach (var id in StickerCatalog.All) Assert.AreEqual(rej[id], s.RejectionCount(id));
        Assert.AreEqual(0, events);
    }

    [Test]
    public void Reprint_IncrementsPityAndRejections()
    {
        var s = NewState();
        var p = StickerTestProfiles.PencilTwoSlots();
        var r = new Random(4);
        s.BeginVisit(0);
        s.EnsureFirstPrint(p, r);
        var shown = new List<StickerId>(s.Strip);
        Assert.IsTrue(s.TryReprint(p, 100, r, out _));
        Assert.AreEqual(1, s.PityCount);
        foreach (var id in shown)
        {
            Assert.AreEqual(1, s.RejectionCount(id));
            double w0 = StickerOfferDrawer.WeightOf(id, p, 1, 0, Default);
            double w1 = StickerOfferDrawer.WeightOf(id, p, 1, s.RejectionCount(id), Default);
            Assert.AreEqual(w0 * 0.6, w1, 1e-9);
        }
    }

    [Test]
    public void NoStrategy_PityNotCounted()
    {
        var s = NewState();
        var p = StickerTestProfiles.RunStart();
        var r = new Random(5);
        s.BeginVisit(0);
        s.EnsureFirstPrint(p, r);
        for (int i = 0; i < 3; i++) Assert.IsTrue(s.TryReprint(p, 100, r, out _));
        Assert.AreEqual(0, s.PityCount);
    }

    static StickerPrinterState StateWithPity2(StrategyProfile p, Random r)
    {
        var s = NewState();
        s.BeginVisit(0);
        s.EnsureFirstPrint(p, r);
        s.TryReprint(p, 100, r, out _);
        s.TryReprint(p, 100, r, out _);
        Assert.AreEqual(2, s.PityCount);
        return s;
    }

    [Test]
    public void PickTop_ResetsPity_PickWeaker_Keeps()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var top = StickerId.Flat(YachtPointEnum.YACHT);
        var weaker = StickerId.Flat(YachtPointEnum.SIXES);
        var common = StickerId.Common(StickerEffect.CreditGain);
        Assert.AreEqual(StickerTier.Top, p.TierOf(top));
        Assert.AreEqual(StickerTier.Weaker, p.TierOf(weaker));

        var s = StateWithPity2(p, new Random(6));
        s.SetStripForTest(MakePrint(p, 2, top, weaker, common));
        Assert.IsTrue(s.TryPick(0, out var picked));
        Assert.AreEqual(top, picked);
        Assert.AreEqual(0, s.PityCount);

        s = StateWithPity2(p, new Random(6));
        s.SetStripForTest(MakePrint(p, 2, top, weaker, common));
        Assert.IsTrue(s.TryPick(1, out _));
        Assert.AreEqual(2, s.PityCount);

        s = StateWithPity2(p, new Random(6));
        s.SetStripForTest(MakePrint(p, 2, top, weaker, common));
        Assert.IsTrue(s.TryPick(2, out _));
        Assert.AreEqual(2, s.PityCount);
    }

    [Test]
    public void TryPick_OutOfRange_ChangesNothing()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var s = NewState();
        s.BeginVisit(0);
        s.EnsureFirstPrint(p, new Random(7));
        Assert.IsFalse(s.TryPick(3, out _));
        Assert.IsFalse(s.TryPick(-1, out _));
        Assert.IsFalse(s.Picked);
    }

    [Test]
    public void AfterPick_ReprintAndPickRejected()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var r = new Random(8);
        var s = NewState();
        s.BeginVisit(0);
        s.EnsureFirstPrint(p, r);
        Assert.IsTrue(s.TryPick(0, out _));
        Assert.IsTrue(s.Picked);
        Assert.IsFalse(s.CanReprint(100));
        Assert.IsFalse(s.TryReprint(p, 100, r, out _));
        Assert.IsFalse(s.TryPick(1, out _));
    }

    [Test]
    public void OutsideVisit_Rejected()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var r = new Random(9);
        var s = NewState();
        Assert.IsFalse(s.EnsureFirstPrint(p, r));
        Assert.IsFalse(s.CanReprint(100));
        Assert.IsFalse(s.TryReprint(p, 100, r, out _));
        Assert.IsFalse(s.TryPick(0, out _));

        s.BeginVisit(0);
        s.EnsureFirstPrint(p, r);
        s.EndVisit();
        Assert.IsFalse(s.VisitOpen);
        Assert.IsFalse(s.HasStrip);
        Assert.IsFalse(s.EnsureFirstPrint(p, r));
        Assert.IsFalse(s.TryReprint(p, 100, r, out _));
        Assert.IsFalse(s.TryPick(0, out _));
    }

    [Test]
    public void Pity_PersistsAcrossVisits_ResetRunClears()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var s = StateWithPity2(p, new Random(10));
        s.EndVisit();
        Assert.AreEqual(2, s.PityCount);
        s.BeginVisit(0);
        Assert.AreEqual(2, s.PityCount);
        s.ResetRun();
        Assert.AreEqual(0, s.PityCount);
        Assert.IsFalse(s.VisitOpen);
    }

    [Test]
    public void Rejections_ClearedPerVisit()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var s = StateWithPity2(p, new Random(11));
        int rejectedBefore = 0;
        foreach (var id in StickerCatalog.All) if (s.RejectionCount(id) > 0) rejectedBefore++;
        Assert.Greater(rejectedBefore, 0);
        s.EndVisit();
        s.BeginVisit(0);
        s.EnsureFirstPrint(p, new Random(12));
        foreach (var id in StickerCatalog.All) Assert.AreEqual(0, s.RejectionCount(id));
    }

    [Test]
    public void PrintResolved_OncePerPrint()
    {
        var p = StickerTestProfiles.PencilTwoSlots();
        var r = new Random(13);
        var s = NewState();
        var events = new List<StickerPrintOutcome>();
        s.PrintResolved += e => events.Add(e);
        s.BeginVisit(0);
        s.EnsureFirstPrint(p, r);
        s.TryReprint(p, 100, r, out _);
        s.TryReprint(p, 100, r, out _);
        Assert.AreEqual(2, events.Count);
        Assert.AreEqual(-1, events[0].PickedIndex);
        Assert.AreEqual(-1, events[1].PickedIndex);
        Assert.AreEqual(0, events[0].VisitPrintIndex);
        Assert.AreEqual(1, events[1].VisitPrintIndex);
        Assert.IsFalse(events[1].Paid);
        s.TryPick(1, out _);
        Assert.AreEqual(3, events.Count);
        Assert.AreEqual(1, events[2].PickedIndex);
        Assert.AreEqual(2, events[2].VisitPrintIndex);
        Assert.IsTrue(events[2].Paid);
        Assert.AreEqual(4, events[2].Cost);
        Assert.AreEqual(2, events[2].PityBefore);
        s.EndVisit();
        Assert.AreEqual(3, events.Count);

        events.Clear();
        s.BeginVisit(0);
        s.EnsureFirstPrint(p, r);
        s.TryReprint(p, 100, r, out _);
        s.EndVisit();
        Assert.AreEqual(2, events.Count);
        Assert.AreEqual(-1, events[1].PickedIndex);
        s.EndVisit();
        Assert.AreEqual(2, events.Count);
    }
}
