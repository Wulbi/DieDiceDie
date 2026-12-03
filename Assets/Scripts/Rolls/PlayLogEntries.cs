namespace DieDiceDie.Rolls
{
    public readonly struct LogContext
    {
        public LogContext(int runSeed, string condition, int duel, int attempt, int turn)
        {
            RunSeed = runSeed;
            Condition = condition;
            Duel = duel;
            Attempt = attempt;
            Turn = turn;
        }

        public int RunSeed { get; }
        public string Condition { get; }
        public int Duel { get; }
        public int Attempt { get; }
        public int Turn { get; }
    }

    public readonly struct TurnLogEntry
    {
        public TurnLogEntry(LogContext context, RollActor actor, int slot, string category,
            int score, int baseScore, int rerollsUsed)
        {
            Context = context;
            Actor = actor;
            Slot = slot;
            Category = category;
            Score = score;
            BaseScore = baseScore;
            RerollsUsed = rerollsUsed;
        }

        public LogContext Context { get; }
        public RollActor Actor { get; }
        public int Slot { get; }
        public string Category { get; }
        public int Score { get; }
        public int BaseScore { get; }
        public int RerollsUsed { get; }
    }

    public readonly struct DuelLogEntry
    {
        public DuelLogEntry(LogContext context, string band, int targetScore, int playerTotal,
            int opponentTotal, string outcome)
        {
            Context = context;
            Band = band;
            TargetScore = targetScore;
            PlayerTotal = playerTotal;
            OpponentTotal = opponentTotal;
            Outcome = outcome;
        }

        public LogContext Context { get; }
        public string Band { get; }
        public int TargetScore { get; }
        public int PlayerTotal { get; }
        public int OpponentTotal { get; }
        /// <summary>win, tie, loss or interrupted.</summary>
        public string Outcome { get; }
    }

    public readonly struct RunLogEntry
    {
        public RunLogEntry(int runSeed, string condition, int reachedDuel, bool cleared, int totalGamePoint)
        {
            RunSeed = runSeed;
            Condition = condition;
            ReachedDuel = reachedDuel;
            Cleared = cleared;
            TotalGamePoint = totalGamePoint;
        }

        public int RunSeed { get; }
        public string Condition { get; }
        public int ReachedDuel { get; }
        public bool Cleared { get; }
        public int TotalGamePoint { get; }
    }
}
