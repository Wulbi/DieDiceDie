using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    /// <summary>What the applied stickers add up to. <see cref="StickerBoard"/> rebuilds it on every change.</summary>
    public sealed class StickerTotals
    {
        public static readonly StickerTotals None = new StickerTotals(null);

        readonly List<StickerSpec> _specs = new();
        readonly List<ICategoryScoreModifier> _modifiers;
        readonly List<StickerSpec> _totalMults = new();
        readonly StickerRunStats _run = new();

        StickerTotals(IEnumerable<StickerSpec> specs)
        {
            if (specs != null)
            {
                foreach (StickerSpec spec in specs)
                {
                    if (spec?.Reward == null)
                        continue;
                    _specs.Add(spec);
                    spec.Reward.AddRunStats(_run);
                    if (spec.Reward.Kind == RewardKind.TotalMult)
                        _totalMults.Add(spec);
                    if (spec.UsesSituation)
                        UsesSituation = true;
                }
            }

            _modifiers = StickerSlotModifiers.Build(_specs);
        }

        /// <summary>Rerolls per turn on top of the starting amount.</summary>
        public int ExtraRerolls => _run.ExtraRerolls;

        /// <summary>Extra credits for a duel win, in percent.</summary>
        public int CreditGainPercent => _run.CreditGainPercent;

        /// <summary>Each free-reprint sticker gives one free use per shop machine per visit.</summary>
        public int ExtraFreeReprints => _run.ExtraFreeReprints;

        /// <summary>Each discount sticker lowers shop prices by <c>ShopPricing.discountPercentPerSticker</c>.</summary>
        public int ShopDiscounts => _run.ShopDiscounts;

        /// <summary>True when a slot score depends on rerolls left or on the last empty slot.</summary>
        public bool UsesSituation { get; private set; }

        /// <summary>Applied stickers are looked up in the database; unknown keys are skipped.</summary>
        public static StickerTotals Of(IEnumerable<StickerId> applied)
        {
            var specs = new List<StickerSpec>();
            if (applied != null)
                foreach (StickerId id in applied)
                    specs.Add(id.Spec);
            return new StickerTotals(specs);
        }

        public static StickerTotals Of(IEnumerable<StickerSpec> specs) => new StickerTotals(specs);

        /// <summary>The product of the total multipliers whose conditions hold for <paramref name="scorecard"/>.</summary>
        public double TotalMultiplierFor(IReadOnlyList<YachtPointEnum> scorecard)
        {
            if (_totalMults.Count == 0)
                return 1.0;
            var context = new ScoreContext(YachtPointEnum.NONE, null, 0, false, scorecard);
            double product = 1.0;
            foreach (StickerSpec spec in _totalMults)
                if (spec.Matches(in context))
                    product *= spec.Reward.FactorFor(YachtPointEnum.NONE);
            return product;
        }

        /// <summary>The slot modifiers: flat rewards first, then one multiplier.</summary>
        public void CopyModifiersTo(List<ICategoryScoreModifier> target) => target.AddRange(_modifiers);
    }
}
