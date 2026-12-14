using GameLogic.Enum;

namespace DieDiceDie.Score
{
    public interface ICategoryScoreModifier
    {
        int Order { get; }

        bool AppliesTo(YachtPointEnum category, in ScoreContext context);

        void Apply(in ScoreContext context, ref ScoreEvaluation evaluation);
    }
}
