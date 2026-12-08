using System;

namespace DieDiceDie.Shop.Offers
{
    public enum ShopMachineKind { Gacha, NumberPencil, SpecialPencil, FacePencil, Printer }

    /// <summary>
    /// Credit price of one shop use: each paid use in a visit climbs the machine's ladder by half its base,
    /// and every discount sticker takes a share off (capped). Never below 1 credit.
    /// </summary>
    [Serializable]
    public sealed class ShopPricing
    {
        public int gachaBase = 12, numberPencilBase = 8, specialPencilBase = 10, facePencilBase = 8, printerBase = 10;
        public int discountPercentPerSticker = 25, maxDiscountPercent = 50;

        public int Base(ShopMachineKind m)
        {
            switch (m)
            {
                case ShopMachineKind.Gacha: return gachaBase;
                case ShopMachineKind.NumberPencil: return numberPencilBase;
                case ShopMachineKind.SpecialPencil: return specialPencilBase;
                case ShopMachineKind.FacePencil: return facePencilBase;
                case ShopMachineKind.Printer: return printerBase;
                default: throw new ArgumentOutOfRangeException(nameof(m), m, null);
            }
        }

        /// <summary>Price rise per paid use: ceil(Base / 2).</summary>
        public int Step(ShopMachineKind m) => (Base(m) + 1) / 2;

        /// <summary>ceil((base + step x n) x (1 - discount)), at least 1.</summary>
        public int Price(ShopMachineKind m, int paidUsesThisVisit, int discountStickers)
        {
            int full = Base(m) + Step(m) * Math.Max(0, paidUsesThisVisit);
            int discount = Math.Min(discountPercentPerSticker * Math.Max(0, discountStickers), maxDiscountPercent);
            int keep = 100 - Math.Max(0, Math.Min(100, discount));
            int price = (full * keep + 99) / 100; // integer ceil of full x keep / 100
            return Math.Max(1, price);
        }
    }
}
