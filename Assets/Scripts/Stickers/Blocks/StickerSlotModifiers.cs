using System;
using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    /// <summary>Turns the slot rewards of the applied stickers into score modifiers (flat first, then one multiplier).</summary>
    public static class StickerSlotModifiers
    {
        public static List<ICategoryScoreModifier> Build(IReadOnlyList<StickerSpec> specs)
        {
            var flats = new List<StickerSpec>();
            var mults = new List<StickerSpec>();
            if (specs != null)
            {
                foreach (StickerSpec spec in specs)
                {
                    if (spec?.Reward == null)
                        continue;
                    if (spec.Reward.Kind == RewardKind.SlotFlat)
                        flats.Add(spec);
                    else if (spec.Reward.Kind == RewardKind.SlotMult)
                        mults.Add(spec);
                }
            }

            var result = new List<ICategoryScoreModifier>();
            if (flats.Count > 0)
                result.Add(new FlatModifier(flats));
            if (mults.Count > 0)
                result.Add(new MultModifier(mults));
            return result;
        }

        sealed class FlatModifier : ICategoryScoreModifier
        {
            readonly List<StickerSpec> _specs;

            public FlatModifier(List<StickerSpec> specs) => _specs = specs;

            public int Order => 0;

            public bool AppliesTo(YachtPointEnum category, in ScoreContext context) => true;

            public void Apply(in ScoreContext context, ref ScoreEvaluation evaluation)
            {
                if (!evaluation.IsValid || evaluation.BaseScore <= 0)
                    return;
                int sum = 0;
                foreach (StickerSpec spec in _specs)
                    if (spec.Matches(in context))
                        sum += spec.Reward.Flat;
                evaluation.CategoryScore += sum;
            }
        }

        sealed class MultModifier : ICategoryScoreModifier
        {
            readonly List<StickerSpec> _specs;

            public MultModifier(List<StickerSpec> specs) => _specs = specs;

            public int Order => 100;

            public bool AppliesTo(YachtPointEnum category, in ScoreContext context) => true;

            public void Apply(in ScoreContext context, ref ScoreEvaluation evaluation)
            {
                if (!evaluation.IsValid || evaluation.BaseScore <= 0)
                    return;
                double product = 1.0;
                bool matched = false;
                foreach (StickerSpec spec in _specs)
                {
                    if (!spec.Matches(in context))
                        continue;
                    product *= spec.Reward.FactorFor(context.Category);
                    matched = true;
                }

                if (!matched || product == 1.0)
                    return;
                evaluation.CategoryScore =
                    (int)Math.Round(evaluation.CategoryScore * product, MidpointRounding.AwayFromZero);
            }
        }
    }
}
