using System;
using System.Collections.Generic;

namespace DieDiceDie.Shop.Offers
{
    /// <summary>
    /// One shop visit's use record per machine: free uses left and paid uses so far (the price ladder).
    /// Free uses do not climb the ladder.
    /// </summary>
    public sealed class ShopVisitLedger
    {
        readonly ShopPricing _pricing;
        readonly Dictionary<ShopMachineKind, int> _paid = new Dictionary<ShopMachineKind, int>();
        readonly Dictionary<ShopMachineKind, int> _freeUsed = new Dictionary<ShopMachineKind, int>();
        int _freeUsesPerMachine;
        int _discountStickers;

        public ShopVisitLedger(ShopPricing p) => _pricing = p ?? throw new ArgumentNullException(nameof(p));

        /// <param name="freeUsesPerMachine">Number of ShopFreeReprint stickers: free uses for every machine.</param>
        /// <param name="discountStickers">Number of ShopDiscount stickers.</param>
        public void BeginVisit(int freeUsesPerMachine, int discountStickers)
        {
            _paid.Clear();
            _freeUsed.Clear();
            _freeUsesPerMachine = Math.Max(0, freeUsesPerMachine);
            _discountStickers = Math.Max(0, discountStickers);
        }

        public int PaidUses(ShopMachineKind m) => _paid.TryGetValue(m, out int n) ? n : 0;

        public int FreeUsesLeft(ShopMachineKind m)
            => Math.Max(0, _freeUsesPerMachine - (_freeUsed.TryGetValue(m, out int n) ? n : 0));

        /// <summary>Cost of the machine's next use: 0 while a free use is left.</summary>
        public int NextPrice(ShopMachineKind m)
            => FreeUsesLeft(m) > 0 ? 0 : _pricing.Price(m, PaidUses(m), _discountStickers);

        /// <summary>Charges the next use. Not enough credits: returns false and leaves credits untouched (cost 0).</summary>
        public bool TryCharge(ShopMachineKind m, ref int credits, out int cost)
        {
            int price = NextPrice(m);
            if (price > credits)
            {
                cost = 0;
                return false;
            }

            if (FreeUsesLeft(m) > 0) _freeUsed[m] = (_freeUsed.TryGetValue(m, out int f) ? f : 0) + 1;
            else _paid[m] = PaidUses(m) + 1;
            credits -= price;
            cost = price;
            return true;
        }
    }
}
