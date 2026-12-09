using System.Collections.Generic;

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
            int score, int baseScore, int rerollsUsed, int bonus = 0)
        {
            Context = context;
            Actor = actor;
            Slot = slot;
            Category = category;
            Score = score;
            BaseScore = baseScore;
            RerollsUsed = rerollsUsed;
            Bonus = bonus;
        }

        public LogContext Context { get; }
        public RollActor Actor { get; }
        public int Slot { get; }
        public string Category { get; }
        public int Score { get; }
        public int BaseScore { get; }
        public int RerollsUsed { get; }

        /// <summary>Subtotal bonus this record earned (0 if none).</summary>
        public int Bonus { get; }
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

    /// <summary>One stickers.csv row: a single sticker print. Primitives only, no dependency on Stickers types.</summary>
    public readonly struct StickerPrintLogEntry
    {
        public StickerPrintLogEntry(int runSeed, string condition, int duel, int visitPrintIndex, bool paid,
            int cost, int pityBefore, string strategyScores, string[] shownKeys, double[] baseProbs,
            double[] finalProbs, double topProbBase, double topProbFinal, double strategyProbBase,
            double strategyProbFinal, string[] modules, string pickedKey, string pickedTier)
        {
            RunSeed = runSeed;
            Condition = condition;
            Duel = duel;
            VisitPrintIndex = visitPrintIndex;
            Paid = paid;
            Cost = cost;
            PityBefore = pityBefore;
            StrategyScores = strategyScores;
            ShownKeys = shownKeys;
            BaseProbs = baseProbs;
            FinalProbs = finalProbs;
            TopProbBase = topProbBase;
            TopProbFinal = topProbFinal;
            StrategyProbBase = strategyProbBase;
            StrategyProbFinal = strategyProbFinal;
            Modules = modules;
            PickedKey = pickedKey;
            PickedTier = pickedTier;
        }

        public int RunSeed { get; }
        public string Condition { get; }
        public int Duel { get; }
        public int VisitPrintIndex { get; }
        public bool Paid { get; }
        public int Cost { get; }
        public int PityBefore { get; }
        /// <summary>"none" or "CAT:n;...".</summary>
        public string StrategyScores { get; }
        public string[] ShownKeys { get; }
        public double[] BaseProbs { get; }
        public double[] FinalProbs { get; }
        public double TopProbBase { get; }
        public double TopProbFinal { get; }
        public double StrategyProbBase { get; }
        public double StrategyProbFinal { get; }
        public string[] Modules { get; }
        /// <summary>Empty when the player picked nothing.</summary>
        public string PickedKey { get; }
        /// <summary>top, weaker, off, common, or empty.</summary>
        public string PickedTier { get; }
    }

    /// <summary>One shops.csv row: a single shop action (gacha offer/take or a pencil edit). Stickers are in stickers.csv.</summary>
    public readonly struct ShopLogEntry
    {
        public ShopLogEntry(LogContext context, string action, string detail, string before, string after)
        {
            Context = context;
            Action = action;
            Detail = detail;
            Before = before;
            After = after;
        }

        public LogContext Context { get; }
        /// <summary>gacha_offer, gacha_take, pencil_number, pencil_special or pencil_face.</summary>
        public string Action { get; }
        public string Detail { get; }
        public string Before { get; }
        public string After { get; }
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

    public readonly struct DialogueLogEntry
    {
        public DialogueLogEntry(LogContext context, string transition, IReadOnlyList<string> candidates, string chosenId)
        {
            Context = context;
            Transition = transition;
            Candidates = candidates;
            ChosenId = chosenId;
        }

        public LogContext Context { get; }
        public string Transition { get; }
        public IReadOnlyList<string> Candidates { get; }
        public string ChosenId { get; }
    }
}
