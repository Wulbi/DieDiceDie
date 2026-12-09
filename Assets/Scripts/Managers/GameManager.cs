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
    System.Random _stickerRandom;
    StickerPrinterState _stickerPrinter;
    readonly List<YachtPointEnum> _pencilOffers = new();
    readonly List<DieKind> _gachaOffers = new();
    // Roll condition, DDA reading of the current turn and Null's planner (built in Awake from rollCondition).
    GameDuel _duel;
    ExpectedValueEngine _playerEngine;
    ExpectedValueEngine _nullEngine;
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
    DieData[] _originalTemplateData;
    // Scene templates the run starts with; the shop can swap them out or add more until the next run.
    Die[] _originalTemplates = Array.Empty<Die>();
    readonly List<Die> _playerDice = new(ShopTuning.MaxPlayerDice);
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

    /// <summary>Starting dice of every run; the live list is <see cref="TemplateDice"/>.</summary>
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
    readonly ShopVisitState _shopVisit = new();

    /// <summary>The player's dice this run (templates under DieStaging), in tray order.</summary>
    public IReadOnlyList<Die> TemplateDice => _playerDice;
    public int TemplateDieCount => _playerDice.Count;
    /// <summary>Largest face count among the player's dice (6 for the starting five D6).</summary>
    public int MaxPlayerFace => PlayerDiceRules.MaxFace(_playerDice.Where(die => die != null).Select(die => die.FaceCount));
    public event Action PlayerDiceChanged;
    public DiceTray Tray => diceTray;
    public StickerBoard Stickers => stickerBoard;
    public StickerTuning StickerTuning => stickerTuning;
    /// <summary>The sticker strip printed this shop visit (empty until the printer is opened).</summary>
    public IReadOnlyList<StickerId> StickerStrip => _stickerPrinter.Strip;
    public bool StickerPicked => _stickerPrinter.Picked;
    /// <summary>Cost of the next sticker reprint; 0 while free reprints remain.</summary>
    public int NextStickerReprintCost => _stickerPrinter.NextReprintCost;
    public bool CanReprintStickers => CanUseShop && _stickerPrinter.CanReprint(Growth.Credits);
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
        && _maxRerollsPerTurn >= 2 && _tutorial.CanUseTemplates(_playerDice);
    public IReadOnlyList<YachtPointEnum> YachtPointTypes => _activeYachtPointTypes;
    /// <summary>Categories the pencil shop offers this visit (drawn once on entering the shop).</summary>
    public IReadOnlyList<YachtPointEnum> PencilOffers => _pencilOffers;
    bool CanUseShop => HasStarted && !IsUiPaused
        && Phase == ProgressPhase.Shop && !GameMasterDialogue.IsBlocking;
    public ShopVisitState ShopVisit => _shopVisit;
    /// <summary>Dice the gacha offers this visit (empty until rolled).</summary>
    public IReadOnlyList<DieKind> GachaOffers => _gachaOffers;
    public event Action GachaOffersChanged;
    public bool CanUseShopAction(ShopAction a) => CanUseShop && !_shopVisit.IsUsed(a);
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

        _originalTemplates = templateDice != null ? (Die[])templateDice.Clone() : Array.Empty<Die>();
        _playerDice.Clear();
        _playerDice.AddRange(_originalTemplates);

        if (stickerBoard == null)
            stickerBoard = FindAnyObjectByType<StickerBoard>();
        stickerBoard?.Configure(stickerTuning);
        _stickerPrinter = new StickerPrinterState(stickerTuning);
        _stickerPrinter.PrintResolved += WriteStickerPrintLog;

        _scoreEvaluator = new YachtScoreEvaluator(GetCategoryModifiers);
        _duel = CreateDuel(rollCondition, ddaTuning, this);
        _run = new RunProgress(duelsPerRun);
        ResetGameProgress();
    }

    void ResetGameProgress()
    {
        // Before the seed and duel change, so a still-open visit logs its last print under the old run.
        _stickerPrinter.ResetRun();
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
        _stickerRandom = new System.Random(runRandom.Next());
        stickerBoard?.Reset();
        _pencilOffers.Clear();
        ClearGachaOffers();
        _maxRerollsPerTurn = ComputeMaxRerolls();
        _shopVisit.Reset();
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
    }

    public bool TryWriteNumberCategory(int slotIndex, int number)
    {
        if (!CanUseShopAction(ShopAction.NumberPencil))
            return false;

        if (slotIndex < 0 || slotIndex >= _activeYachtPointTypes.Count)
            return false;

        // Refused only when the slot already holds this number; other slots may hold it too.
        if (!PencilRules.CanWriteNumber(_activeYachtPointTypes, slotIndex, number, MaxPlayerFace))
            return false;

        YachtPointEnum category = YachtScoreRules.NumberCategory(number);

        if (!_shopVisit.TryUse(ShopAction.NumberPencil))
            return false;

        YachtPointEnum previous = _activeYachtPointTypes[slotIndex];
        _activeYachtPointTypes[slotIndex] = category;
        WriteShopLog("pencil_number", slotIndex.ToString(), YachtScoreRules.GetLogName(previous),
            YachtScoreRules.GetLogName(category));
        YachtPointTypesChanged?.Invoke();
        return true;
    }

    public bool TryReplaceYachtPointType(int slotIndex, YachtPointEnum newType)
    {
        if (!CanUseShopAction(ShopAction.SpecialPencil))
            return false;

        if (slotIndex < 0 || slotIndex >= _activeYachtPointTypes.Count)
            return false;

        if (newType == YachtPointEnum.NONE || !_pencilOffers.Contains(newType))
            return false;

        if (_activeYachtPointTypes[slotIndex] == newType)
            return false;

        if (!_shopVisit.TryUse(ShopAction.SpecialPencil))
            return false;

        YachtPointEnum previousType = _activeYachtPointTypes[slotIndex];
        _activeYachtPointTypes[slotIndex] = newType;
        WriteShopLog("pencil_special", slotIndex.ToString(), YachtScoreRules.GetLogName(previousType),
            YachtScoreRules.GetLogName(newType));
        YachtPointTypesChanged?.Invoke();
        return true;
    }

    int ComputeMaxRerolls() =>
        startingRerolls + (stickerBoard != null ? stickerBoard.Count(StickerEffect.DiceReroll) : 0);

    StrategyProfile CurrentStickerProfile() =>
        StrategyProfile.Evaluate(_activeYachtPointTypes,
            (IReadOnlyList<YachtPointEnum>)yachtPointTypes ?? Array.Empty<YachtPointEnum>(), stickerTuning);

    IReadOnlyList<StickerId> CurrentStickerPool() => StickerCatalog.PoolFor(MaxPlayerFace, _activeYachtPointTypes);

    /// <summary>Opens the sticker printer for this shop visit; the first open prints the strip, later opens show the same strip.</summary>
    public bool TryOpenStickerPrinter()
    {
        if (!CanUseShop || !_stickerPrinter.VisitOpen)
            return false;

        if (_stickerPrinter.EnsureFirstPrint(CurrentStickerProfile(), _stickerRandom, CurrentStickerPool()))
            StickerPrinterChanged?.Invoke();
        return true;
    }

    public bool TryReprintStickers()
    {
        if (!CanUseShop
            || !_stickerPrinter.TryReprint(CurrentStickerProfile(), Growth.Credits, _stickerRandom, out int cost, CurrentStickerPool()))
            return false;

        if (cost > 0 && !Growth.TrySpendCredits(cost))
            Debug.LogError($"GameManager: sticker reprint cost {cost} could not be spent from {Growth.Credits} credits.", this);
        StickerPrinterChanged?.Invoke();
        return true;
    }

    public bool TryPickSticker(int index)
    {
        if (!CanUseShop || !_stickerPrinter.TryPick(index, out StickerId id))
            return false;

        stickerBoard?.Apply(id);
        _maxRerollsPerTurn = ComputeMaxRerolls();
        RefillRerolls();
        StickerPrinterChanged?.Invoke();
        return true;
    }

    /// <summary>Must not throw: StickerPrinterState raises PrintResolved mid-update.</summary>
    void WriteStickerPrintLog(StickerPrintOutcome outcome)
    {
        try
        {
            StickerPrint print = outcome.Print;
            bool picked = outcome.PickedIndex >= 0 && outcome.PickedIndex < print.Shown.Count;
            _playLog?.WriteStickerPrint(new StickerPrintLogEntry(RunSeed, stickerTuning.ConditionName, CurrentDuel,
                outcome.VisitPrintIndex, outcome.Paid, outcome.Cost, outcome.PityBefore, print.Profile.Describe(),
                print.Shown.Select(id => id.Key).ToArray(), print.BaseProbs, print.FinalProbs,
                print.TopProbBase, print.TopProbFinal, print.StrategyProbBase, print.StrategyProbFinal,
                print.Modules?.ToArray() ?? Array.Empty<string>(),
                picked ? print.Shown[outcome.PickedIndex].Key : string.Empty,
                picked ? outcome.PickedTier.ToString().ToLowerInvariant() : string.Empty));
        }
        catch (Exception e)
        {
            Debug.LogException(e, this);
        }
    }

    public Die GetTemplateDie(int dieIndex)
    {
        if (dieIndex < 0 || dieIndex >= _playerDice.Count)
            return null;

        return _playerDice[dieIndex];
    }

    public bool CanAddPlayerDie(DieKind kind) =>
        CanUseShop && PlayerDiceRules.CanAdd(_playerDice.Count) && CanCreatePlayerDie(kind);

    public bool CanReplacePlayerDie(int index, DieKind kind) =>
        CanUseShop && PlayerDiceRules.CanReplace(_playerDice.Count, index) && CanCreatePlayerDie(kind);

    /// <summary>Adds a die of <paramref name="kind"/> (faces 1..N) to the end of the player's dice.</summary>
    bool TryAddPlayerDie(DieKind kind)
    {
        if (!CanAddPlayerDie(kind))
            return false;

        _playerDice.Add(CreatePlayerDie(kind));
        diceTray.PrewarmDice(_playerDice);
        PlayerDiceChanged?.Invoke();
        return true;
    }

    /// <summary>Swaps the die at <paramref name="index"/> for a fresh <paramref name="kind"/>; the count stays.</summary>
    bool TryReplacePlayerDie(int index, DieKind kind)
    {
        if (!CanReplacePlayerDie(index, kind))
            return false;

        Die replaced = _playerDice[index];
        _playerDice[index] = CreatePlayerDie(kind);
        RetirePlayerDie(replaced);
        diceTray.PrewarmDice(_playerDice);
        PlayerDiceChanged?.Invoke();
        return true;
    }

    void ClearGachaOffers()
    {
        if (_gachaOffers.Count == 0)
            return;
        _gachaOffers.Clear();
        GachaOffersChanged?.Invoke();
    }

    /// <summary>Draws this visit's gacha offers once; later calls keep the same offers.</summary>
    public bool TryRollGacha()
    {
        if (_gachaOffers.Count > 0)
            return true;
        if (!CanUseShopAction(ShopAction.Gacha) || _shopRandom == null)
            return false;

        _gachaOffers.AddRange(GachaRoller.Roll(_shopRandom));
        WriteShopLog("gacha_offer", string.Join(";", _gachaOffers), string.Empty, string.Empty);
        GachaOffersChanged?.Invoke();
        return true;
    }

    /// <summary>Takes one gacha offer: replaceIndex -1 adds it, otherwise replaces that die. Uses the visit's gacha action.</summary>
    public bool TryTakeGachaDie(int offerIndex, int replaceIndex = -1)
    {
        if (offerIndex < 0 || offerIndex >= _gachaOffers.Count || !CanUseShopAction(ShopAction.Gacha))
            return false;

        DieKind kind = _gachaOffers[offerIndex];
        bool canApply = replaceIndex < 0 ? CanAddPlayerDie(kind) : CanReplacePlayerDie(replaceIndex, kind);
        if (!canApply || !_shopVisit.TryUse(ShopAction.Gacha))
            return false;

        string before = string.Empty;
        if (replaceIndex >= 0)
        {
            Die replaced = GetTemplateDie(replaceIndex);
            before = replaced != null ? ((DieKind)replaced.FaceCount).ToString() : string.Empty;
        }

        bool applied = replaceIndex < 0 ? TryAddPlayerDie(kind) : TryReplacePlayerDie(replaceIndex, kind);
        if (applied)
            WriteShopLog("gacha_take", replaceIndex < 0 ? "add" : "replace:" + replaceIndex, before, kind.ToString());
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

    void RetirePlayerDie(Die die)
    {
        if (die == null)
            return;

        // The scene's starting dice come back next run; shop-made dice do not.
        if (Array.IndexOf(_originalTemplates, die) >= 0)
            die.gameObject.SetActive(false);
        else
            Destroy(die.gameObject);
    }

    void ResetPlayerDice()
    {
        foreach (Die die in _playerDice)
        {
            if (die != null && Array.IndexOf(_originalTemplates, die) < 0)
                Destroy(die.gameObject);
        }

        _playerDice.Clear();
        _playerDice.AddRange(_originalTemplates);
        for (int i = 0; i < _originalTemplates.Length; i++)
        {
            Die die = _originalTemplates[i];
            if (die == null)
                continue;
            die.gameObject.SetActive(true);
            if (_originalTemplateData != null && i < _originalTemplateData.Length)
                die.ApplyFrom(_originalTemplateData[i]);
        }

        diceTray?.PrewarmDice(_playerDice);
        PlayerDiceChanged?.Invoke();
    }

    public bool TrySetTemplateDieFaceValue(int dieIndex, int faceIndex, int value)
    {
        if (!CanUseShopAction(ShopAction.FacePencil))
            return false;

        Die die = GetTemplateDie(dieIndex);
        if (die == null)
            return false;

        if (faceIndex < 0 || faceIndex >= die.FaceCount)
            return false;

        if (!PencilRules.IsValidFaceValue(value, die.FaceCount))
            return false;

        if (die.GetFaceValue(faceIndex) == value)
            return false;

        if (!_shopVisit.TryUse(ShopAction.FacePencil))
            return false;

        int oldValue = die.GetFaceValue(faceIndex);
        die.SetFaceValue(faceIndex, value);
        WriteShopLog("pencil_face", $"die:{dieIndex};face:{faceIndex}", oldValue.ToString(), value.ToString());
        PlayerDiceChanged?.Invoke();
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
        _originalTemplateData = new DieData[_originalTemplates.Length];
        for (int i = 0; i < _originalTemplates.Length; i++)
            _originalTemplateData[i] = _originalTemplates[i]?.ToData();

        if (diceTray != null)
            diceTray.PrewarmDice(_playerDice);

        _playLog = new PlayLogWriter(System.IO.Path.Combine(Application.persistentDataPath, "PlayLogs",
            DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", System.Globalization.CultureInfo.InvariantCulture)));

        UIManager.Instance.PushPanel(UIPanelType.LOGO_PANEL);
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

    /// <summary>The player's expected-value engine (sticker modifiers included); rebuilt each duel as stickers change in the shop.</summary>
    ExpectedValueEngine PlayerEngine => _playerEngine ??= new ExpectedValueEngine(ScoreFunctions.From(_scoreEvaluator));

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

    public ScoreResult EvaluateCategoryScore(YachtPointEnum category)
    {
        if (!CanUsePlayerControls)
            return ScoreResult.Invalid;

        if (_tutorial.Active)
        {
            if (!_tutorial.CanScore || category != YachtPointEnum.THREES
                || !YachtScoreRules.TryCalculate(category, _topValues, out int practiceScore))
                return ScoreResult.Invalid;
            return new ScoreResult(true, practiceScore, practiceScore);
        }

        var context = new ScoreContext(category, _topValues);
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

        ScoreResult result = EvaluateCategoryScore(category);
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

        if (!_scorecard.TryRecord(slotIndex, result.DisplayScore))
            return false;

        _playLog?.WriteTurn(new TurnLogEntry(CurrentLogContext(), RollActor.Player, slotIndex,
            YachtScoreRules.GetLogName(category), result.DisplayScore, result.BaseScore,
            Math.Max(0, _rollIndexThisTurn - 1)));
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
        var rolls = new List<RollResolution>();
        NullTurnResult plan;
        try
        {
            plan = Duel.PlanNullTurn(diceFaceValues, OpponentCategories, _opponentScorecard,
                _opponentBand.RerollsPerTurn, _opponentBand.Epsilon, NullEngine, _opponentRollRandom, rolls);
        }
        catch (Exception e)
        {
            Debug.LogException(e, this);
            plan = null;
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
        if (slot < 0 || !_opponentScorecard.TryRecord(slot, score))
            return false;

        _nullDecisions += plan.Decisions;
        _nullSubOptimal += plan.SubOptimalDecisions;
        _nullEvLoss += plan.EvLoss;
        _playLog?.WriteTurn(new TurnLogEntry(CurrentLogContext(), RollActor.Opponent, slot,
            YachtScoreRules.GetLogName(OpponentCategories[slot]),
            score, score, plan.RerollsUsed, plan.Decisions, plan.SubOptimalDecisions, plan.EvLoss));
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
            int creditPercent = stickerTuning.creditGainPercent
                * (stickerBoard != null ? stickerBoard.Count(StickerEffect.CreditGain) : 0);
            Growth.AwardCredits(StickerEffects.ScaleCredits(TotalPoint, creditPercent));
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
        _shopVisit.Reset();
        ClearGachaOffers();
        _pencilOffers.Clear();
        _pencilOffers.AddRange(CategoryOfferDrawer.Draw(PencilRules.SpecialWeights(pencilOfferWeights), _activeYachtPointTypes,
            CategoryOfferDrawer.DefaultOfferCount, _shopRandom));
        _stickerPrinter.BeginVisit(stickerBoard != null ? stickerBoard.Count(StickerEffect.ShopFreeReprint) : 0);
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
            _opponentTargetScore, TotalPoint, OpponentTotal, outcome, _nullDecisions, _nullSubOptimal, _nullEvLoss));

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

        _stickerPrinter.EndVisit();
        StickerPrinterChanged?.Invoke();
        UIManager.Instance?.CloseAllShopPanels();
        if (ShopFinished != null)
            ShopFinished.Invoke();
        else
            StartNextDuel();
    }

    /// <summary>Writes one dialogue.csv row (a played or skipped dialogue beat).</summary>
    public void LogDialogue(DialogueLogEntry e) => _playLog?.WriteDialogue(e);

    void BeginRound(bool keepOpponentProfile = false)
    {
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
        _playerEngine = null;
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

    void OnApplicationQuit()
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

        // Quitting in the shop leaves the visit open; end it so its last print is logged.
        _stickerPrinter?.EndVisit();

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

    public void RollDice()
    {
        if (!CanUsePlayerControls || (_tutorial.Active && !_tutorial.CanRoll))
            return;

        if (_rerollsRemaining <= 0)
            return;

        if (diceTray == null)
        {
            Debug.LogWarning("GameManager: assign DiceTray in the Inspector.");
            return;
        }

        if (_playerDice.Count == 0)
        {
            Debug.LogWarning("GameManager: assign template Die objects from DieStaging.");
            return;
        }

        diceTray.SyncActiveDice();
        bool hasActiveDice = diceTray.HasActiveDice;
        if (!hasActiveDice)
            diceTray.SpawnDiceFromTemplates(_playerDice);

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
