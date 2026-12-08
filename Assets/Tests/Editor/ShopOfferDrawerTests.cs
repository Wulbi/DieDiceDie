using System;
using System.Collections.Generic;
using System.Linq;
using DieDiceDie.Dice;
using DieDiceDie.Shop;
using DieDiceDie.Shop.Offers;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class ShopOfferDrawerTests
    {
        const double Eps = 1e-9;

        static readonly IReadOnlyList<DieKind> GachaPool = ShopTuning.GachaWeights.Select(w => w.Kind).ToList();
        static double GachaWeight(DieKind k) => ShopTuning.GachaWeights.First(w => w.Kind == k).Weight;

        static StrategyWeights FourKindStrategy()
        {
            var w = new StrategyWeights(new StrategyTuning());
            w.Pick(ItemAffinity.OfSlot(YachtPointEnum.FOURKIND), false); // W(FOURKIND) = 2, others 1
            return w;
        }

        static OfferTuning Tuning(OfferModules m) => new OfferTuning { modules = m };

        static OfferStrip<DieKind> DrawGacha(StrategyWeights w, int pity, Func<DieKind, int> rej, OfferTuning t, Random random)
            => ShopOfferDrawer.Draw(GachaPool, GachaWeight, ItemAffinity.Of, w, pity, rej, t, true, ShopTuning.GachaOfferCount, random);

        // Every sticker shown once, so each one's final/base probability ratio is visible.
        static OfferStrip<StickerId> DrawAllStickers(StrategyWeights w, int pity, Func<StickerId, int> rej, OfferTuning t,
            IReadOnlyList<StickerId> pool = null)
        {
            pool = pool ?? StickerCatalog.All;
            return ShopOfferDrawer.Draw(pool, _ => 10.0, ItemAffinity.Of, w, pity, rej, t, false, pool.Count, new Random(5));
        }

        static double Ratio(OfferStrip<StickerId> s, StickerId id)
        {
            int k = s.Shown.ToList().IndexOf(id);
            Assert.GreaterOrEqual(k, 0, id.ToString());
            return s.FinalProbs[k] / s.BaseProbs[k];
        }

        static readonly StickerId FourKind = StickerId.Flat(YachtPointEnum.FOURKIND);
        static readonly StickerId Yacht = StickerId.Flat(YachtPointEnum.YACHT);
        static readonly StickerId Credit = StickerId.Common(StickerEffect.CreditGain);

        [Test]
        public void None_EqualsBaseWeights()
        {
            // Strategy, pity and rejections all present, but every module is off.
            var s = DrawGacha(FourKindStrategy(), 3, _ => 2, Tuning(OfferModules.None), new Random(11));
            Assert.AreEqual(3, s.Shown.Count);
            for (int k = 0; k < s.Shown.Count; k++)
            {
                Assert.AreEqual(GachaWeight(s.Shown[k]) / 17.0, s.BaseProbs[k], Eps);
                Assert.AreEqual(s.BaseProbs[k], s.FinalProbs[k], Eps);
            }
            CollectionAssert.IsEmpty(s.Modules);
        }

        [Test]
        public void None_GachaMatchesGachaRoller()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var drawerRandom = new Random(seed);
                var rollerRandom = new Random(seed);
                var s = DrawGacha(FourKindStrategy(), 4, _ => 1, Tuning(OfferModules.None), drawerRandom);
                CollectionAssert.AreEqual(GachaRoller.Roll(rollerRandom), s.Shown, $"seed {seed}");
                // Same number of Random calls: both streams continue identically.
                Assert.AreEqual(rollerRandom.Next(), drawerRandom.Next(), $"seed {seed}");
            }
        }

        [Test]
        public void NoRepeats_ThreeDistinct()
        {
            var w = FourKindStrategy();
            for (int seed = 0; seed < 200; seed++)
            {
                var s = ShopOfferDrawer.Draw(StickerCatalog.All, _ => 10.0, ItemAffinity.Of, w, 2, _ => 0,
                    Tuning(OfferModules.All), false, 3, new Random(seed));
                Assert.AreEqual(3, s.Shown.Count, $"seed {seed}");
                Assert.AreEqual(3, s.Shown.Distinct().Count(), $"seed {seed}");
            }
        }

        [Test]
        public void NoRepeats_SmallPoolShowsWholePool()
        {
            var pool = new[] { FourKind, Credit };
            var s = ShopOfferDrawer.Draw(pool, _ => 10.0, ItemAffinity.Of, FourKindStrategy(), 0, null,
                Tuning(OfferModules.All), false, 3, new Random(1));
            CollectionAssert.AreEquivalent(pool, s.Shown);
        }

        [Test]
        public void Strategy_TopItemTwiceLowest()
        {
            var s = DrawAllStickers(FourKindStrategy(), 0, _ => 0, Tuning(OfferModules.Strategy));
            double lowest = s.Shown.Select(id => Ratio(s, id)).Min();
            // Scores: FOURKIND stickers 2, other category stickers 1, common stickers 0 -> multipliers 2, 1.5, 1.
            Assert.AreEqual(2.0, Ratio(s, FourKind) / lowest, Eps);
            Assert.AreEqual(1.5, Ratio(s, Yacht) / lowest, Eps);
            Assert.AreEqual(1.0, Ratio(s, Credit) / lowest, Eps);
            Assert.IsTrue(s.HadTop);
            Assert.Greater(s.TopProbFinal, s.TopProbBase);
            CollectionAssert.AreEqual(new[] { "strategy" }, s.Modules);
        }

        [Test]
        public void Pity_CappedAtThree()
        {
            var s = DrawAllStickers(FourKindStrategy(), 10, _ => 0, Tuning(OfferModules.Pity));
            Assert.AreEqual(3.0, Ratio(s, FourKind) / Ratio(s, Credit), Eps);
            Assert.AreEqual(1.0, Ratio(s, Yacht) / Ratio(s, Credit), Eps); // not top: no pity boost
            Assert.AreEqual(10, s.PityAtDraw);
            CollectionAssert.AreEqual(new[] { "pity" }, s.Modules);

            var two = DrawAllStickers(FourKindStrategy(), 2, _ => 0, Tuning(OfferModules.Pity));
            Assert.AreEqual(2.0, Ratio(two, FourKind) / Ratio(two, Credit), Eps);
        }

        [Test]
        public void Reject_FloorPointTwo()
        {
            var s = DrawAllStickers(FourKindStrategy(), 0, id => id.Equals(Yacht) ? 5 : id.Equals(FourKind) ? 2 : 0,
                Tuning(OfferModules.Reject));
            Assert.AreEqual(0.2, Ratio(s, Yacht) / Ratio(s, Credit), Eps);      // 0.6^5 = 0.078 -> floor 0.2
            Assert.AreEqual(0.36, Ratio(s, FourKind) / Ratio(s, Credit), Eps);  // 0.6^2
            CollectionAssert.AreEqual(new[] { "reject" }, s.Modules);
        }

        [Test]
        public void UnreachableStrategy_NoTopNoBoost()
        {
            // W(FOURKIND) = 2 but this pool cannot offer FOURKIND: the machine has no strategy.
            var pool = new[] { StickerId.Flat(YachtPointEnum.ONES), StickerId.Mult(YachtPointEnum.TWOS), Credit };
            var s = DrawAllStickers(FourKindStrategy(), 10, _ => 0, Tuning(OfferModules.All), pool);
            for (int k = 0; k < s.Shown.Count; k++)
                Assert.AreEqual(s.BaseProbs[k], s.FinalProbs[k], Eps);
            Assert.IsFalse(s.HadTop);
            Assert.AreEqual(0.0, s.TopProbBase, Eps);
            Assert.AreEqual(0.0, s.TopProbFinal, Eps);
            CollectionAssert.IsEmpty(s.Modules);
        }

        [Test]
        public void SameSeedSameStrip()
        {
            Func<StickerId, int> rej = id => id.Equals(Yacht) ? 1 : 0;
            var a = ShopOfferDrawer.Draw(StickerCatalog.All, _ => 10.0, ItemAffinity.Of, FourKindStrategy(), 2, rej,
                Tuning(OfferModules.All), false, 3, new Random(77));
            var b = ShopOfferDrawer.Draw(StickerCatalog.All, _ => 10.0, ItemAffinity.Of, FourKindStrategy(), 2, rej,
                Tuning(OfferModules.All), false, 3, new Random(77));
            CollectionAssert.AreEqual(a.Shown, b.Shown);
            CollectionAssert.AreEqual(a.FinalProbs, b.FinalProbs);
            Assert.AreEqual(a.HadTop, b.HadTop);
        }

        [TestCase(OfferModules.None, "none")]
        [TestCase(OfferModules.All, "all")]
        [TestCase(OfferModules.Strategy, "strategy")]
        [TestCase(OfferModules.Strategy | OfferModules.Pity, "strategy+pity")]
        [TestCase(OfferModules.Pity | OfferModules.Reject, "pity+reject")]
        public void ConditionName_Names(OfferModules m, string name) => Assert.AreEqual(name, Tuning(m).ConditionName);
    }
}
