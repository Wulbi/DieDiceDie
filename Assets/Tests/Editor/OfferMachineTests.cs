using System;
using System.Collections.Generic;
using DieDiceDie.Shop.Offers;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class OfferMachineTests
    {
        static readonly StickerId FourKind = StickerId.Flat(YachtPointEnum.FOURKIND);
        static readonly StickerId Yacht = StickerId.Flat(YachtPointEnum.YACHT);
        static readonly StickerId Choice = StickerId.Flat(YachtPointEnum.CHOICE);
        static readonly StickerId Credit = StickerId.Common(StickerEffect.CreditGain);

        static OfferMachine<StickerId> NewPrinter() => new OfferMachine<StickerId>(ShopMachineKind.Printer, ItemAffinity.Of);

        static StrategyWeights NoStrategy() => new StrategyWeights(new StrategyTuning());

        static StrategyWeights FourKindStrategy()
        {
            var w = NoStrategy();
            w.Pick(ItemAffinity.OfSlot(YachtPointEnum.FOURKIND), false); // W(FOURKIND) = 2
            return w;
        }

        static Func<int, Func<StickerId, int>, OfferStrip<StickerId>> Fixed(bool hadTop, params StickerId[] shown)
            => (pity, rej) => new OfferStrip<StickerId> { Shown = shown, HadTop = hadTop, PityAtDraw = pity };

        // The real shared drawer, as the game will call it.
        static Func<int, Func<StickerId, int>, OfferStrip<StickerId>> RealDraw(StrategyWeights w, Random random)
            => (pity, rej) => ShopOfferDrawer.Draw(StickerCatalog.All, _ => 10.0, ItemAffinity.Of, w, pity, rej,
                new OfferTuning(), false, 3, random);

        [Test]
        public void Machine_ReopenKeepsStrip()
        {
            var m = NewPrinter();
            var w = NoStrategy();
            int draws = 0;
            var draw = RealDraw(w, new Random(3));
            var strip = m.Use(w, (p, r) => { draws++; return draw(p, r); }, false);

            Assert.AreSame(strip, m.Current);
            Assert.IsFalse(m.PickedCurrent);
            // Closing and reopening the machine just reads Current again.
            Assert.AreSame(strip, m.Current);
            Assert.AreEqual(1, draws);
        }

        [Test]
        public void Machine_ReuseWithoutPick_CountsRejection()
        {
            var m = NewPrinter();
            var w = NoStrategy();
            var draw = RealDraw(w, new Random(7));
            var first = m.Use(w, draw, false);
            foreach (StickerId id in first.Shown) Assert.AreEqual(0, m.Rejections(id), id.Key);

            var seenByDraw = new List<int>();
            m.Use(w, (p, rej) =>
            {
                foreach (StickerId id in first.Shown) seenByDraw.Add(rej(id));
                return draw(p, rej);
            }, false);

            CollectionAssert.AreEqual(new[] { 1, 1, 1 }, seenByDraw);
            foreach (StickerId id in first.Shown)
            {
                Assert.AreEqual(1, m.Rejections(id), id.Key);
                CategoryAffinity a = ItemAffinity.Of(id);
                foreach (YachtPointEnum c in a.Categories)
                {
                    Assert.AreEqual(1, w.RejectCount(c), c.ToString());   // RerollAway was called
                    Assert.AreEqual(1.0, w.Get(c), 1e-9, c.ToString());     // first rejection keeps W
                }
            }
        }

        [Test]
        public void Machine_ReuseAfterPick_NoRejection()
        {
            var m = NewPrinter();
            var w = NoStrategy();
            m.Use(w, Fixed(false, Yacht, Choice, Credit), false);
            Assert.IsTrue(m.TryPick(2, w, false, Array.Empty<YachtPointEnum>(), out StickerId picked));
            Assert.AreEqual(Credit, picked);
            Assert.IsTrue(m.PickedCurrent);

            m.Use(w, Fixed(false, Yacht, Choice, Credit), false);
            Assert.IsFalse(m.PickedCurrent);
            Assert.AreEqual(0, m.Rejections(Yacht));
            Assert.AreEqual(0, m.Rejections(Choice));
            Assert.AreEqual(0, m.Rejections(Credit));
            Assert.AreEqual(0, w.RejectCount(YachtPointEnum.YACHT));
            Assert.AreEqual(0, w.RejectCount(YachtPointEnum.CHOICE));
        }

        [Test]
        public void Machine_PickRaisesWeightsOnce()
        {
            var m = NewPrinter();
            var w = NoStrategy();
            m.Use(w, Fixed(false, Yacht, Choice, Credit), false);
            Assert.IsTrue(m.TryPick(0, w, true, Array.Empty<YachtPointEnum>(), out _));
            Assert.AreEqual(3.0, w.Get(YachtPointEnum.YACHT), 1e-9); // pencil-slot gain 2
            Assert.IsFalse(m.TryPick(1, w, false, Array.Empty<YachtPointEnum>(), out _));
            Assert.IsFalse(m.TryPick(5, w, false, Array.Empty<YachtPointEnum>(), out _));
            Assert.AreEqual(1.0, w.Get(YachtPointEnum.CHOICE), 1e-9);
        }

        [Test]
        public void Machine_PityOnlyWhenNoTop()
        {
            var m = NewPrinter();
            var w = FourKindStrategy();
            m.Use(w, Fixed(false, Yacht, Choice, Credit), true);
            Assert.AreEqual(1, m.Pity);
            var strip = m.Use(w, Fixed(true, FourKind, Choice, Credit), true);
            Assert.AreEqual(1, strip.PityAtDraw, "draw sees the pity before this use");
            Assert.AreEqual(1, m.Pity);
            m.Use(w, Fixed(false, Yacht, Choice, Credit), true);
            Assert.AreEqual(2, m.Pity);
        }

        [Test]
        public void Machine_PickTopResetsPity()
        {
            var m = NewPrinter();
            var w = FourKindStrategy();
            m.Use(w, Fixed(false, Yacht, Choice, Credit), true);
            m.Use(w, Fixed(false, Yacht, Choice, Credit), true);
            Assert.AreEqual(2, m.Pity);

            m.Use(w, Fixed(true, FourKind, Choice, Credit), true);
            var strongest = w.Strongest(new[] { YachtPointEnum.FOURKIND, YachtPointEnum.CHOICE });
            Assert.IsTrue(m.TryPick(0, w, false, strongest, out StickerId picked));
            Assert.AreEqual(FourKind, picked);
            Assert.AreEqual(0, m.Pity);
        }

        [Test]
        public void Machine_PickNonTopKeepsPity()
        {
            var m = NewPrinter();
            var w = FourKindStrategy();
            m.Use(w, Fixed(false, Yacht, Choice, Credit), true);
            var strongest = w.Strongest(new[] { YachtPointEnum.FOURKIND, YachtPointEnum.CHOICE });
            Assert.IsTrue(m.TryPick(1, w, false, strongest, out _));
            Assert.AreEqual(1, m.Pity);
        }

        [Test]
        public void Machine_UnreachableStrategy_PityStays()
        {
            var m = NewPrinter();
            var w = FourKindStrategy();
            for (int i = 0; i < 3; i++) m.Use(w, Fixed(false, Yacht, Choice, Credit), false);
            Assert.AreEqual(0, m.Pity);
        }

        [Test]
        public void Machine_EndVisitKeepsPity_ResetRunClears()
        {
            var m = NewPrinter();
            var w = FourKindStrategy();
            m.Use(w, Fixed(false, Yacht, Choice, Credit), true);
            m.Use(w, Fixed(false, Yacht, Choice, Credit), true);
            Assert.AreEqual(2, m.Pity);
            Assert.AreEqual(1, m.Rejections(Yacht));

            m.EndVisit();
            Assert.IsNull(m.Current);
            Assert.IsFalse(m.PickedCurrent);
            Assert.AreEqual(0, m.Rejections(Yacht));
            Assert.AreEqual(2, m.Pity);

            // The first use of the next visit rejects nothing: the old strip is gone.
            m.Use(w, Fixed(true, FourKind, Choice, Credit), true);
            Assert.AreEqual(0, m.Rejections(Yacht));
            Assert.AreEqual(2, m.Pity);

            m.ResetRun();
            Assert.IsNull(m.Current);
            Assert.AreEqual(0, m.Pity);
            Assert.AreEqual(0, m.Rejections(FourKind));
        }
    }
}
