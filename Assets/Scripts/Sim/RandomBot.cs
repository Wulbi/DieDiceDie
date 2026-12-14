using System;
using System.Collections.Generic;
using DieDiceDie.Decision;
using DieDiceDie.Dice;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Sim
{
    /// <summary>
    /// Baseline bot: holds each die with probability 1/2 (past <see cref="HoldRules.MaxHeldDice"/> held dice it lets
    /// the lowest go, <see cref="HoldRules.Cap"/>) and records in a uniformly random open slot.
    /// </summary>
    public sealed class RandomBot : IPlayerBot
    {
        readonly Random _random;

        /// <param name="random">The bot's own stream; give a fresh one per duel for reproducible duels.</param>
        public RandomBot(Random random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public bool[] ChooseKeep(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, int rerollsLeft,
            IReadOnlyList<YachtPointEnum> open, ExpectedValueEngine engine)
        {
            var keep = new bool[values.Count];
            for (int i = 0; i < keep.Length; i++)
                keep[i] = _random.Next(2) == 0;
            HoldRules.Cap(keep, values);
            return keep;
        }

        public int ChooseSlot(IReadOnlyList<YachtPointEnum> cats, ScorecardState sheet, IReadOnlyList<int> values,
            int rerollsLeft, ExpectedValueEngine engine)
        {
            var open = new List<int>();
            for (int slot = 0; slot < sheet.SlotCount; slot++)
            {
                if (!sheet.GetScore(slot).HasValue)
                    open.Add(slot);
            }

            if (open.Count == 0)
                throw new InvalidOperationException("Every slot is already recorded.");
            return open[_random.Next(open.Count)];
        }
    }
}
