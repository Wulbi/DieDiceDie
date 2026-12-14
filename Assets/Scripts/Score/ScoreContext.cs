using System.Collections.Generic;
using GameLogic.Enum;

namespace DieDiceDie.Score
{
    public readonly struct ScoreContext
    {
        public YachtPointEnum Category { get; }
        public IReadOnlyList<int> Dice { get; }

        /// <summary>Rerolls left at the moment the score is recorded.</summary>
        public int RerollsRemaining { get; }

        /// <summary>True when this slot is the only unrecorded slot of the duel.</summary>
        public bool IsLastEmptySlot { get; }

        /// <summary>The scorecard's categories, one per slot; null when the caller does not know them.</summary>
        public IReadOnlyList<YachtPointEnum> Scorecard { get; }

        public ScoreContext(YachtPointEnum category, IReadOnlyList<int> dice)
            : this(category, dice, 0, false, null)
        {
        }

        public ScoreContext(YachtPointEnum category, IReadOnlyList<int> dice, int rerollsRemaining,
            bool isLastEmptySlot, IReadOnlyList<YachtPointEnum> scorecard)
        {
            Category = category;
            Dice = dice;
            RerollsRemaining = rerollsRemaining;
            IsLastEmptySlot = isLastEmptySlot;
            Scorecard = scorecard;
        }
    }
}
