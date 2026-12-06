using GameLogic.Enum;

namespace DieDiceDie.Score
{
    public sealed class FlatCategoryBonusModifier : ICategoryScoreModifier
    {
        readonly YachtPointEnum _category;
        readonly int _bonus;
        readonly int _order;

        public FlatCategoryBonusModifier(YachtPointEnum category, int bonus, int order = 0)
        {
            _category = category;
            _bonus = bonus;
            _order = order;
        }

        public int Order => _order;

        public bool AppliesTo(YachtPointEnum category, in ScoreContext context)
        {
            return category == _category;
        }

        public void Apply(YachtPointEnum category, ref ScoreEvaluation evaluation)
        {
            if (!evaluation.IsValid || evaluation.BaseScore <= 0)
                return;

            evaluation.CategoryScore += _bonus;
        }
    }
}
