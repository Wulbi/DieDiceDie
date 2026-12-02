using System;
using System.Collections.Generic;
using DieDiceDie.Dice;
using GameLogic.Enum;

namespace DieDiceDie.Score
{
    internal static class GameMasterTurnPlanner
    {
        public static int[] PlanFaces(IReadOnlyList<Die> dice, IReadOnlyList<YachtPointEnum> categories,
            ScorecardState scorecard, int targetScore, int rerollLimit, Random random, out int rerollsUsed)
        {
            var faces = new int[dice.Count];
            var values = new int[dice.Count];
            for (int i = 0; i < dice.Count; i++)
                DrawFace(dice, random, i, faces, values);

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

                bool rolled = false;
                for (int i = 0; i < dice.Count; i++)
                {
                    if (values[i] == keepValue)
                        continue;
                    DrawFace(dice, random, i, faces, values);
                    rolled = true;
                }

                if (!rolled)
                    break;
                rerollsUsed++;
            }

            return faces;
        }

        static void DrawFace(IReadOnlyList<Die> dice, Random random, int index, int[] faces, int[] values)
        {
            Die die = dice[index];
            int face = random.Next(die.FaceCount);
            faces[index] = face;
            values[index] = die.GetFaceValue(face);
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
