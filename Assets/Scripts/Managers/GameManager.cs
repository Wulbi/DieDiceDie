using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DieDiceDie;
using DieDiceDie.Decision;
using DieDiceDie.Stickers;
using DieDiceDie.Dice;
using DieDiceDie.Dialogue;
using DieDiceDie.Growth;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Shop;
using DieDiceDie.Shop.Offers;
using DieDiceDie.Score;
using DieDiceDie.Tutorial;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using DieDiceDie.UI;
#endif
using GameLogic.Enum;
using UnityEngine;
using UnityEngine.Serialization;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GameManager : MonoBehaviour
{
    /// <summary>Dialogue: a Null dialogue beat between screens (PlayLoopDirector); no dice or shop controls.</summary>
    public enum ProgressPhase { Playing, Shop, OpponentTurn, RoundResult, Dialogue }
    public enum DuelOutcome { None, Win, Tie, Loss, Interrupted }

    const float OpponentResultSeconds = 0.45f;
    readonly List<YachtPointEnum> _opponentCategories = new();
    readonly List<Die> _opponentTemplates = new(GameMasterScoreProfile.DefaultDicePerHand);
    readonly System.Random _runSeedSource = new();
    System.Random _profileRandom;
    System.Random _opponentRollRandom;
    System.Random _playerRollRandom;
    System.Random _shopRandom;
    // The run's shop (spec 5.4): gacha, special pencil and printer offer machines, visit ledger, strategy weights.
    ShopSession _shop;
    // Roll condition, DDA reading of the current turn and Null's planner (built in Awake from rollCondition).
    GameDuel _duel;
    ExpectedValueEngine _playerEngine;
    ExpectedValueEngine _nullEngine;
    // Null's turn is planned on a worker thread (GameDuel.PlanNullTurnAsync). The generation goes up whenever the duel
    // or run is reset, so a plan that finishes after that is dropped; JoinNullPlan waits out a still-running plan before
    // the reset touches what it uses (the Null engine, the opponent stream, the resolver).
    System.Threading.Tasks.Task<NullTurnResult> _nullPlanTask;
    int _nullPlanGeneration;
    int _nullDecisions;
    int _nullSubOptimal;
    double _nullEvLoss;
    readonly List<Die> _rollingDice = new();
    readonly List<int> _fixedRollValues = new();
    int _rollIndexThisTurn;
    PlayLogWriter _playLog;
    string _runEndReason = PlayLogOutcome.Interrupted;
    bool _quitLogged;
    // Interrupted duels in a row while no PlayLoopDirector listens (the director keeps its own count).
    int _fallbackInterrupts;
    GameMasterScoreProfile.Band _opponentBand;
    int _opponentTargetScore;
    // The player's dice as data (the one source); the tray's template Die objects are built from it.
    readonly PlayerDiceLoadout _playerDice = new();
    // Every run starts from this copy (the simulator's start too: PlayerDiceLoadout.Starting).
    readonly PlayerDiceSnapshot _startingDice = PlayerDiceLoadout.Starting().Snapshot();
    PlayerDiceViews _diceViews;
    DieKindCatalog _dieKinds;
    ScorecardState _opponentScorecard;

    /// <summary>Language-neutral facts about the current opponent; screens translate them via <see cref="DieDiceDie.OpponentText"/>.</summary>
    public readonly struct OpponentProfileInfo
    {
        public readonly string BandKey;
        public readonly IReadOnlyList<(int count, int faces)> Dice;
        public readonly int RerollsPerTurn;

        public OpponentProfileInfo(string bandKey, IReadOnlyList<(int count, int faces)> dice, int rerollsPerTurn)
        {
            BandKey = bandKey;
            Dice = dice;
            RerollsPerTurn = rerollsPerTurn;
        }
    }

    public readonly struct OpponentPlayInfo
    {
        public readonly bool HasPlay;
        public readonly IReadOnlyList<int> Faces;
        public readonly YachtPointEnum Category;
        public readonly int Score;
        public readonly int RerollsUsed;

        public OpponentPlayInfo(bool hasPlay, IReadOnlyList<int> faces, YachtPointEnum category, int score, int rerollsUsed)
        {
            HasPlay = hasPlay;
            Faces = faces;
            Category = category;
            Score = score;
            RerollsUsed = rerollsUsed;
        }
    }

    public DuelOutcome Outcome { get; private set; }
    public int RunSeed { get; private set; }
    public OpponentProfileInfo OpponentProfile { get; private set; }
    public IReadOnlyList<YachtPointEnum> OpponentCategories => _opponentCategories;
    public int OpponentTotal => _opponentScorecard?.Total ?? 0;
    public RollResolution LastRoll { get; private set; }
    public string RollCondition => Duel.Condition;
    /// <summary>DDA settings of the roll condition (the F2 overlay reads the strength with them).</summary>
    public DdaTuning DdaTuning => Duel.Dda;
    /// <summary>The DDA reading taken when the player's current turn started (used by both sides this turn).</summary>
    public TurnStartReading TurnReading => Duel.Start;
    public int CurrentAttempt => _run.Attempt;
    /// <summary>Raised once per logical roll (player roll or each planned Null roll).</summary>
    public event Action<RollResolution> RollResolved;
    public OpponentPlayInfo OpponentLastPlayInfo { get; private set; }
    public bool HasStarted { get; private set; }
    public bool IsUiPaused { get; private set; }
    public bool CanUsePlayerControls => HasStarted && !IsUiPaused
        && Phase == ProgressPhase.Playing && !GameMasterDialogue.IsBlocking;
    public bool CanForfeit => CanUsePlayerControls && !_tutorial.Active;
    public bool CanKeepDice => CanUsePlayerControls && (!_tutorial.Active || _tutorial.CanKeep);
    public event Action DuelChanged;
    /// <summary>Raised by <see cref="StartGame"/> (argument: tutorial chosen). A listener must call <see cref="BeginFirstDuel"/>.</summary>
    public event Action<bool> GameStarted;
    /// <summary>Raised when a duel ends (<see cref="Outcome"/>, <see cref="RunCleared"/>, <see cref="LastDuelForfeit"/>);
    /// a listener decides what comes next (<see cref="EnterShop"/>, <see cref="StartRematch"/>, <see cref="StartNewRun"/>).</summary>
    public event Action RoundCompleted;
    /// <summary>Raised when the player leaves the shop (<see cref="FinishShop"/>). A listener must call <see cref="StartNextDuel"/>.</summary>
    public event Action ShopFinished;
    /// <summary>Whether the last duel ended by forfeit.</summary>
    public bool LastDuelForfeit { get; private set; }
    /// <summary>Duel number of the last finished duel, taken before a win advances the run.</summary>
    public int LastDuelNumber { get; private set; }
    /// <summary>Attempt of the last finished duel, taken before a win resets the attempt to 1.</summary>
    public int LastDuelAttempt { get; private set; }

    public ProgressPhase Phase { get; private set; } = ProgressPhase.Playing;

    static GameManager instance;

    public static GameManager Instance => instance;

    /// <summary>Scene template dice (DieStaging), reused for dice of their kind; the live list is <see cref="TemplateDice"/>.</summary>
    [FormerlySerializedAs("dice")]
    [SerializeField] Die[] templateDice;
    [SerializeField] DiceTray diceTray;
    [SerializeField, FormerlySerializedAs("categoryCharms")] StickerBoard stickerBoard;
    [SerializeField] StickerTuning stickerTuning = new();
    [SerializeField] GameMasterScoreProfile gameMasterScoreProfile;
    [Tooltip("Hidden-adjustment roll condition (RollConditions.Names): none, nearmiss, dda-null-behavior, dda-null-prob, dda-null, dda-player, dda or all.")]
    [SerializeField] string rollCondition = "none";
    [SerializeField] DdaTuning ddaTuning = new();
    [SerializeField, Min(1)] int duelsPerRun = RunProgress.DefaultDuelCount;
    [SerializeField] int startingRerolls = 3;
    [SerializeField] CategoryOfferWeight[] pencilOfferWeights = CategoryOfferDrawer.CreateDefaultWeights();
    [Tooltip("Offer modules of the gacha, special pencil and printer draws (spec 5.4.2).")]
    [SerializeField] OfferTuning offerTuning = new();
    [SerializeField] StrategyTuning strategyTuning = new();
    [SerializeField] ShopPricing shopPricing = new();
    [SerializeField] int startingTurn = 1;
    [SerializeField] int turnsPerLoop = 6;
    [SerializeField] List<YachtPointEnum> yachtPointTypes = new()
    {
        YachtPointEnum.ONES,
        YachtPointEnum.TWOS,
        YachtPointEnum.THREES,
        YachtPointEnum.FOURS,
        YachtPointEnum.FIVES,
        YachtPointEnum.SIXES,
    };

    readonly List<int> _topValues = new();
    readonly YachtTutorial _tutorial = new();
    bool _tutorialFinished;
    readonly List<YachtPointEnum> _activeYachtPointTypes = new();
    ScorecardState _scorecard;
    YachtScoreEvaluator _scoreEvaluator;
    int _rerollsRemaining;
    int _maxRerollsPerTurn;
    int _currentTurn;
    int _totalGamePoint;

    /// <summary>The player's dice this run as data, in tray order (kinds and face values; changed only by the shop).</summary>
    public IReadOnlyPlayerDice PlayerDice => _playerDice;
    /// <summary>The template Die objects (under DieStaging) built from <see cref="PlayerDice"/>, one per die, in order.</summary>
    public IReadOnlyList<Die> TemplateDice => _diceViews != null ? _diceViews.Templates : Array.Empty<Die>();
    public int TemplateDieCount => _playerDice.Count;
    /// <summary>Largest face count among the player's dice (6 for the starting five D6).</summary>
    public int MaxPlayerFace => _playerDice.MaxFace;
    public event Action PlayerDiceChanged;
    public DiceTray Tray => diceTray;
    public StickerBoard Stickers => stickerBoard;
    public StickerTuning StickerTuning => stickerTuning;
    /// <summary>The printer's current strip this visit, picked or not (empty until the first print).</summary>
    public IReadOnlyList<StickerId> StickerStrip =>
        (IReadOnlyList<StickerId>)_shop?.Printer.Current?.Shown ?? Array.Empty<StickerId>();
    /// <summary>A sticker was taken from the current strip.</summary>
    public bool StickerPicked => _shop != null && _shop.Printer.PickedCurrent;
    /// <summary>Price of the next print (every print is a use: the first too); 0 while a free use is left.</summary>
    public int NextStickerReprintCost => ShopPrice(ShopMachineKind.Printer);
    public bool CanReprintStickers => CanPayShop(ShopMachineKind.Printer);
    public event Action StickerPrinterChanged;
    public RunGrowthState Growth { get; } = new();
    RunProgress _run;
    public int CurrentDuel { get; private set; }
    public int DuelCount => _run.DuelCount;
    public bool RunCleared => _run.IsCleared;
    public bool TutorialActive => _tutorial.Active;
    public bool TutorialComplete => _tutorial.Complete;
    public string TutorialInstruction => _tutorial.Instruction;
    public bool CanStartTutorial => !_tutorialFinished && !_tutorial.Active && CanUsePlayerControls
        && _currentTurn == startingTurn && _scorecard?.RecordedCount == 0 && _totalGamePoint == 0
        && diceTray != null && !diceTray.HasActiveDice && _activeYachtPointTypes.Contains(YachtPointEnum.THREES)
        && _maxRerollsPerTurn >= 2 && _tutorial.CanUseTemplates(TemplateDice);
    public IReadOnlyList<YachtPointEnum> YachtPointTypes => _activeYachtPointTypes;
    /// <summary>The special pencil's unpicked strip (empty until drawn, and after a category is written from it).</summary>
    public IReadOnlyList<YachtPointEnum> PencilOffers =>
        _shop != null ? _shop.Special.Open : Array.Empty<YachtPointEnum>();
    bool CanUseShop => HasStarted && !IsUiPaused
        && Phase == ProgressPhase.Shop && !GameMasterDialogue.IsBlocking;
    /// <summary>The gacha's unpicked strip (empty until rolled, and after a die is taken from it).</summary>
    public IReadOnlyList<DieKind> GachaOffers => _shop != null ? _shop.Gacha.Open : Array.Empty<DieKind>();
    public event Action GachaOffersChanged;
    /// <summary>A shop use, pick, price or visit changed (prices, uses and strips are read from the properties below).</summary>
    public event Action ShopChanged;
    public ShopPricing ShopPricing => shopPricing;

    public static ShopMachineKind MachineOf(ShopAction a) => a switch
    {
        ShopAction.Gacha => ShopMachineKind.Gacha,
        ShopAction.NumberPencil => ShopMachineKind.NumberPencil,
        ShopAction.SpecialPencil => ShopMachineKind.SpecialPencil,
        _ => ShopMachineKind.FacePencil,
    };

    /// <summary>Credits the machine's next use costs this visit (0 while a free use is left).</summary>
    public int ShopPrice(ShopMachineKind m) => _shop != null ? _shop.Ledger.NextPrice(m) : shopPricing.Price(m, 0, 0);
    /// <summary>Uses of the machine this visit (paid and free).</summary>
    public int ShopUses(ShopMachineKind m) => _shop != null ? _shop.UsesThisVisit(m) : 0;
    public int FreeShopUses(ShopMachineKind m) => _shop != null ? _shop.Ledger.FreeUsesLeft(m) : 0;
    /// <summary>The shop is open and the credits cover the machine's next use.</summary>
    public bool CanPayShop(ShopMachineKind m) => CanUseShop && _shop != null && ShopPrice(m) <= Growth.Credits;
    /// <summary>The machine shows a strip the player can still take from (gacha, special pencil, printer).</summary>
    public bool HasOpenOffer(ShopMachineKind m) => m switch
    {
        ShopMachineKind.Gacha => GachaOffers.Count > 0,
        ShopMachineKind.SpecialPencil => PencilOffers.Count > 0,
        ShopMachineKind.Printer => StickerStrip.Count > 0 && !StickerPicked,
        _ => false,
    };
    /// <summary>Nothing left to do at the machine: no offer waiting and its next use costs more than the credits.</summary>
    public bool IsShopMachineSpent(ShopMachineKind m) => !HasOpenOffer(m) && ShopPrice(m) > Growth.Credits;
    public bool IsShopActionSpent(ShopAction a) => IsShopMachineSpent(MachineOf(a));
    /// <summary>The shop is open and the action can do something now: take a waiting offer or pay for a use.</summary>
    public bool CanUseShopAction(ShopAction a) => CanUseShop && (HasOpenOffer(MachineOf(a)) || CanPayShop(MachineOf(a)));
    public IReadOnlyList<int> TopValues => _topValues;
    public int RerollsRemaining => _rerollsRemaining;
    public int MaxRerollsPerTurn => _maxRerollsPerTurn;
    public int CurrentTurn => _currentTurn;
    public int TotalPoint => GetTotalPoint();
    public int TotalGamePoint => _totalGamePoint;
    public event Action TopValuesChanged;
    public event Action CategoryScoresChanged;
    public event Action TotalGamePointChanged;
    public event Action YachtPointTypesChanged;
    public event Action RerollsChanged;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (GetComponent<RollDebugOverlay>() == null)
            gameObject.AddComponent<RollDebugOverlay>();
#endif

        if (diceTray == null)
            diceTray = FindAnyObjectByType<DiceTray>();

        _diceViews = new PlayerDiceViews(templateDice, CreatePlayerDie, die => Destroy(die.gameObject));
        _playerDice.Changed += OnPlayerDiceChanged;
        _playerDice.Restore(_startingDice);

        if (stickerBoard == null)
            stickerBoard = FindAnyObjectByType<StickerBoard>();
        stickerBoard?.Configure(stickerTuning);
        if (stickerBoard != null)
        {
            stickerBoard.ModifiersChanged -= OnStickersChanged;
            stickerBoard.ModifiersChanged += OnStickersChanged;
        }

        _scoreEvaluator = new YachtScoreEvaluator(GetCategoryModifiers);
        _duel = CreateDuel(rollCondition, ddaTuning, this);
        _run = new RunProgress(duelsPerRun);
        ResetGameProgress();
    }

    void ResetGameProgress()
    {
        JoinNullPlan();
        // Before the seed and duel change, so a still-open visit logs its last use under the old run.
        _shop?.ResetRun();
        Phase = ProgressPhase.Playing;
        _totalGamePoint = 0;
        _run.Reset();
        CurrentDuel = _run.CurrentDuel;
        Growth.Reset();
        _tutorial.Stop();
        RunSeed = _runSeedSource.Next();
        var runRandom = new System.Random(RunSeed);
        _profileRandom = new System.Random(runRandom.Next());
        _opponentRollRandom = new System.Random(runRandom.Next());
        _playerRollRandom = new System.Random(runRandom.Next());
        _shopRandom = new System.Random(runRandom.Next());
        // A fresh shop on the new run's stream: strategy weights 1, pity 0, no strips (credits reset with Growth).
        if (_shop != null)
            _shop.EventClosed -= WriteOfferLog;
        _shop = new ShopSession(offerTuning ?? new OfferTuning(), strategyTuning, shopPricing ?? new ShopPricing(),
            _shopRandom, pencilOfferWeights, stickerTuning.baseWeight);
        _shop.EventClosed += WriteOfferLog;
        stickerBoard?.Reset();
        _maxRerollsPerTurn = ComputeMaxRerolls();
        InitializeYachtPointTypes();
        ResetTurnState();
    }

    void InitializeYachtPointTypes()
    {
        _activeYachtPointTypes.Clear();

        if (yachtPointTypes != null && yachtPointTypes.Count > 0)
            _activeYachtPointTypes.AddRange(yachtPointTypes);

        turnsPerLoop = _activeYachtPointTypes.Count;
        _scorecard = turnsPerLoop > 0 ? new ScorecardState(turnsPerLoop) : null;
        ApplySubtotalBonus(_scorecard, _activeYachtPointTypes);
        ApplyPlayerTotalMultiplier();
        InvalidatePlayerEngine();
    }

    /// <summary>A paid use of the number pencil: writes <paramref name="number"/> into the slot.</summary>
    public bool TryWriteNumberCategory(int slotIndex, int number)
    {
        if (!CanPayShop(ShopMachineKind.NumberPencil))
            return false;

        if (slotIndex < 0 || slotIndex >= _activeYachtPointTypes.Count)
            return false;

        // Refused only when the slot already holds this number; other slots may hold it too.
        if (!PencilRules.CanWriteNumber(_activeYachtPointTypes, slotIndex, number, MaxPlayerFace))
            return false;

        YachtPointEnum category = YachtScoreRules.NumberCategory(number);

        int credits = Growth.Credits;
        if (!_shop.UsePencil(ShopMachineKind.NumberPencil, ref credits, ItemAffinity.OfSlot(category), true,
                YachtScoreRules.GetLogName(category)))
            return false;
        SpendShopCredits(Growth.Credits - credits);

        YachtPointEnum previous = _activeYachtPointTypes[slotIndex];
        _activeYachtPointTypes[slotIndex] = category;
        ApplySubtotalBonus(_scorecard, _activeYachtPointTypes);
        ApplyPlayerTotalMultiplier();
        InvalidatePlayerEngine();
        WriteShopLog("pencil_number", slotIndex.ToString(), YachtScoreRules.GetLogName(previous),
            YachtScoreRules.GetLogName(category));
        YachtPointTypesChanged?.Invoke();
        ShopChanged?.Invoke();
        return true;
    }

    /// <summary>A paid use of the special pencil: shows a new strip of three categories (spec 5.4.2).</summary>
    public bool TryDrawPencilOffers()
    {
        if (!CanPayShop(ShopMachineKind.SpecialPencil))
            return false;

        int credits = Growth.Credits;
        OfferStrip<YachtPointEnum> strip = _shop.Use(_shop.Special, ref credits);
        if (strip == null)
            return false;
        SpendShopCredits(Growth.Credits - credits);
        WriteShopLog("pencil_offer", string.Join(";", strip.Shown.Select(YachtScoreRules.GetLogName)), string.Empty,
            string.Empty);
        ShopChanged?.Invoke();
        return true;
    }

    /// <summary>Takes <paramref name="newType"/> from the special pencil's strip and writes it into the slot (paid when drawn).</summary>
    public bool TryReplaceYachtPointType(int slotIndex, YachtPointEnum newType)
    {
        if (!CanUseShop || _shop == null)
            return false;

        if (slotIndex < 0 || slotIndex >= _activeYachtPointTypes.Count)
            return false;

        int offer = newType == YachtPointEnum.NONE ? -1 : IndexOf(PencilOffers, newType);
        if (offer < 0)
            return false;

        if (_activeYachtPointTypes[slotIndex] == newType)
            return false;

        if (!_shop.Take(_shop.Special, offer))
            return false;

        YachtPointEnum previousType = _activeYachtPointTypes[slotIndex];
        _activeYachtPointTypes[slotIndex] = newType;
        ApplySubtotalBonus(_scorecard, _activeYachtPointTypes);
        ApplyPlayerTotalMultiplier();
        InvalidatePlayerEngine();
        WriteShopLog("pencil_special", slotIndex.ToString(), YachtScoreRules.GetLogName(previousType),
            YachtScoreRules.GetLogName(newType));
        YachtPointTypesChanged?.Invoke();
        ShopChanged?.Invoke();
        return true;
    }

    static int IndexOf<T>(IReadOnlyList<T> list, T item)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(list[i], item))
                return i;
        }

        return -1;
    }

    void SpendShopCredits(int cost)
    {
        if (cost > 0 && !Growth.TrySpendCredits(cost))
            Debug.LogError($"GameManager: shop cost {cost} could not be spent from {Growth.Credits} credits.", this);
    }

    StickerTotals AppliedStickers => stickerBoard != null ? stickerBoard.Totals : StickerTotals.None;

    int ComputeMaxRerolls() =>
        startingRerolls + AppliedStickers.ExtraRerolls;

    IReadOnlyList<StickerId> CurrentStickerPool() => StickerCatalog.PoolFor(MaxPlayerFace, _activeYachtPointTypes);

    /// <summary>
    /// A paid use of the printer: prints a new strip of three stickers (the first print of a visit is paid too). An
    /// unpicked strip counts as passed over; printing again after a pick is allowed (spec 5.4.2).
    /// </summary>
    public bool TryReprintStickers()
    {
        if (!CanPayShop(ShopMachineKind.Printer))
            return false;

        int credits = Growth.Credits;
        _shop.Printer.Pool = CurrentStickerPool();
        if (_shop.Use(_shop.Printer, ref credits) == null)
            return false;
        SpendShopCredits(Growth.Credits - credits);
        StickerPrinterChanged?.Invoke();
        ShopChanged?.Invoke();
        return true;
    }

    public bool TryPickSticker(int index)
    {
        if (!CanUseShop || _shop == null || !_shop.Printer.TryPeek(index, out StickerId id)
            || !_shop.Take(_shop.Printer, index))
            return false;

        stickerBoard?.Apply(id);
        InvalidatePlayerEngine();
        _maxRerollsPerTurn = ComputeMaxRerolls();
        RefillRerolls();
        StickerPrinterChanged?.Invoke();
        ShopChanged?.Invoke();
        return true;
    }

    /// <summary>Must not throw: ShopSession raises EventClosed in the middle of a shop action.</summary>
    void WriteOfferLog(ShopEvent e)
    {
        try
        {
            _playLog?.WriteOffer(new OfferLogEntry(RunSeed, RollCondition, offerTuning?.ConditionName ?? "all",
                CurrentDuel, ShopSession.LogName(e.Machine), e.UseIndex, e.Cost, e.Free, e.PityBefore, e.Weights,
                e.Shown, e.BaseProbs, e.FinalProbs, e.TopProbBase, e.TopProbFinal, e.Modules, e.HadTop, e.Picked,
                e.PickedTop));
        }
        catch (Exception ex)
        {
            Debug.LogException(ex, this);
        }
    }

    /// <summary>The template the tray rolls for die <paramref name="dieIndex"/> (built from <see cref="PlayerDice"/>).</summary>
    public Die GetTemplateDie(int dieIndex)
    {
        IReadOnlyList<Die> templates = TemplateDice;
        if (dieIndex < 0 || dieIndex >= templates.Count)
            return null;

        return templates[dieIndex];
    }

    public bool CanAddPlayerDie(DieKind kind) =>
        CanUseShop && _playerDice.CanAdd(kind) && CanCreatePlayerDie(kind);

    public bool CanReplacePlayerDie(int index, DieKind kind) =>
        CanUseShop && _playerDice.CanReplace(index, kind) && CanCreatePlayerDie(kind);

    /// <summary>Adds a die of <paramref name="kind"/> (faces 1..N) to the end of the player's dice.</summary>
    bool TryAddPlayerDie(DieKind kind) => CanAddPlayerDie(kind) && _playerDice.TryAdd(kind);

    /// <summary>Swaps the die at <paramref name="index"/> for a fresh <paramref name="kind"/>; the count stays.</summary>
    bool TryReplacePlayerDie(int index, DieKind kind) =>
        CanReplacePlayerDie(index, kind) && _playerDice.TryReplace(index, kind);

    /// <summary>The dice data changed: rebuild the templates from it, warm the tray's pools, tell the screens.</summary>
    void OnPlayerDiceChanged()
    {
        _diceViews.Sync(_playerDice);
        if (diceTray != null)
            diceTray.PrewarmDice(_diceViews.Templates);
        PlayerDiceChanged?.Invoke();
    }

    /// <summary>A paid use of the gacha: shows three new dice (an untaken strip counts as passed over).</summary>
    public bool TryRollGacha()
    {
        if (!CanPayShop(ShopMachineKind.Gacha))
            return false;

        int credits = Growth.Credits;
        OfferStrip<DieKind> strip = _shop.Use(_shop.Gacha, ref credits);
        if (strip == null)
            return false;
        SpendShopCredits(Growth.Credits - credits);
        WriteShopLog("gacha_offer", string.Join(";", strip.Shown), string.Empty, string.Empty);
        GachaOffersChanged?.Invoke();
        ShopChanged?.Invoke();
        return true;
    }

    /// <summary>Takes one gacha offer: replaceIndex -1 adds it, otherwise replaces that die (paid when rolled).</summary>
    public bool TryTakeGachaDie(int offerIndex, int replaceIndex = -1)
    {
        if (!CanUseShop || _shop == null || !_shop.Gacha.TryPeek(offerIndex, out DieKind kind))
            return false;

        bool canApply = replaceIndex < 0 ? CanAddPlayerDie(kind) : CanReplacePlayerDie(replaceIndex, kind);
        if (!canApply || !_shop.Take(_shop.Gacha, offerIndex))
            return false;

        string before = replaceIndex >= 0 ? _playerDice.KindOf(replaceIndex).ToString() : string.Empty;

        bool applied = replaceIndex < 0 ? TryAddPlayerDie(kind) : TryReplacePlayerDie(replaceIndex, kind);
        if (applied)
            WriteShopLog("gacha_take", replaceIndex < 0 ? "add" : "replace:" + replaceIndex, before, kind.ToString());
        else
            Debug.LogError($"GameManager: the gacha die {kind} was taken but could not be placed.", this);
        GachaOffersChanged?.Invoke();
        ShopChanged?.Invoke();
        return applied;
    }

    /// <summary>Must not throw: shop logging never interrupts gameplay.</summary>
    void WriteShopLog(string action, string detail, string before, string after)
    {
        try
        {
            _playLog?.WriteShop(new ShopLogEntry(CurrentLogContext(), action, detail, before, after));
        }
        catch (Exception e)
        {
            Debug.LogException(e, this);
        }
    }

    bool CanCreatePlayerDie(DieKind kind) =>
        diceTray != null && diceTray.StagingRoot != null && GetDieKindPrefab(kind) != null;

    Die GetDieKindPrefab(DieKind kind)
    {
        if (_dieKinds == null)
            _dieKinds = DieKindCatalog.Load();
        return _dieKinds != null ? _dieKinds.GetPrefab(kind) : null;
    }

    Die CreatePlayerDie(DieKind kind)
    {
        Die die = Instantiate(GetDieKindPrefab(kind), diceTray.StagingRoot, false);
        die.name = $"{kind}Dice (player)";
        die.ConfigureAsTemplate();
        return die;
    }

    /// <summary>The run's starting dice again: shop-added dice go, replaced dice come back, pencil edits are undone.</summary>
    void ResetPlayerDice() => _playerDice.Restore(_startingDice);

    /// <summary>A paid use of the face pencil: sets one face of one of the player's dice.</summary>
    public bool TrySetTemplateDieFaceValue(int dieIndex, int faceIndex, int value)
    {
        if (!CanPayShop(ShopMachineKind.FacePencil))
            return false;

        // Index ranges, a valid value for the die (PencilRules) and a real change.
        if (!_playerDice.CanSetFace(dieIndex, faceIndex, value))
            return false;

        int oldValue = _playerDice.GetFace(dieIndex, faceIndex);
        int credits = Growth.Credits;
        if (!_shop.UsePencil(ShopMachineKind.FacePencil, ref credits, ItemAffinity.OfFaceEdit(oldValue, value), false,
                string.Format(System.Globalization.CultureInfo.InvariantCulture, "die{0}.face{1}:{2}->{3}",
                    dieIndex, faceIndex, oldValue, value)))
            return false;
        SpendShopCredits(Growth.Credits - credits);

        _playerDice.TrySetFace(dieIndex, faceIndex, value);
        WriteShopLog("pencil_face", $"die:{dieIndex};face:{faceIndex}", oldValue.ToString(), value.ToString());
        ShopChanged?.Invoke();
        return true;
    }

    public void ToggleTutorial()
    {
        if (_tutorial.Active && CanUsePlayerControls)
        {
            _tutorialFinished = true;
            _tutorial.Stop();
            CloseScorecards();
            ClearAllDiceAndTopValues();
            ResetTurnState();
            DuelChanged?.Invoke();
        }
        else if (CanStartTutorial)
        {
            _tutorial.Start();
            DuelChanged?.Invoke();
        }
    }

    public void NotifyKeepChanged()
    {
        if (_tutorial.CanKeep && diceTray != null)
            _tutorial.UpdateKeeps(diceTray.GetFixedDice());
        DuelChanged?.Invoke();
    }

    void Start()
    {
        _playLog = new PlayLogWriter(System.IO.Path.Combine(Application.persistentDataPath, "PlayLogs",
            DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", System.Globalization.CultureInfo.InvariantCulture)));

        UIManager.Instance.PushPanel(UIPanelType.LOGO_PANEL);
        PlayBackgroundMusic();
    }

    const float BackgroundMusicVolume = 0.5f;

    void PlayBackgroundMusic()
    {
        var clip = CommonSounds.GetClip(MusicType.MAIN);
        if (clip == null)
            return;
        var sound = GameLogic.Manager.SoundManager.Instance;
        sound.IgnoreDuplicateMusic = true; // a scene reload must not stack a second copy on the persistent track
        sound.PlayMusic(clip, BackgroundMusicVolume, loop: true, persist: true, fadeInSeconds: 2f, fadeOutSeconds: 1f);
    }

    public void StartGame(bool tutorial = false)
    {
        if (HasStarted || IsUiPaused)
            return;

        HasStarted = true;
        UIManager.Instance.ClosePanel(UIPanelType.LOGO_PANEL);
        UIManager.Instance.PushPanel(UIPanelType.GAME_PANEL);
        if (GameStarted != null)
            GameStarted.Invoke(tutorial);
        else
            BeginFirstDuel(tutorial);
        DuelChanged?.Invoke();
    }

    /// <summary>Starts the run's first duel, or the practice round when <paramref name="tutorial"/> is set.</summary>
    public void BeginFirstDuel(bool tutorial)
    {
        if (!HasStarted)
            return;

        BeginRound();
        if (tutorial)
            ToggleTutorial();
        DuelChanged?.Invoke();
    }

    /// <summary>Enters a dialogue beat: dice and shop controls stay locked until the next step starts.</summary>
    public void EnterDialoguePhase()
    {
        if (!HasStarted)
            return;

        Phase = ProgressPhase.Dialogue;
        DuelChanged?.Invoke();
    }

    public void SetUiPaused(bool paused)
    {
        if (IsUiPaused == paused)
            return;

        IsUiPaused = paused;
        DuelChanged?.Invoke();
    }

    void ResetTurnState()
    {
        _currentTurn = startingTurn;
        _rollIndexThisTurn = 0;
        RefillRerolls();
        TakeTurnReading();
    }

    /// <summary>The player's turn starts: one DDA reading for this turn's player rolls and Null's turn (spec 5.3.1).</summary>
    void TakeTurnReading() => Duel.BeginPlayerTurn(CurrentDuel, _currentTurn, TotalPoint, OpponentTotal);

    GameDuel Duel => _duel ??= CreateDuel(rollCondition, ddaTuning, this);

    static GameDuel CreateDuel(string condition, DdaTuning dda, UnityEngine.Object context)
    {
        dda ??= new DdaTuning();
        try
        {
            return new GameDuel(RollConditions.Create(string.IsNullOrWhiteSpace(condition) ? "none" : condition.Trim(), dda), dda);
        }
        catch (ArgumentException e)
        {
            Debug.LogError($"GameManager: {e.Message} Using the 'none' roll condition.", context);
            return new GameDuel(RollConditions.Create("none", dda), dda);
        }
    }

    /// <summary>
    /// The player's expected-value engine: sticker modifiers, the scorecard's categories (copied when built) and, with
    /// stickers that pay by rerolls left or the last slot, the situation of recording. Cached; dropped by
    /// <see cref="InvalidatePlayerEngine"/> whenever stickers or the scorecard's categories change.
    /// </summary>
    ExpectedValueEngine PlayerEngine => _playerEngine ??= new ExpectedValueEngine(
        ScoreFunctions.Situational(_scoreEvaluator, _activeYachtPointTypes), AppliedStickers.UsesSituation);

    void InvalidatePlayerEngine() => _playerEngine = null;

    ExpectedValueEngine NullEngine => _nullEngine ??= new ExpectedValueEngine(ScoreFunctions.Plain());

    RollIntent CurrentPlayerIntent() =>
        _scorecard == null ? null : new RollIntent(GameDuel.OpenCategories(_activeYachtPointTypes, _scorecard), PlayerEngine);

    void RefillRerolls()
    {
        _rerollsRemaining = _maxRerollsPerTurn;
        RerollsChanged?.Invoke();
    }

    IReadOnlyList<ICategoryScoreModifier> GetCategoryModifiers()
    {
        return stickerBoard != null ? stickerBoard.Modifiers : Array.Empty<ICategoryScoreModifier>();
    }

    public ScoreResult EvaluateSlotScore(int slotIndex)
    {
        if (!CanUsePlayerControls || _scorecard == null
            || slotIndex < 0 || slotIndex >= _activeYachtPointTypes.Count || slotIndex >= _scorecard.SlotCount
            || IsSlotScored(slotIndex))
            return ScoreResult.Invalid;

        YachtPointEnum category = _activeYachtPointTypes[slotIndex];
        if (category == YachtPointEnum.NONE)
            return ScoreResult.Invalid;

        if (_tutorial.Active)
        {
            if (!_tutorial.CanScore || category != YachtPointEnum.THREES
                || !YachtScoreRules.TryCalculate(category, _topValues, out int practiceScore))
                return ScoreResult.Invalid;
            return new ScoreResult(true, practiceScore, practiceScore);
        }

        var context = new ScoreContext(category, _topValues, _rerollsRemaining,
            _scorecard.IsLastEmptySlot(slotIndex), _activeYachtPointTypes);
        return _scoreEvaluator.Evaluate(context);
    }

    public bool IsSlotScored(int slotIndex)
    {
        return TryGetSlotScore(slotIndex, out _);
    }

    public bool TryGetSlotScore(int slotIndex, out int score)
        => TryReadScore(_scorecard, slotIndex, out score);

    public bool TryGetOpponentSlotScore(int slotIndex, out int score)
        => TryReadScore(_opponentScorecard, slotIndex, out score);

    /// <summary>Dice score of a recorded player slot: what the dice gave before stickers.</summary>
    public bool TryGetSlotDiceScore(int slotIndex, out int diceScore)
    {
        diceScore = 0;
        if (_scorecard == null || slotIndex < 0 || slotIndex >= _scorecard.SlotCount)
            return false;

        int? recorded = _scorecard.GetDiceScore(slotIndex);
        diceScore = recorded.GetValueOrDefault();
        return recorded.HasValue;
    }

    public BonusProgress PlayerBonus => BonusProgress.From(_scorecard);
    public BonusProgress OpponentBonus => BonusProgress.From(_opponentScorecard);

    // The card's slots decide its threshold. Bonus stickers will later pass a relax amount and a multiplier here.
    static void ApplySubtotalBonus(ScorecardState card, IReadOnlyList<YachtPointEnum> categories)
    {
        card?.SetBonus(SubtotalBonusRules.Threshold(categories), SubtotalBonusRules.BonusValue());
    }

    /// <summary>The player's card only: the all-number total multiplier of the applied stickers (Null's stays 1).</summary>
    void ApplyPlayerTotalMultiplier()
    {
        _scorecard?.SetTotalMultiplier(AppliedStickers.TotalMultiplierFor(_activeYachtPointTypes));
    }

    void OnStickersChanged()
    {
        ApplyPlayerTotalMultiplier();
        CategoryScoresChanged?.Invoke();
    }

    public double PlayerTotalMultiplier => _scorecard?.TotalMultiplier ?? 1.0;

    static bool TryReadScore(ScorecardState card, int slotIndex, out int score)
    {
        score = 0;
        if (card == null || slotIndex < 0 || slotIndex >= card.SlotCount)
            return false;

        int? recorded = card.GetScore(slotIndex);
        score = recorded.GetValueOrDefault();
        return recorded.HasValue;
    }

    public bool TryCommitSlotScore(int slotIndex)
    {
        if (!CanUsePlayerControls)
            return false;

        if (_scorecard == null || slotIndex < 0 || slotIndex >= _activeYachtPointTypes.Count
            || IsSlotScored(slotIndex))
            return false;

        YachtPointEnum category = _activeYachtPointTypes[slotIndex];
        if (category == YachtPointEnum.NONE)
            return false;

        ScoreResult result = EvaluateSlotScore(slotIndex);
        if (!result.IsValid)
            return false;
        if (_tutorial.Active)
        {
            _tutorial.FinishScore();
            CloseScorecards();
            ClearAllDiceAndTopValues();
            DuelChanged?.Invoke();
            return true;
        }

        int bonusBefore = _scorecard.Bonus;
        if (!_scorecard.TryRecord(slotIndex, result.DisplayScore, result.BaseScore))
            return false;

        _playLog?.WriteTurn(new TurnLogEntry(CurrentLogContext(), RollActor.Player, slotIndex,
            YachtScoreRules.GetLogName(category), result.DisplayScore, result.BaseScore,
            Math.Max(0, _rollIndexThisTurn - 1), _scorecard.Bonus - bonusBefore));
        Phase = ProgressPhase.OpponentTurn;
        CategoryScoresChanged?.Invoke();
        StartCoroutine(PlayOpponentTurn());
        return true;
    }

    IEnumerator PlayOpponentTurn()
    {
        OpponentLastPlayInfo = default;
        CloseScorecards();
        ClearAllDiceAndTopValues();
        DuelChanged?.Invoke();

        List<int[]> diceFaceValues = FaceArrays(_opponentTemplates);

        // On the reading taken when the player's turn started, not the totals after the player scored (spec 5.3.1).
        // Planned off the main thread (a Veteran turn takes a visible fraction of a second); the result is the same
        // as the synchronous plan. During OpponentTurn nothing else uses the Null engine, the opponent stream or the
        // resolver: player controls and forfeit need Phase Playing, and resets wait for the task (JoinNullPlan).
        var rolls = new List<RollResolution>();
        NullTurnResult plan = null;
        int generation = _nullPlanGeneration;
        System.Threading.Tasks.Task<NullTurnResult> task = null;
        try
        {
            task = Duel.PlanNullTurnAsync(diceFaceValues, OpponentCategories, _opponentScorecard,
                _opponentBand.RerollsPerTurn, _opponentBand.Epsilon, NullEngine, _opponentRollRandom, rolls);
            _nullPlanTask = task;
        }
        catch (Exception e)
        {
            Debug.LogException(e, this);
        }

        if (task != null)
        {
            yield return new WaitUntil(() => task.IsCompleted);
            if (ReferenceEquals(_nullPlanTask, task))
                _nullPlanTask = null;
            // The duel or run was reset (or this object went away) while the plan ran: drop the stale result.
            if (this == null || generation != _nullPlanGeneration || Phase != ProgressPhase.OpponentTurn)
            {
                _ = task.Exception;
                yield break;
            }

            if (task.Status == System.Threading.Tasks.TaskStatus.RanToCompletion)
                plan = task.Result;
            else if (task.Exception != null)
                Debug.LogException(task.Exception.GetBaseException(), this);
        }

        if (plan == null)
        {
            InterruptDuel("Null's turn could not be planned.");
            yield break;
        }

        int[] selectedFaces = plan.Faces;
        if (diceTray == null || diceTray.SpawnDiceFromTemplates(_opponentTemplates).Count != selectedFaces.Length
            || !diceTray.TryRollDice(quick: true, selectedFaces: selectedFaces))
        {
            InterruptDuel("Could not roll Null's configured dice.");
            yield break;
        }

        for (int i = 0; i < rolls.Count; i++)
        {
            LastRoll = rolls[i];
            _playLog?.WriteRoll(CurrentLogContext(), i, rolls[i], Duel.Start.Dda);
            RollResolved?.Invoke(rolls[i]);
        }

        EventManager.Instance.TriggerEvent(GameProgressEventType.DICE_ROLLED);
        yield return new WaitUntil(() => _topValues.Count == selectedFaces.Length);

        if (!RecordOpponentScore(plan))
        {
            InterruptDuel("Null has no valid unrecorded category.");
            yield break;
        }

        DuelChanged?.Invoke();
        yield return new WaitForSeconds(OpponentResultSeconds);

        bool roundComplete = _scorecard.IsComplete;
        EndTurn(roundComplete);
        if (roundComplete)
        {
            int comparison = TotalPoint.CompareTo(OpponentTotal);
            CompleteRound(comparison > 0 ? DuelOutcome.Win
                : comparison == 0 ? DuelOutcome.Tie : DuelOutcome.Loss);
        }
        else
        {
            Phase = ProgressPhase.Playing;
            if (_currentTurn == startingTurn + 1)
                GameMasterDialogue.TryReact("opponent_scores");
            DuelChanged?.Invoke();
        }
    }

    /// <summary>Records Null's turn from the faces that settled (= the planned faces), in the slot the plan chose.</summary>
    bool RecordOpponentScore(NullTurnResult plan)
    {
        if (_opponentScorecard == null || _opponentScorecard.IsComplete)
            return false;

        SlotChoice choice = NullEngine.ChooseSlot(OpponentCategories, _opponentScorecard, _topValues);
        Debug.Assert(choice.Slot == plan.Slot,
            $"GameManager: Null's settled faces chose slot {choice.Slot}, the plan chose {plan.Slot}.", this);
        int slot = choice.Slot;
        int score = choice.Score;
        int bonusBefore = _opponentScorecard.Bonus;
        if (slot < 0 || !_opponentScorecard.TryRecord(slot, score))
            return false;

        _nullDecisions += plan.Decisions;
        _nullSubOptimal += plan.SubOptimalDecisions;
        _nullEvLoss += plan.EvLoss;
        _playLog?.WriteTurn(new TurnLogEntry(CurrentLogContext(), RollActor.Opponent, slot,
            YachtScoreRules.GetLogName(OpponentCategories[slot]),
            score, score, plan.RerollsUsed, plan.Decisions, plan.SubOptimalDecisions, plan.EvLoss,
            _opponentScorecard.Bonus - bonusBefore));
        OpponentLastPlayInfo = new OpponentPlayInfo(true, _topValues.ToArray(), OpponentCategories[slot], score,
            plan.RerollsUsed);
        return true;
    }

    public void ForfeitRun()
    {
        if (CanForfeit)
            CompleteRound(DuelOutcome.Loss, forfeit: true);
    }

    /// <summary>Face values of each die, in order; the input shape <see cref="RollResolver"/> expects.</summary>
    static List<int[]> FaceArrays(IReadOnlyList<Die> dice)
    {
        var faceArrays = new List<int[]>(dice.Count);
        foreach (Die die in dice)
        {
            var values = new int[die.FaceCount];
            for (int f = 0; f < values.Length; f++)
                values[f] = die.GetFaceValue(f);
            faceArrays.Add(values);
        }
        return faceArrays;
    }

    void InterruptDuel(string reason)
    {
        Debug.LogError(reason, this);
        CompleteRound(DuelOutcome.Interrupted);
    }

    LogContext CurrentLogContext() =>
        new LogContext(RunSeed, RollCondition, CurrentDuel, CurrentAttempt, _currentTurn);

    void CompleteRound(DuelOutcome outcome, bool forfeit = false)
    {
        if (!_tutorial.Active)
        {
            string outcomeName = outcome switch
            {
                DuelOutcome.Win => PlayLogOutcome.Win,
                DuelOutcome.Tie => PlayLogOutcome.Tie,
                DuelOutcome.Loss => forfeit ? PlayLogOutcome.Forfeit : PlayLogOutcome.Loss,
                _ => PlayLogOutcome.Interrupted
            };
            WriteDuelLog(outcomeName);
            _runEndReason = PlayLogOutcome.RunEndReason(outcomeName);
        }

        Phase = ProgressPhase.RoundResult;
        Outcome = outcome;
        LastDuelForfeit = forfeit;
        LastDuelNumber = CurrentDuel;
        LastDuelAttempt = CurrentAttempt;
        ClearAllDiceAndTopValues();

        if (outcome == DuelOutcome.Win)
        {
            _totalGamePoint += TotalPoint;
            Growth.AwardCredits(StickerEffects.ScaleCredits(TotalPoint, AppliedStickers.CreditGainPercent));
            TotalGamePointChanged?.Invoke();
            _run.RecordWin();
        }

        DuelChanged?.Invoke();
        EventManager.Instance.TriggerEvent(GameProgressEventType.LOOP_ENDED);
        OpenScorecards();
        if (RoundCompleted != null)
            RoundCompleted.Invoke();
        else
            ContinueWithoutDirector();
    }

    /// <summary>No PlayLoopDirector in the scene: go straight to the next step, without dialogue.</summary>
    void ContinueWithoutDirector()
    {
        CloseScorecards();
        if (Outcome != DuelOutcome.Interrupted)
            _fallbackInterrupts = 0;
        switch (Outcome)
        {
            case DuelOutcome.Win:
                if (RunCleared)
                    StartNewRun();
                else
                    EnterShop();
                break;
            case DuelOutcome.Tie:
                StartRematch();
                break;
            case DuelOutcome.Interrupted:
                // A second interrupted duel in a row would only fail again: stop instead of looping.
                if (_fallbackInterrupts++ > 0)
                {
                    Debug.LogError("GameManager: the duel was interrupted again right after a new run; stopping.", this);
                    break;
                }
                StartNewRun();
                break;
            default:
                StartNewRun();
                break;
        }
    }

    /// <summary>Opens the shop after a won duel that did not clear the run.</summary>
    public void EnterShop()
    {
        if (!HasStarted)
            return;

        Phase = ProgressPhase.Shop;
        // Prices start at the bottom of each ladder; every ShopFreeReprint sticker is one free use per machine.
        _shop?.BeginVisit(AppliedStickers.ExtraFreeReprints, AppliedStickers.ShopDiscounts);
        GachaOffersChanged?.Invoke();
        StickerPrinterChanged?.Invoke();
        ShopChanged?.Invoke();
        UIManager.Instance?.PushPanel(UIPanelType.SHOP_PANEL);
        DuelChanged?.Invoke();
    }

    /// <summary>Replays a tied duel against the same opponent band.</summary>
    public void StartRematch()
    {
        if (!HasStarted)
            return;

        _run.RecordTie();
        BeginRound(keepOpponentProfile: true);
    }

    void WriteDuelLog(string outcome) =>
        _playLog?.WriteDuel(new DuelLogEntry(CurrentLogContext(), _opponentBand?.DisplayName,
            _opponentTargetScore, TotalPoint, OpponentTotal, outcome, _nullDecisions, _nullSubOptimal, _nullEvLoss,
            _scorecard?.TotalBeforeMultiplier ?? 0));

    void WriteRunLog(string endReason) =>
        _playLog?.WriteRun(new RunLogEntry(RunSeed, RollCondition, CurrentDuel, RunCleared, _totalGamePoint,
            endReason));

    /// <summary>Logs the ended run and starts a new one at its first duel.</summary>
    public void StartNewRun()
    {
        if (!HasStarted)
            return;

        WriteRunLog(_runEndReason);
        ResetPlayerDice();
        ResetGameProgress();
        YachtPointTypesChanged?.Invoke();
        TotalGamePointChanged?.Invoke();
        BeginRound();
    }

    /// <summary>Starts the next duel of the run (after the shop).</summary>
    public void StartNextDuel()
    {
        if (!HasStarted)
            return;

        BeginRound();
    }

    /// <summary>Leaves the shop: ends the visit, closes the shop panels, then raises <see cref="ShopFinished"/>.</summary>
    public void FinishShop()
    {
        if (!CanUseShop)
            return;

        // Strips and rejections go before ShopFinished hands over; pity and strategy weights stay for the run.
        _shop?.EndVisit();
        GachaOffersChanged?.Invoke();
        StickerPrinterChanged?.Invoke();
        ShopChanged?.Invoke();
        UIManager.Instance?.CloseAllShopPanels();
        if (ShopFinished != null)
            ShopFinished.Invoke();
        else
            StartNextDuel();
    }

    /// <summary>Writes one dialogue.csv row (a played or skipped dialogue beat).</summary>
    public void LogDialogue(DialogueLogEntry e) => _playLog?.WriteDialogue(e);

    /// <summary>
    /// Waits for a Null plan still running on its worker (only when a duel or run is reset mid-plan) and makes its
    /// result stale, so the reset never shares the Null engine, the opponent stream or the resolver with it.
    /// </summary>
    void JoinNullPlan()
    {
        _nullPlanGeneration++;
        System.Threading.Tasks.Task<NullTurnResult> task = _nullPlanTask;
        _nullPlanTask = null;
        if (task == null || task.IsCompleted)
            return;
        try
        {
            task.Wait();
        }
        catch (AggregateException)
        {
            // A stale plan's failure does not matter; the coroutine that started it drops it.
        }
    }

    void BeginRound(bool keepOpponentProfile = false)
    {
        JoinNullPlan();
        if (!keepOpponentProfile)
        {
            CurrentDuel = _run.CurrentDuel;
            if (!SelectOpponentProfile())
            {
                InterruptDuel("Null score profile needs a valid weighted band whose dice groups add up to its dice count and a category for each turn.");
                return;
            }
        }

        Phase = ProgressPhase.Playing;
        Outcome = DuelOutcome.None;
        OpponentLastPlayInfo = default;
        _scorecard?.Reset();
        _opponentScorecard?.Reset();
        // Stickers may have changed in the shop: the player's engine scores with the current ones.
        InvalidatePlayerEngine();
        _nullDecisions = 0;
        _nullSubOptimal = 0;
        _nullEvLoss = 0;
        ResetTurnState();
        CategoryScoresChanged?.Invoke();
        DuelChanged?.Invoke();
        EventManager.Instance.TriggerEvent(GameProgressEventType.GAME_RESTARTED);
    }

    bool SelectOpponentProfile()
    {
        if (gameMasterScoreProfile == null || !gameMasterScoreProfile.TrySelectBand(
            _profileRandom, _activeYachtPointTypes.Count, CurrentDuel, out _opponentBand))
            return false;

        _opponentCategories.Clear();
        _opponentCategories.AddRange(_opponentBand.Categories);
        _opponentScorecard = new ScorecardState(_opponentCategories.Count);
        ApplySubtotalBonus(_opponentScorecard, _opponentCategories);
        int min = _opponentBand.MinTargetScore;
        int max = _opponentBand.MaxTargetScore;
        _opponentTargetScore = min + (int)(_profileRandom.NextDouble() * ((long)max - min + 1));
        _opponentBand.CopyDiceTo(_opponentTemplates);
        diceTray?.PrewarmDice(_opponentTemplates);

        var diceGroups = _opponentTemplates.GroupBy(die => die.FaceCount)
            .Select(group => (group.Count(), group.Key)).ToList();
        OpponentProfile = new OpponentProfileInfo(_opponentBand.LocalizationKey, diceGroups, _opponentBand.RerollsPerTurn);
        return true;
    }

    public void OpenScorecards()
    {
        if (!HasStarted || IsUiPaused)
            return;

        var ui = UIManager.Instance;
        if (!ui.IsPanelOpen(UIPanelType.YACHT_PANEL))
            ui.PushPanel(UIPanelType.YACHT_PANEL);
        if (!ui.IsPanelOpen(UIPanelType.OPPONENT_SCORE_PANEL))
            ui.PushPanel(UIPanelType.OPPONENT_SCORE_PANEL);
    }

    public void CloseScorecards()
    {
        var ui = UIManager.Instance;
        if (ui.IsPanelOpen(UIPanelType.OPPONENT_SCORE_PANEL))
            ui.ClosePanel(UIPanelType.OPPONENT_SCORE_PANEL);
        if (ui.IsPanelOpen(UIPanelType.YACHT_PANEL))
            ui.ClosePanel(UIPanelType.YACHT_PANEL);
    }

    void ClearAllDiceAndTopValues()
    {
        if (diceTray != null)
            diceTray.ClearAllDice();

        RefreshTopValues();
    }

    void EndTurn(bool roundComplete)
    {
        if (!roundComplete)
        {
            _currentTurn++;
            _rollIndexThisTurn = 0;
            RefillRerolls();
            ClearAllDiceAndTopValues();
            TakeTurnReading();
        }

        EventManager.Instance.TriggerEvent(GameProgressEventType.TURN_ENDED);
    }

    int GetTotalPoint()
    {
        return _scorecard?.Total ?? 0;
    }

    void OnEnable()
    {
        if (instance == null)
            instance = this;
        Die.SettleStateChanged += HandleDieSettleStateChanged;
    }

    void OnDisable()
    {
        Die.SettleStateChanged -= HandleDieSettleStateChanged;
    }

    /// <summary>Closes the current play log before a confirmed main-menu return reloads this scene.</summary>
    public void EndSessionForMainMenu() => ClosePlayLog();

    void OnApplicationQuit() => ClosePlayLog();

    void ClosePlayLog()
    {
        if (instance != this || _quitLogged)
            return;

        _quitLogged = true;
        if (HasStarted && !_tutorial.Active)
        {
            bool inDuelPhase = Phase == ProgressPhase.Playing || Phase == ProgressPhase.OpponentTurn;
            if (PlayLogOutcome.DuelInProgressOnQuit(inDuelPhase, _scorecard?.RecordedCount ?? 0,
                    _opponentScorecard?.RecordedCount ?? 0, _rollIndexThisTurn))
                WriteDuelLog(PlayLogOutcome.Quit);
            // On a result screen that already ended the run (loss, forfeit, interrupted, clear), keep that reason.
            bool runAlreadyEnded = Phase == ProgressPhase.RoundResult
                && (Outcome == DuelOutcome.Loss || Outcome == DuelOutcome.Interrupted
                    || (Outcome == DuelOutcome.Win && RunCleared));
            WriteRunLog(runAlreadyEnded ? _runEndReason : PlayLogOutcome.Quit);
        }

        // Quitting in the shop leaves the visit open; end it so its last uses are logged.
        _shop?.EndVisit();

        _playLog?.Dispose();
        _playLog = null;
    }

    void OnDestroy()
    {
        if (instance != this)
            return;

        _playLog?.Dispose();
        _playLog = null;
        instance = null;
    }

    void HandleDieSettleStateChanged(Die die)
    {
        if (!IsTrackedDie(die))
            return;

        RefreshTopValues();
    }

    bool IsTrackedDie(Die die)
    {
        if (diceTray == null || die == null || die.IsTemplate)
            return false;

        diceTray.SyncActiveDice();
        foreach (Die trackedDie in diceTray.Dice)
        {
            if (trackedDie == die)
                return true;
        }

        return false;
    }

    public void RefreshTopValues()
    {
        _topValues.Clear();

        if (diceTray == null)
            return;

        diceTray.SyncActiveDice();
        foreach (Die die in diceTray.Dice)
        {
            if (die == null)
                continue;
            if (!die.IsSettled)
            {
                _topValues.Clear();
                break;
            }
            _topValues.Add(die.TopValue);
        }

        bool practiceAdvanced = _tutorial.SettleRoll(_topValues.Count);
        TopValuesChanged?.Invoke();
        if (practiceAdvanced)
            DuelChanged?.Invoke();
    }

    void Update()
    {
        if (!HasStarted || IsUiPaused || GameMasterDialogue.IsBlocking)
            return;

        if (WasShiftPressedThisFrame())
            ToggleScorecards();

        if (Phase == ProgressPhase.Playing && WasSpacePressedThisFrame())
            RollDice();
    }

    void ToggleScorecards()
    {
        if (Phase == ProgressPhase.Shop || Phase == ProgressPhase.Dialogue || (_tutorial.Active && !_tutorial.CanScore))
            return;

        var ui = UIManager.Instance;
        if (ui.IsPanelOpen(UIPanelType.YACHT_PANEL) && ui.IsPanelOpen(UIPanelType.OPPONENT_SCORE_PANEL))
            CloseScorecards();
        else
            OpenScorecards();
    }

    /// <summary>Whether RollDice would roll right now. Space and the roll button both go through this.</summary>
    public bool CanRollDice => CanUsePlayerControls && (!_tutorial.Active || _tutorial.CanRoll) && _rerollsRemaining > 0;

    public void RollDice()
    {
        if (!CanRollDice)
            return;

        if (diceTray == null)
        {
            Debug.LogWarning("GameManager: assign DiceTray in the Inspector.");
            return;
        }

        if (TemplateDice.Count == 0)
        {
            Debug.LogWarning("GameManager: assign template Die objects from DieStaging.");
            return;
        }

        diceTray.SyncActiveDice();
        bool hasActiveDice = diceTray.HasActiveDice;
        if (!hasActiveDice)
            diceTray.SpawnDiceFromTemplates(TemplateDice);

        IReadOnlyList<int> selectedFaces;
        RollResolution resolution = null;
        if (_tutorial.Active)
        {
            selectedFaces = _tutorial.GetSelectedFaces(diceTray.Dice);
        }
        else if (diceTray.TryCollectRollingDice(_rollingDice, _fixedRollValues))
        {
            // Rolls left including this one, on the reading taken when this turn started.
            resolution = Duel.ResolvePlayerRoll(FaceArrays(_rollingDice), _fixedRollValues.ToArray(), _rerollsRemaining,
                CurrentPlayerIntent(), _playerRollRandom);
            selectedFaces = resolution.FaceIndices;
        }
        else
        {
            selectedFaces = null;
        }

        if (selectedFaces == null || !diceTray.TryRollDice(reroll: hasActiveDice, selectedFaces: selectedFaces))
        {
            if (!hasActiveDice)
                diceTray.ClearSpawnedDice();
            return;
        }

        if (_tutorial.Active)
            _tutorial.StartRoll();
        if (resolution != null)
        {
            _rollIndexThisTurn++;
            LastRoll = resolution;
            _playLog?.WriteRoll(CurrentLogContext(), _rollIndexThisTurn - 1, resolution, Duel.Start.Dda);
            RollResolved?.Invoke(resolution);
        }
        RefreshTopValues();
        _rerollsRemaining--;
        RerollsChanged?.Invoke();
        EventManager.Instance.TriggerEvent(GameProgressEventType.DICE_ROLLED);
        if (_tutorial.Active)
            DuelChanged?.Invoke();
    }

    static bool WasShiftPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null)
            return false;

        return Keyboard.current.leftShiftKey.wasPressedThisFrame
            || Keyboard.current.rightShiftKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift);
#endif
    }

    static bool WasSpacePressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }
}
