using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    public sealed class AllFlatBonusModifier : ICategoryScoreModifier
    {
        readonly int _bonus;
        readonly int _order;

        public AllFlatBonusModifier(int bonus, int order = 0)
        {
            _bonus = bonus;
            _order = order;
        }

        public int Order => _order;

        public bool AppliesTo(YachtPointEnum category, in ScoreContext context) => true;

        public void Apply(YachtPointEnum category, ref ScoreEvaluation evaluation)
        {
            if (!evaluation.IsValid || evaluation.BaseScore <= 0)
                return;

            evaluation.CategoryScore += _bonus;
        }
    }
}
