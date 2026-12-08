using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    public static class StickerModifiers
    {
        public static List<ICategoryScoreModifier> Build(IReadOnlyList<StickerId> applied, StickerTuning tuning)
        {
            tuning ??= new StickerTuning();
            var modifiers = new List<ICategoryScoreModifier>();
            var multipliers = new Dictionary<YachtPointEnum, double>();

            foreach (StickerId id in applied)
            {
                switch (id.Effect)
                {
                    case StickerEffect.CategoryFlat:
                        modifiers.Add(new FlatCategoryBonusModifier(id.Category, tuning.categoryFlatBonus, 0));
                        break;
                    case StickerEffect.AllFlat:
                        modifiers.Add(new AllFlatBonusModifier(tuning.allFlatBonus, 0));
                        break;
                    case StickerEffect.CategoryMult:
                        multipliers.TryGetValue(id.Category, out double current);
                        multipliers[id.Category] = (current == 0 ? 1.0 : current) * tuning.MultiplierFor(id.Category);
                        break;
                }
            }

            foreach (KeyValuePair<YachtPointEnum, double> pair in multipliers)
                modifiers.Add(new CategoryMultiplierModifier(pair.Key, pair.Value, 100));

            return modifiers;
        }
    }
}
