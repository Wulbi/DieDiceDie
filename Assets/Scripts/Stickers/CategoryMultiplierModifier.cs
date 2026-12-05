using System;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    public sealed class CategoryMultiplierModifier : ICategoryScoreModifier
    {
        readonly YachtPointEnum _category;
        readonly double _factor;
        readonly int _order;

        public CategoryMultiplierModifier(YachtPointEnum category, double factor, int order = 100)
        {
            _category = category;
            _factor = factor;
            _order = order;
        }

        public int Order => _order;

        public bool AppliesTo(YachtPointEnum category, in ScoreContext context) => category == _category;

        public void Apply(YachtPointEnum category, ref ScoreEvaluation evaluation)
        {
            if (!evaluation.IsValid || evaluation.BaseScore <= 0)
                return;

            evaluation.CategoryScore = (int)Math.Round(evaluation.CategoryScore * _factor, MidpointRounding.AwayFromZero);
        }
    }
}
