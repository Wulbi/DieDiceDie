using System;
using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Decision
{
    /// <summary>Score a category would earn for the given dice; 0 when the entry is not valid.</summary>
    public delegate int ScoreFunction(YachtPointEnum category, IReadOnlyList<int> dice);

    /// <summary>The moment a score is recorded: rerolls still left and whether the slot is the last open one.</summary>
    public readonly struct ScoreSituation : IEquatable<ScoreSituation>
    {
        /// <summary>No rerolls left, not the last slot: what <see cref="ScoreContext"/>'s two-argument constructor gives.</summary>
        public static readonly ScoreSituation None = new ScoreSituation(0, false);

        public ScoreSituation(int rerollsLeft, bool lastOpenSlot)
        {
            RerollsLeft = rerollsLeft;
            LastOpenSlot = lastOpenSlot;
        }

        public int RerollsLeft { get; }
        public bool LastOpenSlot { get; }

        public bool Equals(ScoreSituation other) => RerollsLeft == other.RerollsLeft && LastOpenSlot == other.LastOpenSlot;
        public override bool Equals(object obj) => obj is ScoreSituation other && Equals(other);
        public override int GetHashCode() => RerollsLeft * 2 + (LastOpenSlot ? 1 : 0);
    }

    /// <summary>Score a category would earn for the given dice when recorded in the given situation; 0 when not valid.</summary>
    public delegate int SituationalScoreFunction(YachtPointEnum category, IReadOnlyList<int> dice, ScoreSituation situation);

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

        /// <summary>
        /// Scores with the situation and the scorecard's categories (copied now: build a new function, and a new
        /// engine, when the scorecard changes).
        /// </summary>
        public static SituationalScoreFunction Situational(YachtScoreEvaluator evaluator, IReadOnlyList<YachtPointEnum> scorecard)
        {
            if (evaluator == null)
                throw new ArgumentNullException(nameof(evaluator));

            IReadOnlyList<YachtPointEnum> card = scorecard == null ? null : new List<YachtPointEnum>(scorecard).AsReadOnly();
            return (category, dice, situation) =>
            {
                ScoreResult result = evaluator.Evaluate(new ScoreContext(category, dice, situation.RerollsLeft,
                    situation.LastOpenSlot, card));
                return result.IsValid ? result.CategoryScore : 0;
            };
        }
    }
}
