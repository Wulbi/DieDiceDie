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

                bool[] keep = ChooseKeep(categories[slot], values);
                var rolling = new List<int>(count);
                for (int i = 0; i < count; i++)
                {
                    if (!keep[i])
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

        /// <summary>Which dice Null keeps when rerolling toward <paramref name="category"/>.</summary>
        public static bool[] ChooseKeep(YachtPointEnum category, IReadOnlyList<int> values)
        {
            var keep = new bool[values.Count];
            // A pattern category the hand already makes cannot improve: keep everything.
            if (category is YachtPointEnum.FULLHOUSE or YachtPointEnum.SSTRAIGHT
                    or YachtPointEnum.LSTRAIGHT or YachtPointEnum.YACHT
                && YachtScoreRules.TryCalculate(category, values, out int made) && made > 0)
            {
                Array.Fill(keep, true);
                return keep;
            }

            switch (category)
            {
                case YachtPointEnum.ONES:
                case YachtPointEnum.TWOS:
                case YachtPointEnum.THREES:
                case YachtPointEnum.FOURS:
                case YachtPointEnum.FIVES:
                case YachtPointEnum.SIXES:
                    int face = category - YachtPointEnum.ONES + 1;
                    for (int i = 0; i < values.Count; i++)
                        keep[i] = values[i] == face;
                    break;
                case YachtPointEnum.CHOICE:
                    for (int i = 0; i < values.Count; i++)
                        keep[i] = values[i] >= 4;
                    break;
                case YachtPointEnum.FOURKIND:
                case YachtPointEnum.YACHT:
                {
                    List<int> ranked = RankFacesByCount(values);
                    for (int i = 0; i < values.Count; i++)
                        keep[i] = ranked.Count > 0 && values[i] == ranked[0];
                    break;
                }
                case YachtPointEnum.FULLHOUSE:
                {
                    List<int> ranked = RankFacesByCount(values);
                    KeepUpTo(values, keep, ranked.Count > 0 ? ranked[0] : 0, 3);
                    KeepUpTo(values, keep, ranked.Count > 1 ? ranked[1] : 0, 2);
                    break;
                }
                case YachtPointEnum.SSTRAIGHT:
                    KeepStraight(values, keep, 4);
                    break;
                case YachtPointEnum.LSTRAIGHT:
                    KeepStraight(values, keep, 5);
                    break;
            }

            return keep;
        }

        /// <summary>Distinct faces ordered by count (desc), then face value (desc).</summary>
        static List<int> RankFacesByCount(IReadOnlyList<int> values)
        {
            var counts = new Dictionary<int, int>();
            foreach (int v in values)
                counts[v] = counts.TryGetValue(v, out int c) ? c + 1 : 1;
            var faces = new List<int>(counts.Keys);
            faces.Sort((a, b) => counts[a] != counts[b] ? counts[b].CompareTo(counts[a]) : b.CompareTo(a));
            return faces;
        }

        static void KeepUpTo(IReadOnlyList<int> values, bool[] keep, int face, int max)
        {
            for (int i = 0; i < values.Count && max > 0; i++)
            {
                if (!keep[i] && values[i] == face)
                {
                    keep[i] = true;
                    max--;
                }
            }
        }

        /// <summary>
        /// Picks the run window (e.g. 1-4, 2-5, 3-6 for length 4) that already holds the most distinct
        /// faces, preferring the higher window on ties, and keeps one die per face in it.
        /// </summary>
        static void KeepStraight(IReadOnlyList<int> values, bool[] keep, int length)
        {
            int bestStart = 1, bestHits = -1;
            for (int start = 1; start <= 7 - length; start++)
            {
                int hits = 0;
                for (int face = start; face < start + length; face++)
                {
                    for (int i = 0; i < values.Count; i++)
                    {
                        if (values[i] != face)
                            continue;
                        hits++;
                        break;
                    }
                }

                if (hits >= bestHits)
                {
                    bestHits = hits;
                    bestStart = start;
                }
            }

            for (int face = bestStart; face < bestStart + length; face++)
                KeepUpTo(values, keep, face, 1);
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
