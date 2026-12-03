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
        /// <summary>win, tie, loss, forfeit, interrupted or quit (see <see cref="PlayLogOutcome"/>).</summary>
        public string Outcome { get; }
    }

    public readonly struct RunLogEntry
    {
        public RunLogEntry(int runSeed, string condition, int reachedDuel, bool cleared, int totalGamePoint,
            string endReason)
        {
            EndReason = endReason;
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
        /// <summary>loss, forfeit, clear, interrupted or quit (see <see cref="PlayLogOutcome"/>).</summary>
        public string EndReason { get; }
    }

    /// <summary>Outcome and end-reason values written to duels.csv and runs.csv.</summary>
    public static class PlayLogOutcome
    {
        public const string Win = "win";
        public const string Tie = "tie";
        public const string Loss = "loss";
        public const string Forfeit = "forfeit";
        public const string Interrupted = "interrupted";
        public const string Quit = "quit";
        public const string Clear = "clear";

        /// <summary>
        /// runs.csv end_reason for a run ended by the duel with <paramref name="duelOutcome"/>.
        /// Only a run-clearing win ends a run, so a win maps to <see cref="Clear"/>.
        /// </summary>
        public static string RunEndReason(string duelOutcome) =>
            duelOutcome == Win ? Clear : duelOutcome;

        /// <summary>
        /// True when quitting should log the current duel as <see cref="Quit"/>: the game is in a duel
        /// phase (player or opponent turn) and something has happened in it (a score on either card or a
        /// player roll this turn).
        /// </summary>
        public static bool DuelInProgressOnQuit(bool inDuelPhase, int playerRecorded, int opponentRecorded,
            int playerRollsThisTurn) =>
            inDuelPhase && (playerRecorded > 0 || opponentRecorded > 0 || playerRollsThisTurn > 0);
    }
}
