using System.Collections.Generic;
using GameLogic.Enum;

namespace DieDiceDie.Score
{
    public readonly struct ScoreContext
    {
        public YachtPointEnum Category { get; }
        public IReadOnlyList<int> Dice { get; }

        public ScoreContext(YachtPointEnum category, IReadOnlyList<int> dice)
        {
            Category = category;
            Dice = dice;
        }
    }
}
