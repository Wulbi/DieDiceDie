using DieDiceDie.Shop.Offers;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class ShopPricingTests
    {
        [TestCase(ShopMachineKind.Gacha, 0, 12)]
        [TestCase(ShopMachineKind.Gacha, 1, 18)]
        [TestCase(ShopMachineKind.Gacha, 2, 24)]
        [TestCase(ShopMachineKind.SpecialPencil, 1, 15)]
        [TestCase(ShopMachineKind.NumberPencil, 1, 12)]
        [TestCase(ShopMachineKind.Printer, 2, 20)]
        public void Price_Ladder(ShopMachineKind m, int n, int price) => Assert.AreEqual(price, new ShopPricing().Price(m, n, 0));

        // Gacha 12: -25% -> 9, -50% -> 6, capped at 50%.
        [TestCase(1, 9)]
        [TestCase(2, 6)]
        [TestCase(3, 6)]
        public void Price_Discount(int stickers, int price)
            => Assert.AreEqual(price, new ShopPricing().Price(ShopMachineKind.Gacha, 0, stickers));

        [Test]
        public void Price_DiscountNeverBelowOne()
        {
            var p = new ShopPricing { gachaBase = 1 };
            Assert.AreEqual(1, p.Price(ShopMachineKind.Gacha, 0, 2));

            var free = new ShopPricing { gachaBase = 0 };
            Assert.AreEqual(1, free.Price(ShopMachineKind.Gacha, 0, 0));
        }
    }
}
