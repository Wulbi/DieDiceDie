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
            : this(context, actor, slot, category, score, baseScore, rerollsUsed, -1, 0, 0, bonus)
        {
        }

        /// <param name="nullDecisions">Null's keep decisions this turn; -1 for a turn not planned by Null (empty columns).</param>
        /// <param name="bonus">Subtotal bonus this record earned (0 if none).</param>
        public TurnLogEntry(LogContext context, RollActor actor, int slot, string category,
            int score, int baseScore, int rerollsUsed, int nullDecisions, int nullSubOptimal, double nullEvLoss,
            int bonus = 0)
        {
            Context = context;
            Actor = actor;
            Slot = slot;
            Category = category;
            Score = score;
            BaseScore = baseScore;
            RerollsUsed = rerollsUsed;
            NullDecisions = nullDecisions;
            NullSubOptimal = nullSubOptimal;
            NullEvLoss = nullEvLoss;
            Bonus = bonus;
        }

        public LogContext Context { get; }
        public RollActor Actor { get; }
        public int Slot { get; }
        public string Category { get; }
        public int Score { get; }
        public int BaseScore { get; }
        public int RerollsUsed { get; }
        /// <summary>Null's keep decisions this turn, or -1 when the turn was not planned by Null.</summary>
        public int NullDecisions { get; }
        /// <summary>Decisions whose expected score was below the best keep (plausible slack).</summary>
        public int NullSubOptimal { get; }
        /// <summary>Summed expected-score loss of those decisions.</summary>
        public double NullEvLoss { get; }
        /// <summary>Subtotal bonus this record earned (0 if none).</summary>
        public int Bonus { get; }
    }

    public readonly struct DuelLogEntry
    {
        public DuelLogEntry(LogContext context, string band, int targetScore, int playerTotal,
            int opponentTotal, string outcome, int nullDecisions = 0, int nullSubOptimal = 0, double nullEvLoss = 0,
            int playerTotalBeforeMultiplier = -1)
        {
            Context = context;
            Band = band;
            TargetScore = targetScore;
            PlayerTotal = playerTotal;
            OpponentTotal = opponentTotal;
            Outcome = outcome;
            NullDecisions = nullDecisions;
            NullSubOptimal = nullSubOptimal;
            NullEvLoss = nullEvLoss;
            PlayerTotalBeforeMultiplier = playerTotalBeforeMultiplier < 0 ? playerTotal : playerTotalBeforeMultiplier;
        }

        public LogContext Context { get; }
        public string Band { get; }
        public int TargetScore { get; }
        public int PlayerTotal { get; }
        public int OpponentTotal { get; }
        /// <summary>win, tie, loss, forfeit, interrupted or quit (see <see cref="PlayLogOutcome"/>).</summary>
        public string Outcome { get; }
        /// <summary>Null's keep decisions over the duel's turns.</summary>
        public int NullDecisions { get; }
        public int NullSubOptimal { get; }
        public double NullEvLoss { get; }
        /// <summary>The player's total before the sticker total multiplier (equals PlayerTotal without one).</summary>
        public int PlayerTotalBeforeMultiplier { get; }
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

    /// <summary>One offers.csv row: one use of a shop machine. Primitives only (names are log names / sticker keys).</summary>
    public readonly struct OfferLogEntry
    {
        public OfferLogEntry(int runSeed, string condition, string shopCondition, int duel, string machine, int useIndex,
            int cost, bool free, int pityBefore, string weights, string[] shown, double[] baseProbs, double[] finalProbs,
            double topProbBase, double topProbFinal, string[] modules, bool hadTop, string picked, bool pickedTop)
        {
            RunSeed = runSeed;
            Condition = condition;
            ShopCondition = shopCondition;
            Duel = duel;
            Machine = machine;
            UseIndex = useIndex;
            Cost = cost;
            Free = free;
            PityBefore = pityBefore;
            Weights = weights;
            Shown = shown;
            BaseProbs = baseProbs;
            FinalProbs = finalProbs;
            TopProbBase = topProbBase;
            TopProbFinal = topProbFinal;
            Modules = modules;
            HadTop = hadTop;
            Picked = picked;
            PickedTop = pickedTop;
        }

        public int RunSeed { get; }
        /// <summary>The roll condition (as in the other files).</summary>
        public string Condition { get; }
        /// <summary>The offer modules switched on: none, strategy, pity, reject, all or a '+' combination.</summary>
        public string ShopCondition { get; }
        /// <summary>The duel just won (the shop visit number).</summary>
        public int Duel { get; }
        /// <summary>gacha, number_pencil, special_pencil, face_pencil or printer.</summary>
        public string Machine { get; }
        /// <summary>0 = the machine's first use this visit.</summary>
        public int UseIndex { get; }
        public int Cost { get; }
        /// <summary>The use was one of the visit's free uses (ShopFreeReprint stickers).</summary>
        public bool Free { get; }
        public int PityBefore { get; }
        /// <summary>Strategy weights the use saw: categories with W ≠ 1 as "NAME=W" joined by ';'.</summary>
        public string Weights { get; }
        public string[] Shown { get; }
        public double[] BaseProbs { get; }
        public double[] FinalProbs { get; }
        public double TopProbBase { get; }
        public double TopProbFinal { get; }
        public string[] Modules { get; }
        public bool HadTop { get; }
        /// <summary>The item taken from the strip (empty if passed over), or what a pencil wrote.</summary>
        public string Picked { get; }
        public bool PickedTop { get; }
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
