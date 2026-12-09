using System.Globalization;
using DieDiceDie.Shop.Offers;

namespace DieDiceDie.Stickers
{
    public static class StickerText
    {
        /// <param name="pricing">The live shop pricing (the discount sticker's percentage); null = default pricing.</param>
        public static string Describe(StickerId id, StickerTuning t, ShopPricing pricing = null)
        {
            var inv = CultureInfo.InvariantCulture;
            switch (id.Effect)
            {
                case StickerEffect.CategoryFlat:
                    return Localization.Get("sticker.category_flat", YachtScoreRules.GetDisplayName(id.Category),
                        t.categoryFlatBonus.ToString(inv));
                case StickerEffect.CategoryMult:
                    return Localization.Get("sticker.category_mult", YachtScoreRules.GetDisplayName(id.Category),
                        t.MultiplierFor(id.Category).ToString("0.##", inv));
                case StickerEffect.ShopFreeReprint:
                    return Localization.Get("sticker.shop_free_reprint");
                case StickerEffect.CreditGain:
                    return Localization.Get("sticker.credit_gain", t.creditGainPercent.ToString(inv));
                case StickerEffect.DiceReroll:
                    return Localization.Get("sticker.dice_reroll");
                case StickerEffect.ShopDiscount:
                    return Localization.Get("sticker.shop_discount",
                        (pricing ?? new ShopPricing()).discountPercentPerSticker.ToString(inv));
                default:
                    return Localization.Get("sticker.all_flat", t.allFlatBonus.ToString(inv));
            }
        }
    }
}
