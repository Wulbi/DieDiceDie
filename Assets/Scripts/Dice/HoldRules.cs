using System;
using System.Collections.Generic;

namespace DieDiceDie.Dice
{
    /// <summary>
    /// Holding (fixing) dice between rolls (user decision 2026-12-10): at most <see cref="MaxHeldDice"/> dice
    /// are held at once, however many dice the player owns. The game, the expected value engine, Null and the
    /// simulator's bots all go through this rule.
    /// </summary>
    public static class HoldRules
    {
        public const int MaxHeldDice = 5;

        /// <summary>True when one more die may be held next to <paramref name="heldCount"/> held dice.</summary>
        public static bool CanHoldAnother(int heldCount) => heldCount < MaxHeldDice;

        /// <summary>
        /// True when keeping <paramref name="keptCount"/> of <paramref name="diceCount"/> dice is a legal choice:
        /// at most <see cref="MaxHeldDice"/> held before a reroll, or every die (no reroll: the turn stops).
        /// </summary>
        public static bool IsAllowedKeep(int keptCount, int diceCount) =>
            keptCount <= MaxHeldDice || keptCount == diceCount;

        /// <summary>
        /// Makes a keep pattern legal: past <see cref="MaxHeldDice"/> held dice (and short of keeping every die,
        /// which stops the turn) the lowest-valued held dice are released, the later die first on ties.
        /// </summary>
        public static void Cap(bool[] keep, IReadOnlyList<int> values)
        {
            if (keep == null)
                throw new ArgumentNullException(nameof(keep));
            if (values == null)
                throw new ArgumentNullException(nameof(values));
            if (values.Count != keep.Length)
                throw new ArgumentException("Need one value per keep flag.", nameof(values));

            int kept = 0;
            foreach (bool k in keep)
            {
                if (k)
                    kept++;
            }

            for (; !IsAllowedKeep(kept, keep.Length); kept--)
            {
                int lowest = -1;
                for (int i = keep.Length - 1; i >= 0; i--)
                {
                    if (keep[i] && (lowest < 0 || values[i] < values[lowest]))
                        lowest = i;
                }

                keep[lowest] = false;
            }
        }
    }
}
