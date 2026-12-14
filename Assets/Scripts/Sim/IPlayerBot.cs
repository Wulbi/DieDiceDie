using System.Collections.Generic;
using DieDiceDie.Decision;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Sim
{
    /// <summary>The simulated player's decisions within one turn.</summary>
    public interface IPlayerBot
    {
        /// <summary>
        /// Which dice to hold before the next reroll (keep[i] true = die i stays). Holding every die stops
        /// the turn; otherwise at most <see cref="DieDiceDie.Dice.HoldRules.MaxHeldDice"/> dice may be held
        /// (<see cref="DuelSimulator"/> refuses more). Only asked while <paramref name="rerollsLeft"/> &gt; 0.
        /// </summary>
        bool[] ChooseKeep(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, int rerollsLeft,
            IReadOnlyList<YachtPointEnum> open, ExpectedValueEngine engine);

        /// <summary>
        /// An unrecorded slot index of <paramref name="sheet"/> to record the final dice in, with
        /// <paramref name="rerollsLeft"/> rerolls still unspent (stickers may pay for them).
        /// </summary>
        int ChooseSlot(IReadOnlyList<YachtPointEnum> cats, ScorecardState sheet, IReadOnlyList<int> values,
            int rerollsLeft, ExpectedValueEngine engine);
    }
}
