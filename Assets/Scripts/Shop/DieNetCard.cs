using System;
using System.Collections.Generic;
using DieDiceDie.Dice;
using UnityEngine;

namespace DieDiceDie.Shop
{
    /// <summary>
    /// The "주사위 전개도" card the face pencil writes on: lying on the shop table, one small block per player die
    /// ("1. D6") with a cell for each face showing that face's current number. Each cell is a pencil target
    /// (<see cref="FaceTarget"/>). Blocks go left to right, at most <see cref="BlocksPerLine"/> to a line.
    /// </summary>
    public class DieNetCard : PaperCells
    {
        public const int BlocksPerLine = 4;
        const int TargetBase = 1000;
        const int FacesPerDie = 100;

        // Parent units (the machine's frame).
        const float CellSize = 0.016f;
        const float CellPitch = 0.0175f;
        const float HeaderDepth = 0.011f;
        const float BlockGap = 0.012f;
        const float LineGap = 0.008f;
        const float CellFont = 3.2f;
        const float HeaderFont = 2.6f;

        /// <summary>Grid (columns × rows) for a die with <paramref name="faceCount"/> faces: at most 4 rows, no empty row.</summary>
        public static (int Columns, int Rows) GridFor(int faceCount)
        {
            if (faceCount <= 0)
                return (1, 1);
            int columns = faceCount switch
            {
                <= 4 => 2,
                <= 6 => 3,
                <= 8 => 4,
                <= 10 => 5,
                <= 12 => 4,
                _ => 5,
            };
            columns = Math.Max(columns, (faceCount + 3) / 4);
            return (columns, (faceCount + columns - 1) / columns);
        }

        public static int FaceTarget(int dieIndex, int faceIndex) => TargetBase + dieIndex * FacesPerDie + faceIndex;

        public static bool TryDecode(int target, out int dieIndex, out int faceIndex)
        {
            dieIndex = faceIndex = -1;
            if (target < TargetBase)
                return false;
            dieIndex = (target - TargetBase) / FacesPerDie;
            faceIndex = (target - TargetBase) % FacesPerDie;
            return true;
        }

        /// <summary>
        /// Lays out <paramref name="dice"/> starting at <paramref name="origin"/> (the middle of the first line's far
        /// edge). <paramref name="right"/> runs along a line of blocks, <paramref name="down"/> toward the player;
        /// <paramref name="flat"/> is the lying rotation of the text.
        /// </summary>
        public void Build(IReadOnlyList<Die> dice, Vector3 origin, Vector3 right, Vector3 down, Quaternion flat)
        {
            Clear();
            if (dice == null)
                return;

            float top = 0f;
            for (int first = 0; first < dice.Count; first += BlocksPerLine)
            {
                int last = Math.Min(dice.Count, first + BlocksPerLine);
                float lineWidth = 0f;
                float lineDepth = 0f;
                for (int i = first; i < last; i++)
                {
                    (int columns, int rows) = GridFor(dice[i] != null ? dice[i].FaceCount : 0);
                    lineWidth += columns * CellPitch + (i > first ? BlockGap : 0f);
                    lineDepth = Mathf.Max(lineDepth, HeaderDepth + rows * CellPitch);
                }

                float left = -lineWidth * 0.5f;
                for (int i = first; i < last; i++)
                {
                    Die die = dice[i];
                    int faces = die != null ? die.FaceCount : 0;
                    (int columns, int rows) = GridFor(faces);
                    float width = columns * CellPitch;
                    Vector3 blockTop = origin + right * (left + width * 0.5f) + down * top;
                    AddText(blockTop + down * (HeaderDepth * 0.5f), flat, new Vector2(width + BlockGap * 0.8f, HeaderDepth),
                        $"{i + 1}. D{faces}", HeaderFont);
                    for (int f = 0; f < faces; f++)
                    {
                        int column = f % columns;
                        int row = f / columns;
                        Vector3 center = blockTop + right * ((column - (columns - 1) * 0.5f) * CellPitch)
                            + down * (HeaderDepth + (row + 0.5f) * CellPitch);
                        AddCell(FaceTarget(i, f), center, flat, new Vector2(CellSize, CellSize),
                            die.GetFaceValue(f).ToString(), CellFont);
                    }

                    left += width + BlockGap;
                }

                top += lineDepth + LineGap;
            }
        }
    }
}
