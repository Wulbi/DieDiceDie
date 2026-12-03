using System;
using System.Collections.Generic;
using DieDiceDie.Rolls;
using GameLogic.Enum;

namespace DieDiceDie.Score
{
    public static class GameMasterTurnPlanner
    {
        /// <summary>
        /// Plans Null's turn. Every logical roll (first roll and each reroll) is decided by
        /// <paramref name="resolver"/> and appended to <paramref name="rolls"/> in order.
        /// </summary>
        /// <param name="state">
        /// Roll context passed to the resolver. Its <see cref="RollState.RerollsRemaining"/> is ignored:
        /// for the k-th logical roll (k = 0 for the first roll) it is replaced with (R+1)-k, where
        /// R = <paramref name="rerollLimit"/>, i.e. rolls left this turn including the current one.
        /// </param>
        public static int[] PlanFaces(IReadOnlyList<int[]> diceFaceValues, IReadOnlyList<YachtPointEnum> categories,
            ScorecardState scorecard, int targetScore, int rerollLimit, RollResolver resolver, RollState state,
            Random random, List<RollResolution> rolls, out int rerollsUsed)
        {
            int count = diceFaceValues.Count;
            var faces = new int[count];
            var values = new int[count];
            var all = new List<int>(count);
            for (int i = 0; i < count; i++)
                all.Add(i);
            // RerollsRemaining = rolls left this turn including this one (same scale as the player).
            Resolve(diceFaceValues, all, resolver, state, rerollLimit + 1, random, rolls, faces, values);

            rerollsUsed = 0;
            double targetAfterTurn = (double)targetScore * (scorecard.RecordedCount + 1) / scorecard.SlotCount;
            while (rerollsUsed < rerollLimit)
            {
                int slot = ChooseSlot(categories, scorecard, values, out int score);
                if (slot < 0 || scorecard.Total + (double)score >= targetAfterTurn)
                    break;

                int keepValue = categories[slot] switch
                {
                    YachtPointEnum.ONES => 1,
                    YachtPointEnum.TWOS => 2,
                    YachtPointEnum.THREES => 3,
                    YachtPointEnum.FOURS => 4,
                    YachtPointEnum.FIVES => 5,
                    YachtPointEnum.SIXES => 6,
                    _ => 0
                };
                if (keepValue == 0)
                    break;

                var rolling = new List<int>(count);
                for (int i = 0; i < count; i++)
                {
                    if (values[i] != keepValue)
                        rolling.Add(i);
                }

                if (rolling.Count == 0)
                    break;
                Resolve(diceFaceValues, rolling, resolver, state, rerollLimit - rerollsUsed, random, rolls,
                    faces, values);
                rerollsUsed++;
            }

            return faces;
        }

        static void Resolve(IReadOnlyList<int[]> diceFaceValues, List<int> rolling, RollResolver resolver,
            RollState state, int rerollsRemaining, Random random, List<RollResolution> rolls, int[] faces, int[] values)
        {
            var rollingFaceValues = new List<int[]>(rolling.Count);
            foreach (int i in rolling)
                rollingFaceValues.Add(diceFaceValues[i]);

            var fixedValues = new List<int>(diceFaceValues.Count - rolling.Count);
            for (int i = 0, r = 0; i < diceFaceValues.Count; i++)
            {
                if (r < rolling.Count && rolling[r] == i)
                    r++;
                else
                    fixedValues.Add(values[i]);
            }

            var request = new RollRequest(RollActor.Opponent, rollingFaceValues, fixedValues,
                new RollState(state.Duel, state.Turn, rerollsRemaining, state.PlayerTotal, state.OpponentTotal));
            RollResolution resolution = resolver.Resolve(request, random);
            rolls?.Add(resolution);

            for (int r = 0; r < rolling.Count; r++)
            {
                int i = rolling[r];
                faces[i] = resolution.FaceIndices[r];
                values[i] = diceFaceValues[i][faces[i]];
            }
        }

        public static int ChooseSlot(IReadOnlyList<YachtPointEnum> categories, ScorecardState scorecard,
            IReadOnlyList<int> values, out int score)
        {
            int bestSlot = -1;
            score = -1;
            for (int i = 0; i < scorecard.SlotCount; i++)
            {
                if (scorecard.GetScore(i).HasValue)
                    continue;
                if (YachtScoreRules.TryCalculate(categories[i], values, out int candidate) && candidate > score)
                {
                    bestSlot = i;
                    score = candidate;
                }
            }
            return bestSlot;
        }
    }
}
