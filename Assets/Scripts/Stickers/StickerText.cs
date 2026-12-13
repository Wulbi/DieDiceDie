using DieDiceDie.Shop.Offers;
using GameLogic.Enum;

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
        /// <summary>
        /// The stamp on a score row, written in the order the score is worked out: everything the stickers add to the
        /// row (its own "+n" stickers and the ones that add to every row), then what the row's stickers multiply it
        /// by: "+16 / ×2.25", "+5" or "×2". Empty when nothing adds to or multiplies the row.
        /// </summary>
        public static string RowBadge(YachtPointEnum category, System.Collections.Generic.IReadOnlyList<StickerId> applied,
            StickerTuning tuning)
        {
            if (applied == null || tuning == null)
                return string.Empty;

            double multiplier = 1.0;
            int bonus = 0;
            foreach (StickerId id in applied)
            {
                if (id.Effect == StickerEffect.AllFlat)
                    bonus += tuning.allFlatBonus;
                else if (id.IsCommon || id.Category != category)
                    continue;
                else if (id.Effect == StickerEffect.CategoryMult)
                    multiplier *= tuning.MultiplierFor(category);
                else if (id.Effect == StickerEffect.CategoryFlat)
                    bonus += tuning.categoryFlatBonus;
            }

            var invariant = System.Globalization.CultureInfo.InvariantCulture;
            string sum = bonus != 0 ? "+" + bonus.ToString(invariant) : string.Empty;
            string times = multiplier != 1.0 ? "\u00D7" + multiplier.ToString("0.##", invariant) : string.Empty;
            return sum.Length > 0 && times.Length > 0 ? sum + " / " + times : sum + times;
        }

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
