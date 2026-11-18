using GameLogic.Enum;

namespace DieDiceDie.Score
{
    public interface ICategoryScoreModifier
    {
        int Order { get; }

        bool AppliesTo(YachtPointEnum category, in ScoreContext context);

        void Apply(YachtPointEnum category, ref ScoreEvaluation evaluation);
    }
}
