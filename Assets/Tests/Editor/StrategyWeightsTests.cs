using DieDiceDie.Shop.Offers;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class StrategyWeightsTests
    {
        static StrategyWeights New() => new StrategyWeights(new StrategyTuning());
        static CategoryAffinity Slot(YachtPointEnum c) => ItemAffinity.OfSlot(c);

        [Test] public void Start_NoStrategy() => Assert.IsFalse(New().HasStrategy);

        [Test]
        public void Pick_RaisesAndPencilDoubles()
        {
            var w = New();
            w.Pick(Slot(YachtPointEnum.FOURKIND), true);
            w.Pick(ItemAffinity.Of(StickerId.Flat(YachtPointEnum.YACHT)), false);
            Assert.AreEqual(3.0, w.Get(YachtPointEnum.FOURKIND), 1e-9);
            Assert.AreEqual(2.0, w.Get(YachtPointEnum.YACHT), 1e-9);
            Assert.IsTrue(w.HasStrategy);
        }

        [Test]
        public void RejectOnlyNeverMakesStrategy()
        {
            var w = New();
            for (int i = 0; i < 5; i++) w.RerollAway(new[] { Slot(YachtPointEnum.FULLHOUSE) });
            Assert.IsFalse(w.HasStrategy);
        }

        [Test]
        public void FirstRerollAway_NoDrop_SecondDrops()
        {
            var w = New();
            var shown = new[] { Slot(YachtPointEnum.FULLHOUSE) };
            w.RerollAway(shown);
            Assert.AreEqual(1.0, w.Get(YachtPointEnum.FULLHOUSE), 1e-9);
            w.RerollAway(shown);
            Assert.AreEqual(0.75, w.Get(YachtPointEnum.FULLHOUSE), 1e-9);
            w.RerollAway(shown);
            Assert.AreEqual(0.5, w.Get(YachtPointEnum.FULLHOUSE), 1e-9);
        }

        [Test]
        public void CountsOncePerCallEvenIfSeveralItemsShown()
        {
            var w = New();
            w.RerollAway(new[] { Slot(YachtPointEnum.YACHT), Slot(YachtPointEnum.YACHT) });
            Assert.AreEqual(1, w.RejectCount(YachtPointEnum.YACHT));
        }

        [Test]
        public void DropUsesMaxAffinityAmongShown()
        {
            var w = New();
            var shown = new[]
            {
                CategoryAffinity.Of((YachtPointEnum.CHOICE, 0.5)),
                CategoryAffinity.Of((YachtPointEnum.CHOICE, 1)),
            };
            w.RerollAway(shown);
            w.RerollAway(shown);
            Assert.AreEqual(0.75, w.Get(YachtPointEnum.CHOICE), 1e-9);
        }

        [Test]
        public void PickResetsRejectCount()
        {
            var w = New();
            var shown = new[] { Slot(YachtPointEnum.YACHT) };
            w.RerollAway(shown);
            w.RerollAway(shown);
            w.Pick(Slot(YachtPointEnum.YACHT), false);
            Assert.AreEqual(0, w.RejectCount(YachtPointEnum.YACHT));
            double before = w.Get(YachtPointEnum.YACHT);
            w.RerollAway(shown);
            Assert.AreEqual(before, w.Get(YachtPointEnum.YACHT), 1e-9);
        }

        [Test]
        public void FloorIsQuarter()
        {
            var w = New();
            for (int i = 0; i < 10; i++) w.RerollAway(new[] { Slot(YachtPointEnum.FULLHOUSE) });
            Assert.AreEqual(0.25, w.Get(YachtPointEnum.FULLHOUSE), 1e-9);
        }

        [Test]
        public void OtherTwoInPickedStripUnchanged()
        {
            var w = New();
            w.Pick(Slot(YachtPointEnum.YACHT), false);
            Assert.AreEqual(1.0, w.Get(YachtPointEnum.FULLHOUSE), 1e-9);
            Assert.AreEqual(1.0, w.Get(YachtPointEnum.FOURKIND), 1e-9);
            Assert.AreEqual(0, w.RejectCount(YachtPointEnum.FULLHOUSE));
        }

        [Test]
        public void Strongest_UnreachableCategory_NoStrategy()
        {
            var w = New();
            w.Pick(Slot(YachtPointEnum.FIVES), true);
            w.Pick(Slot(YachtPointEnum.FIVES), true);
            var reachable = new[] { YachtPointEnum.YACHT, YachtPointEnum.FULLHOUSE };
            Assert.IsEmpty(w.Strongest(reachable));
        }

        [Test]
        public void Strongest_TiesIncluded_AndIsTop()
        {
            var w = New();
            w.Pick(Slot(YachtPointEnum.YACHT), false);
            w.Pick(Slot(YachtPointEnum.FULLHOUSE), false);
            w.Pick(Slot(YachtPointEnum.CHOICE), false);
            w.Pick(Slot(YachtPointEnum.CHOICE), false);
            var s = w.Strongest(new[] { YachtPointEnum.YACHT, YachtPointEnum.FULLHOUSE });
            Assert.AreEqual(2, s.Count);
            Assert.IsTrue(StrategyWeights.IsTop(Slot(YachtPointEnum.YACHT), s));
            Assert.IsFalse(StrategyWeights.IsTop(Slot(YachtPointEnum.CHOICE), s));
            Assert.IsFalse(StrategyWeights.IsTop(CategoryAffinity.None, s));
        }

        [Test]
        public void Reset_ClearsEverything()
        {
            var w = New();
            w.Pick(Slot(YachtPointEnum.YACHT), true);
            w.RerollAway(new[] { Slot(YachtPointEnum.FULLHOUSE) });
            w.Reset();
            Assert.IsFalse(w.HasStrategy);
            Assert.AreEqual(0, w.RejectCount(YachtPointEnum.FULLHOUSE));
        }
    }
}
