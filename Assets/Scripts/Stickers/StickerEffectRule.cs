using System;
using System.Collections.Generic;
using System.Globalization;
using DieDiceDie.Score;
using DieDiceDie.Shop.Offers;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    /// <summary>
    /// Everything one <see cref="StickerEffect"/> does: its log key, its description and what one applied sticker
    /// adds to the run. A new effect is a new enum value, a subclass here and a line in <see cref="StickerRules"/>.
    /// </summary>
    public abstract class StickerEffectRule
    {
        public abstract StickerEffect Effect { get; }

        /// <summary>True when the sticker belongs to one scorecard row (one sticker per category).</summary>
        public virtual bool PerCategory => false;

        /// <summary>Stable id used in logs and CSV files; do not change for existing effects.</summary>
        public abstract string Key(YachtPointEnum category);

        /// <summary>Localization key of the description shared by every sticker with this effect.</summary>
        public abstract string DescriptionKey { get; }

        /// <summary>Format arguments of the description.</summary>
        public virtual object[] DescriptionArgs(StickerId id, StickerTuning t) => Array.Empty<object>();

        /// <summary>Format arguments with the live shop pricing (null = default pricing); only shop effects read it.</summary>
        public virtual object[] DescriptionArgs(StickerId id, StickerTuning t, ShopPricing pricing) =>
            DescriptionArgs(id, t);

        /// <summary>Adds what one applied sticker does to <paramref name="totals"/>.</summary>
        public abstract void Contribute(StickerId id, StickerTuning t, StickerTotals totals);

        protected static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The effect rules, in catalog order.</summary>
    public static class StickerRules
    {
        static readonly StickerEffectRule[] Rules =
        {
            new CategoryFlatRule(),
            new CategoryMultRule(),
            new ShopFreeReprintRule(),
            new CreditGainRule(),
            new DiceRerollRule(),
            new AllFlatRule(),
            new ShopDiscountRule(),
        };

        public static IReadOnlyList<StickerEffectRule> All => Rules;

        public static StickerEffectRule For(StickerEffect effect)
        {
            foreach (StickerEffectRule rule in Rules)
                if (rule.Effect == effect)
                    return rule;
            throw new ArgumentOutOfRangeException(nameof(effect), effect, "No sticker rule for this effect.");
        }
    }

    /// <summary>What the applied stickers add up to. <see cref="StickerBoard"/> rebuilds it on every change.</summary>
    public sealed class StickerTotals
    {
        public static readonly StickerTotals None = new StickerTotals();

        readonly List<ICategoryScoreModifier> _modifiers = new();
        readonly Dictionary<YachtPointEnum, double> _multipliers = new();

        /// <summary>Rerolls per turn on top of the starting amount.</summary>
        public int ExtraRerolls { get; private set; }

        /// <summary>Extra credits for a duel win, in percent.</summary>
        public int CreditGainPercent { get; private set; }

        /// <summary>
        /// ShopFreeReprint stickers: each gives one free use per shop machine per visit (<see cref="ShopVisitLedger"/>).
        /// </summary>
        public int ExtraFreeReprints { get; private set; }

        /// <summary>ShopDiscount stickers: each lowers shop prices by <see cref="ShopPricing.discountPercentPerSticker"/>.</summary>
        public int ShopDiscounts { get; private set; }

        /// <summary>What <paramref name="applied"/> add up to with <paramref name="tuning"/> (null = default tuning).</summary>
        public static StickerTotals Of(IEnumerable<StickerId> applied, StickerTuning tuning)
        {
            tuning ??= new StickerTuning();
            var totals = new StickerTotals();
            if (applied != null)
                foreach (StickerId id in applied)
                    id.Rule.Contribute(id, tuning, totals);
            return totals;
        }

        internal void AddRerolls(int count) => ExtraRerolls += count;
        internal void AddCreditGainPercent(int percent) => CreditGainPercent += percent;
        internal void AddFreeReprints(int count) => ExtraFreeReprints += count;
        internal void AddShopDiscounts(int count) => ShopDiscounts += count;
        internal void AddModifier(ICategoryScoreModifier modifier) => _modifiers.Add(modifier);

        /// <summary>Multipliers of one category combine into a single factor, so the score is rounded once.</summary>
        internal void Multiply(YachtPointEnum category, double factor)
        {
            _multipliers[category] = _multipliers.TryGetValue(category, out double current) ? current * factor : factor;
        }

        /// <summary>Flat modifiers in the order they were added, then one multiplier per category.</summary>
        internal void CopyModifiersTo(List<ICategoryScoreModifier> target)
        {
            target.AddRange(_modifiers);
            foreach (KeyValuePair<YachtPointEnum, double> pair in _multipliers)
                target.Add(new CategoryMultiplierModifier(pair.Key, pair.Value, 100));
        }
    }

    sealed class CategoryFlatRule : StickerEffectRule
    {
        public override StickerEffect Effect => StickerEffect.CategoryFlat;
        public override bool PerCategory => true;
        public override string Key(YachtPointEnum category) => category + ".flat";
        public override string DescriptionKey => "sticker.category_flat";

        public override object[] DescriptionArgs(StickerId id, StickerTuning t) =>
            new object[] { YachtScoreRules.GetDisplayName(id.Category), Number(t.categoryFlatBonus) };

        public override void Contribute(StickerId id, StickerTuning t, StickerTotals totals) =>
            totals.AddModifier(new FlatCategoryBonusModifier(id.Category, t.categoryFlatBonus, 0));
    }

    sealed class CategoryMultRule : StickerEffectRule
    {
        public override StickerEffect Effect => StickerEffect.CategoryMult;
        public override bool PerCategory => true;
        public override string Key(YachtPointEnum category) => category + ".mult";
        public override string DescriptionKey => "sticker.category_mult";

        public override object[] DescriptionArgs(StickerId id, StickerTuning t) => new object[]
        {
            YachtScoreRules.GetDisplayName(id.Category),
            t.MultiplierFor(id.Category).ToString("0.##", CultureInfo.InvariantCulture)
        };

        public override void Contribute(StickerId id, StickerTuning t, StickerTotals totals) =>
            totals.Multiply(id.Category, t.MultiplierFor(id.Category));
    }

    sealed class ShopFreeReprintRule : StickerEffectRule
    {
        public override StickerEffect Effect => StickerEffect.ShopFreeReprint;
        public override string Key(YachtPointEnum category) => "common.free_reprint";
        public override string DescriptionKey => "sticker.shop_free_reprint";
        public override void Contribute(StickerId id, StickerTuning t, StickerTotals totals) => totals.AddFreeReprints(1);
    }

    sealed class CreditGainRule : StickerEffectRule
    {
        public override StickerEffect Effect => StickerEffect.CreditGain;
        public override string Key(YachtPointEnum category) => "common.credit_gain";
        public override string DescriptionKey => "sticker.credit_gain";

        public override object[] DescriptionArgs(StickerId id, StickerTuning t) =>
            new object[] { Number(t.creditGainPercent) };

        public override void Contribute(StickerId id, StickerTuning t, StickerTotals totals) =>
            totals.AddCreditGainPercent(t.creditGainPercent);
    }

    sealed class DiceRerollRule : StickerEffectRule
    {
        public override StickerEffect Effect => StickerEffect.DiceReroll;
        public override string Key(YachtPointEnum category) => "common.dice_reroll";
        public override string DescriptionKey => "sticker.dice_reroll";
        public override void Contribute(StickerId id, StickerTuning t, StickerTotals totals) => totals.AddRerolls(1);
    }

    sealed class AllFlatRule : StickerEffectRule
    {
        public override StickerEffect Effect => StickerEffect.AllFlat;
        public override string Key(YachtPointEnum category) => "common.all_flat";
        public override string DescriptionKey => "sticker.all_flat";

        public override object[] DescriptionArgs(StickerId id, StickerTuning t) =>
            new object[] { Number(t.allFlatBonus) };

        public override void Contribute(StickerId id, StickerTuning t, StickerTotals totals) =>
            totals.AddModifier(new AllFlatBonusModifier(t.allFlatBonus, 0));
    }

    sealed class ShopDiscountRule : StickerEffectRule
    {
        public override StickerEffect Effect => StickerEffect.ShopDiscount;
        public override string Key(YachtPointEnum category) => "common.shop_discount";
        public override string DescriptionKey => "sticker.shop_discount";

        public override object[] DescriptionArgs(StickerId id, StickerTuning t) => DescriptionArgs(id, t, null);

        public override object[] DescriptionArgs(StickerId id, StickerTuning t, ShopPricing pricing) =>
            new object[] { Number((pricing ?? new ShopPricing()).discountPercentPerSticker) };

        public override void Contribute(StickerId id, StickerTuning t, StickerTotals totals) => totals.AddShopDiscounts(1);
    }
}
