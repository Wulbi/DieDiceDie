using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Decision
{
    /// <summary>Score a category would earn for the given dice; 0 when the entry is not valid.</summary>
    public delegate int ScoreFunction(YachtPointEnum category, IReadOnlyList<int> dice);

    public static class ScoreFunctions
    {
        public static ScoreFunction From(YachtScoreEvaluator evaluator)
        {
            return (category, dice) =>
            {
                ScoreResult result = evaluator.Evaluate(new ScoreContext(category, dice));
                return result.IsValid ? result.CategoryScore : 0;
            };
        }

        public static ScoreFunction Plain()
        {
            return From(new YachtScoreEvaluator(null));
        }
    }
}
