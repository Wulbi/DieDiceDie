using DieDiceDie.Shop.Offers;

namespace DieDiceDie.Stickers
{
    public static class StickerText
    {
        /// <summary>Localization key of the description shared by every sticker with this effect.</summary>
        public static string DescriptionKey(StickerEffect effect) => StickerRules.For(effect).DescriptionKey;

        /// <param name="pricing">The live shop pricing (the discount sticker's percentage); null = default pricing.</param>
        public static string Describe(StickerId id, StickerTuning t, ShopPricing pricing = null)
        {
            StickerEffectRule rule = id.Rule;
            return Localization.Get(rule.DescriptionKey, rule.DescriptionArgs(id, t, pricing));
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
