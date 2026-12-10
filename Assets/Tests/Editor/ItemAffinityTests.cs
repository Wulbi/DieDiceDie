using System.Linq;
using DieDiceDie.Dice;
using DieDiceDie.Shop.Offers;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class ItemAffinityTests
    {
        [Test]
        public void Affinity_D4Table()
        {
            var a = ItemAffinity.Of(DieKind.D4);
            Assert.AreEqual(1, a[YachtPointEnum.YACHT]);
            Assert.AreEqual(1, a[YachtPointEnum.FOURKIND]);
            Assert.AreEqual(1, a[YachtPointEnum.FULLHOUSE]);
            Assert.AreEqual(0.5, a[YachtPointEnum.ONES]);
            Assert.AreEqual(0.5, a[YachtPointEnum.FOURS]);
            Assert.AreEqual(0, a[YachtPointEnum.FIVES]);
            Assert.AreEqual(0, a[YachtPointEnum.SSTRAIGHT]);
        }

        [Test]
        public void Affinity_D6Table()
        {
            var a = ItemAffinity.Of(DieKind.D6);
            Assert.AreEqual(1, a[YachtPointEnum.SSTRAIGHT]);
            Assert.AreEqual(1, a[YachtPointEnum.LSTRAIGHT]);
            Assert.AreEqual(0.5, a[YachtPointEnum.SIXES]);
            Assert.AreEqual(0, a[YachtPointEnum.NUM7]);
        }

        [Test]
        public void Affinity_D10Table()
        {
            var a = ItemAffinity.Of(DieKind.D10);
            Assert.AreEqual(1, a[YachtPointEnum.CHOICE]);
            Assert.AreEqual(1, a[YachtPointEnum.NUM7]);
            Assert.AreEqual(1, a[YachtPointEnum.NUM10]);
            Assert.AreEqual(0, a[YachtPointEnum.NUM11]);
            Assert.AreEqual(0, a[YachtPointEnum.SIXES]);
        }

        [Test]
        public void Affinity_D20Table()
        {
            var a = ItemAffinity.Of(DieKind.D20);
            Assert.AreEqual(1, a[YachtPointEnum.NUM7]);
            Assert.AreEqual(1, a[YachtPointEnum.NUM20]);
            Assert.AreEqual(0.5, a[YachtPointEnum.CHOICE]);
            Assert.AreEqual(0, a[YachtPointEnum.SIXES]);
        }

        [Test]
        public void Affinity_FaceEditUp()
        {
            var a = ItemAffinity.OfFaceEdit(2, 6);
            Assert.AreEqual(1, a[YachtPointEnum.SIXES]);
            Assert.AreEqual(0.5, a[YachtPointEnum.CHOICE]);
            Assert.AreEqual(0.5, a[YachtPointEnum.FOURKIND]);
        }

        [Test]
        public void Affinity_FaceEditDown_OnlyNumber()
        {
            var a = ItemAffinity.OfFaceEdit(6, 2);
            Assert.AreEqual(1, a[YachtPointEnum.TWOS]);
            Assert.AreEqual(0, a[YachtPointEnum.CHOICE]);
        }

        [Test]
        public void Affinity_FaceEditAboveRange_SkipsNumber()
        {
            var a = ItemAffinity.OfFaceEdit(2, 25);
            Assert.AreEqual(0.5, a[YachtPointEnum.CHOICE]);
            Assert.AreEqual(2, a.Categories.Count());
        }

        [Test]
        public void Affinity_Stickers()
        {
            Assert.AreEqual(1, ItemAffinity.Of(StickerId.Flat(YachtPointEnum.YACHT))[YachtPointEnum.YACHT]);
            Assert.AreEqual(1, ItemAffinity.Of(StickerId.Mult(YachtPointEnum.SIXES))[YachtPointEnum.SIXES]);
            Assert.IsEmpty(ItemAffinity.Of(StickerId.Common(StickerEffect.AllFlat)).Categories);
        }

        [Test]
        public void Affinity_Slot()
        {
            Assert.AreEqual(1, ItemAffinity.OfSlot(YachtPointEnum.CHOICE)[YachtPointEnum.CHOICE]);
        }
    }
}
