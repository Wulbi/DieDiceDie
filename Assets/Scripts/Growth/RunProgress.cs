using System;

namespace DieDiceDie.Growth
{
    public sealed class RunProgress
    {
        public const int DefaultDuelCount = 5;

        public RunProgress(int duelCount = DefaultDuelCount)
        {
            if (duelCount < 1)
                throw new ArgumentOutOfRangeException(nameof(duelCount));

            DuelCount = duelCount;
        }

        public int DuelCount { get; }
        public int Wins { get; private set; }
        public int CurrentDuel => Math.Min(Wins + 1, DuelCount);
        public bool IsCleared => Wins == DuelCount;
        public int Attempt { get; private set; } = 1;

        public void RecordWin()
        {
            if (IsCleared)
                return;

            Wins++;
            Attempt = 1;
        }

        public void RecordTie()
        {
            Attempt++;
        }

        public void Reset()
        {
            Wins = 0;
            Attempt = 1;
        }
    }
}
