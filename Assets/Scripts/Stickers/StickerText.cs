using DieDiceDie.Shop.Offers;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    public static class StickerText
    {
        /// <param name="pricing">The live shop pricing (the discount sticker's percentage); null = default pricing.</param>
        public static string Describe(StickerId id, ShopPricing pricing = null)
        {
            StickerSpec spec = id.Spec;
            return spec == null || string.IsNullOrEmpty(spec.DescriptionKey)
                ? string.Empty
                : Localization.Get(spec.DescriptionKey, spec.DescriptionArgs(pricing));
        }

        /// <summary>
        /// The stamp on a score row, written in the order the score is worked out: everything the stickers add to the
        /// row (its own "+n" stickers and the ones that add to every row), then what the row's stickers multiply it
        /// by: "+16 / ×2.25", "+5" or "×2". Empty when nothing adds to or multiplies the row.
        /// </summary>
        public static string RowBadge(YachtPointEnum category, System.Collections.Generic.IReadOnlyList<StickerId> applied)
        {
            if (applied == null)
                return string.Empty;

            var specs = new System.Collections.Generic.List<StickerSpec>(applied.Count);
            foreach (StickerId id in applied)
                specs.Add(id.Spec);
            return RowBadge(category, specs);
        }

        /// <summary>The same stamp from specs; unknown stickers (null) are skipped.</summary>
        public static string RowBadge(YachtPointEnum category, System.Collections.Generic.IEnumerable<StickerSpec> applied)
        {
            if (applied == null)
                return string.Empty;

            double multiplier = 1.0;
            int bonus = 0;
            foreach (StickerSpec spec in applied)
            {
                if (spec?.Reward == null || !IsFixedToRow(spec, category))
                    continue;
                if (spec.Reward.Kind == RewardKind.SlotFlat)
                    bonus += spec.Reward.Flat;
                else if (spec.Reward.Kind == RewardKind.SlotMult)
                    multiplier *= spec.Reward.FactorFor(category);
            }

            var invariant = System.Globalization.CultureInfo.InvariantCulture;
            string sum = bonus != 0 ? "+" + bonus.ToString(invariant) : string.Empty;
            string times = multiplier != 1.0 ? "\u00D7" + multiplier.ToString("0.##", invariant) : string.Empty;
            return sum.Length > 0 && times.Length > 0 ? sum + " / " + times : sum + times;
        }

        /// <summary>
        /// True when the sticker always applies to the row: its only conditions pin the row.
        /// Stickers with dice or situation conditions do not apply every time, so the badge leaves them out.
        /// </summary>
        static bool IsFixedToRow(StickerSpec spec, YachtPointEnum category)
        {
            foreach (StickerCondition c in spec.Conditions)
            {
                if (!(c is CategoryIsCondition) || c.Category != category)
                    return false;
            }

            return true;
        }

        public static string Name(StickerId id)
        {
            StickerSpec spec = id.Spec;
            if (spec == null || string.IsNullOrEmpty(spec.NameKey))
                return string.Empty;
            return spec.IsCommon
                ? Localization.Get(spec.NameKey)
                : Localization.Get(spec.NameKey, YachtScoreRules.GetDisplayName(spec.Category));
        }
    }
}
