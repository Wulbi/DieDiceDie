using System.Globalization;
using DieDiceDie.Shop.Offers;

namespace DieDiceDie.Stickers
{
    public static class StickerText
    {
        /// <summary>Localization key of the description shared by every sticker with this effect.</summary>
        public static string DescriptionKey(StickerEffect effect)
        {
            switch (effect)
            {
                case StickerEffect.CategoryFlat: return "sticker.category_flat";
                case StickerEffect.CategoryMult: return "sticker.category_mult";
                case StickerEffect.ShopFreeReprint: return "sticker.shop_free_reprint";
                case StickerEffect.CreditGain: return "sticker.credit_gain";
                case StickerEffect.DiceReroll: return "sticker.dice_reroll";
                case StickerEffect.ShopDiscount: return "sticker.shop_discount";
                default: return "sticker.all_flat";
            }
        }

        /// <param name="pricing">The live shop pricing (the discount sticker's percentage); null = default pricing.</param>
        public static string Describe(StickerId id, StickerTuning t, ShopPricing pricing = null)
        {
            var inv = CultureInfo.InvariantCulture;
            string key = DescriptionKey(id.Effect);
            switch (id.Effect)
            {
                case StickerEffect.CategoryFlat:
                    return Localization.Get(key, YachtScoreRules.GetDisplayName(id.Category),
                        t.categoryFlatBonus.ToString(inv));
                case StickerEffect.CategoryMult:
                    return Localization.Get(key, YachtScoreRules.GetDisplayName(id.Category),
                        t.MultiplierFor(id.Category).ToString("0.##", inv));
                case StickerEffect.CreditGain:
                    return Localization.Get(key, t.creditGainPercent.ToString(inv));
                case StickerEffect.AllFlat:
                    return Localization.Get(key, t.allFlatBonus.ToString(inv));
                case StickerEffect.ShopDiscount:
                    return Localization.Get(key, (pricing ?? new ShopPricing()).discountPercentPerSticker.ToString(inv));
                default:
                    return Localization.Get(key);
            }
        }

        /// <summary>
        /// The sticker's display name from its <see cref="StickerDefinition"/>; {0} is the category's name.
        /// Empty when the sticker has no definition.
        /// </summary>
        public static string Name(StickerId id)
        {
            StickerDatabase database = StickerDatabase.Load();
            StickerDefinition definition = database != null ? database.Find(id) : null;
            if (definition == null || string.IsNullOrEmpty(definition.NameKey))
                return string.Empty;
            return id.IsCommon
                ? Localization.Get(definition.NameKey)
                : Localization.Get(definition.NameKey, YachtScoreRules.GetDisplayName(id.Category));
        }
    }
}
