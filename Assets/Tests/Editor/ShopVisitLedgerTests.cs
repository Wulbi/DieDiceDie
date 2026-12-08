using DieDiceDie.Shop.Offers;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class ShopVisitLedgerTests
    {
        static ShopVisitLedger Visit(int freeUses, int discountStickers)
        {
            var ledger = new ShopVisitLedger(new ShopPricing());
            ledger.BeginVisit(freeUses, discountStickers);
            return ledger;
        }

        static void Charge(ShopVisitLedger ledger, ShopMachineKind m)
        {
            int credits = 1000;
            Assert.IsTrue(ledger.TryCharge(m, ref credits, out _), m.ToString());
        }

        [Test]
        public void Ledger_FirstUseIsPaid()
        {
            var ledger = Visit(0, 0);
            Assert.AreEqual(12, ledger.NextPrice(ShopMachineKind.Gacha));

            int credits = 20;
            Assert.IsTrue(ledger.TryCharge(ShopMachineKind.Gacha, ref credits, out int cost));
            Assert.AreEqual(12, cost);
            Assert.AreEqual(8, credits);
            Assert.AreEqual(1, ledger.PaidUses(ShopMachineKind.Gacha));
        }

        [Test]
        public void Ledger_FreeUseDoesNotClimb()
        {
            var ledger = Visit(1, 0);
            Assert.AreEqual(1, ledger.FreeUsesLeft(ShopMachineKind.Gacha));
            Assert.AreEqual(0, ledger.NextPrice(ShopMachineKind.Gacha));

            int credits = 30;
            Assert.IsTrue(ledger.TryCharge(ShopMachineKind.Gacha, ref credits, out int cost));
            Assert.AreEqual(0, cost);
            Assert.AreEqual(30, credits);
            Assert.AreEqual(0, ledger.PaidUses(ShopMachineKind.Gacha));
            Assert.AreEqual(0, ledger.FreeUsesLeft(ShopMachineKind.Gacha));
            Assert.AreEqual(12, ledger.NextPrice(ShopMachineKind.Gacha));

            Assert.IsTrue(ledger.TryCharge(ShopMachineKind.Gacha, ref credits, out cost));
            Assert.AreEqual(12, cost);
            Assert.AreEqual(18, ledger.NextPrice(ShopMachineKind.Gacha));

            // The free use is per machine: the printer still has its own.
            Assert.AreEqual(1, ledger.FreeUsesLeft(ShopMachineKind.Printer));
            Assert.AreEqual(0, ledger.NextPrice(ShopMachineKind.Printer));
        }

        [Test]
        public void Ledger_PerMachineLadders()
        {
            var ledger = Visit(0, 0);
            Charge(ledger, ShopMachineKind.Gacha);
            Charge(ledger, ShopMachineKind.Gacha);
            Assert.AreEqual(24, ledger.NextPrice(ShopMachineKind.Gacha));
            Assert.AreEqual(10, ledger.NextPrice(ShopMachineKind.Printer));
            Assert.AreEqual(0, ledger.PaidUses(ShopMachineKind.Printer));
        }

        [Test]
        public void Ledger_NewVisitResetsLadder()
        {
            var ledger = Visit(1, 0);
            Charge(ledger, ShopMachineKind.Gacha);
            Charge(ledger, ShopMachineKind.Gacha);
            Charge(ledger, ShopMachineKind.Gacha);
            Assert.AreEqual(24, ledger.NextPrice(ShopMachineKind.Gacha)); // free, 12, 18 -> next 24

            ledger.BeginVisit(0, 0);
            Assert.AreEqual(0, ledger.PaidUses(ShopMachineKind.Gacha));
            Assert.AreEqual(0, ledger.FreeUsesLeft(ShopMachineKind.Gacha));
            Assert.AreEqual(12, ledger.NextPrice(ShopMachineKind.Gacha));
        }

        [Test]
        public void Ledger_DiscountAppliesToEveryStep()
        {
            var ledger = Visit(0, 1);
            Assert.AreEqual(9, ledger.NextPrice(ShopMachineKind.Gacha));
            Charge(ledger, ShopMachineKind.Gacha);
            Assert.AreEqual(14, ledger.NextPrice(ShopMachineKind.Gacha)); // ceil(18 x 0.75) = ceil(13.5)
        }

        [Test]
        public void Ledger_InsufficientCredits_RefusesAndKeepsCredits()
        {
            var ledger = Visit(0, 0);
            int credits = 5;
            Assert.IsFalse(ledger.TryCharge(ShopMachineKind.Gacha, ref credits, out int cost));
            Assert.AreEqual(5, credits);
            Assert.AreEqual(0, cost);
            Assert.AreEqual(0, ledger.PaidUses(ShopMachineKind.Gacha));
            Assert.AreEqual(12, ledger.NextPrice(ShopMachineKind.Gacha));
        }
    }
}
