using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DieDiceDie;
using DieDiceDie.Charms;
using DieDiceDie.Dice;
using DieDiceDie.Dialogue;
using DieDiceDie.Growth;
using DieDiceDie.Rolls;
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
    public enum ProgressPhase { Playing, Shop, OpponentTurn, RoundResult }
    public enum DuelOutcome { None, Win, Tie, Loss, Interrupted }

    const float OpponentResultSeconds = 0.45f;
    readonly List<YachtPointEnum> _opponentCategories = new();
    readonly List<Die> _opponentTemplates = new(GameMasterScoreProfile.DicePerHand);
    readonly System.Random _runSeedSource = new();
    System.Random _profileRandom;
    System.Random _opponentRollRandom;
    System.Random _playerRollRandom;
    System.Random _shopRandom;
    readonly List<YachtPointEnum> _pencilOffers = new();
    readonly RollResolver _rollResolver = RollResolver.Uniform();
    readonly List<Die> _rollingDice = new();
    readonly List<int> _fixedRollValues = new();
    int _rollIndexThisTurn;
    PlayLogWriter _playLog;
    string _runEndReason = PlayLogOutcome.Interrupted;
    bool _quitLogged;
    GameMasterScoreProfile.Band _opponentBand;
    int _opponentTargetScore;
    DieData[] _originalTemplateData;
    ScorecardState _opponentScorecard;

    public DuelOutcome Outcome { get; private set; }
    public int RunSeed { get; private set; }
    public string OpponentProfileSummary { get; private set; } = string.Empty;
    public IReadOnlyList<YachtPointEnum> OpponentCategories => _opponentCategories;
    public int OpponentTotal => _opponentScorecard?.Total ?? 0;
    public RollResolution LastRoll { get; private set; }
    public string RollCondition => _rollResolver.Condition;
    public int CurrentAttempt => _run.Attempt;
    /// <summary>Raised once per logical roll (player roll or each planned Null roll).</summary>
    public event Action<RollResolution> RollResolved;
    public string OpponentLastPlay { get; private set; } = string.Empty;
    public bool HasStarted { get; private set; }
    public bool IsUiPaused { get; private set; }
    public bool CanUsePlayerControls => HasStarted && !IsUiPaused
        && Phase == ProgressPhase.Playing && !GameMasterDialogue.IsBlocking;
    public bool CanForfeit => CanUsePlayerControls && !_tutorial.Active;
    public bool CanKeepDice => CanUsePlayerControls && (!_tutorial.Active || _tutorial.CanKeep);
    public event Action DuelChanged;

    public ProgressPhase Phase { get; private set; } = ProgressPhase.Playing;

    static GameManager instance;

    public static GameManager Instance => instance;

    [FormerlySerializedAs("dice")]
    [SerializeField] Die[] templateDice;
    [SerializeField] DiceTray diceTray;
    [SerializeField] CategoryCharmManager categoryCharms;
    [SerializeField] GameMasterScoreProfile gameMasterScoreProfile;
    [SerializeField, Min(1)] int duelsPerRun = RunProgress.DefaultDuelCount;
    [SerializeField] int startingRerolls = 3;
    [SerializeField] int diceShopRerollBonus = 1;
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
    bool _pencilReplacementUsedThisShop;
    bool _diceShopRerollUpgradeUsedThisShop;

    public Die[] TemplateDice => templateDice;
    public int TemplateDieCount => templateDice != null ? templateDice.Length : 0;
    public DiceTray Tray => diceTray;
    public CategoryCharmManager CategoryCharms => categoryCharms;
    public RunGrowthState Growth { get; } = new();
    RunProgress _run;
    public int CurrentDuel { get; private set; }
    public int DuelCount => _run.DuelCount;
    public bool RunCleared => _run.IsCleared;
    public bool TutorialActive => _tutorial.Active;
    public bool TutorialComplete => _tutorial.Complete;
    public string TutorialInstruction => _tutorial.GetInstruction(GameMasterDialogue.Language);
    public bool CanStartTutorial => !_tutorialFinished && !_tutorial.Active && CanUsePlayerControls
        && _currentTurn == startingTurn && _scorecard?.RecordedCount == 0 && _totalGamePoint == 0
        && diceTray != null && !diceTray.HasActiveDice && _activeYachtPointTypes.Contains(YachtPointEnum.THREES)
        && _maxRerollsPerTurn >= 2 && _tutorial.CanUseTemplates(templateDice);
    public IReadOnlyList<YachtPointEnum> YachtPointTypes => _activeYachtPointTypes;
    /// <summary>Categories the pencil shop offers this visit (drawn once on entering the shop).</summary>
    public IReadOnlyList<YachtPointEnum> PencilOffers => _pencilOffers;
    bool CanUseShop => HasStarted && !IsUiPaused
        && Phase == ProgressPhase.Shop && !GameMasterDialogue.IsBlocking;
    public bool CanUsePencilReplacement => CanUseShop && !_pencilReplacementUsedThisShop;
    public bool CanPurchaseRerollUpgrade => CanUseShop && !_diceShopRerollUpgradeUsedThisShop;
    public bool CanUseRerollToken => CanUsePlayerControls && !_tutorial.Active && _rerollsRemaining == 0
        && Growth.RerollTokenCount > 0 && _topValues.Count > 0 && diceTray != null
        && diceTray.GetFixedDice().Count < _topValues.Count;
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

        if (categoryCharms == null)
            categoryCharms = FindAnyObjectByType<CategoryCharmManager>();

        _scoreEvaluator = new YachtScoreEvaluator(GetCategoryModifiers);
        _run = new RunProgress(duelsPerRun);
        ResetGameProgress();
    }

    void ResetGameProgress()
    {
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
        _pencilOffers.Clear();
        _maxRerollsPerTurn = startingRerolls;
        _pencilReplacementUsedThisShop = false;
        _diceShopRerollUpgradeUsedThisShop = false;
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

    public bool TryReplaceYachtPointType(int slotIndex, YachtPointEnum newType)
    {
        if (!CanUseShop)
            return false;

        if (_pencilReplacementUsedThisShop)
            return false;

        if (slotIndex < 0 || slotIndex >= _activeYachtPointTypes.Count)
            return false;

        if (newType == YachtPointEnum.NONE || !_pencilOffers.Contains(newType))
            return false;

        if (_activeYachtPointTypes[slotIndex] == newType)
            return false;

        _activeYachtPointTypes[slotIndex] = newType;
        _pencilReplacementUsedThisShop = true;
        YachtPointTypesChanged?.Invoke();
        return true;
    }

    public bool TryPurchaseRerollUpgrade()
    {
        if (!CanUseShop)
            return false;

        if (_diceShopRerollUpgradeUsedThisShop)
            return false;

        _maxRerollsPerTurn += diceShopRerollBonus;
        RefillRerolls();
        _diceShopRerollUpgradeUsedThisShop = true;
        return true;
    }

    public Die GetTemplateDie(int dieIndex)
    {
        if (templateDice == null || dieIndex < 0 || dieIndex >= templateDice.Length)
            return null;

        return templateDice[dieIndex];
    }

    public bool TrySetTemplateDieFaceValue(int dieIndex, int faceIndex, int value)
    {
        if (!CanUseShop)
            return false;

        Die die = GetTemplateDie(dieIndex);
        if (die == null)
            return false;

        if (faceIndex < 0 || faceIndex >= die.FaceCount)
            return false;

        if (value < 1 || value > 6)
            return false;

        if (die.GetFaceValue(faceIndex) == value)
            return false;

        die.SetFaceValue(faceIndex, value);
        return true;
    }

    public bool TryBuyScorePerk() => CanUseShop && Growth.TryBuyScorePerk();

    public bool TryBuyRerollToken() => CanUseShop && Growth.TryBuyRerollToken();

    public bool TryUseRerollToken()
    {
        if (!CanUseRerollToken || !Growth.TryUseRerollToken())
            return false;

        _rerollsRemaining++;
        RerollsChanged?.Invoke();
        DuelChanged?.Invoke();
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
        _originalTemplateData = new DieData[TemplateDieCount];
        for (int i = 0; i < TemplateDieCount; i++)
            _originalTemplateData[i] = templateDice[i]?.ToData();

        if (diceTray != null)
            diceTray.PrewarmDice(templateDice);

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
        BeginRound();
        if (tutorial)
            ToggleTutorial();
        else
            PlayDuelIntroduction();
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
    }

    void RefillRerolls()
    {
        _rerollsRemaining = _maxRerollsPerTurn;
        RerollsChanged?.Invoke();
    }

    IReadOnlyList<ICategoryScoreModifier> GetCategoryModifiers()
    {
        return categoryCharms != null ? categoryCharms.Modifiers : Array.Empty<ICategoryScoreModifier>();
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
        return Growth.ApplyScorePerk(_scoreEvaluator.Evaluate(context));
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
            YachtScoreRules.GetDisplayName(category), result.DisplayScore, result.BaseScore,
            Math.Max(0, _rollIndexThisTurn - 1)));
        Phase = ProgressPhase.OpponentTurn;
        CategoryScoresChanged?.Invoke();
        StartCoroutine(PlayOpponentTurn());
        return true;
    }

    IEnumerator PlayOpponentTurn()
    {
        OpponentLastPlay = string.Empty;
        CloseScorecards();
        ClearAllDiceAndTopValues();
        DuelChanged?.Invoke();

        List<int[]> diceFaceValues = FaceArrays(_opponentTemplates);

        var rolls = new List<RollResolution>();
        var opponentState = new RollState(CurrentDuel, _currentTurn, _opponentBand.RerollsPerTurn,
            TotalPoint, OpponentTotal);
        int[] selectedFaces = GameMasterTurnPlanner.PlanFaces(diceFaceValues, OpponentCategories,
            _opponentScorecard, _opponentTargetScore, _opponentBand.RerollsPerTurn, _rollResolver,
            opponentState, _opponentRollRandom, rolls, out int rerollsUsed);
        if (diceTray == null || diceTray.SpawnDiceFromTemplates(_opponentTemplates).Count != selectedFaces.Length
            || !diceTray.TryRollDice(quick: true, selectedFaces: selectedFaces))
        {
            InterruptDuel("Could not roll Null's configured dice.");
            yield break;
        }

        for (int i = 0; i < rolls.Count; i++)
        {
            LastRoll = rolls[i];
            _playLog?.WriteRoll(CurrentLogContext(), i, rolls[i]);
            RollResolved?.Invoke(rolls[i]);
        }

        EventManager.Instance.TriggerEvent(GameProgressEventType.DICE_ROLLED);
        yield return new WaitUntil(() => _topValues.Count == selectedFaces.Length);

        if (!RecordOpponentScore(rerollsUsed))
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

    bool RecordOpponentScore(int rerollsUsed)
    {
        int slot = GameMasterTurnPlanner.ChooseSlot(OpponentCategories, _opponentScorecard, _topValues, out int score);
        if (slot < 0 || !_opponentScorecard.TryRecord(slot, score))
            return false;

        string category = YachtScoreRules.GetDisplayName(OpponentCategories[slot]);
        _playLog?.WriteTurn(new TurnLogEntry(CurrentLogContext(), RollActor.Opponent, slot, category,
            score, score, rerollsUsed));
        string rerollNote = rerollsUsed == 0 ? string.Empty : $"   |   Rerolls: {rerollsUsed}";
        OpponentLastPlay = $"{string.Join(" · ", _topValues)}   |   {category} +{score}{rerollNote}";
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
        ClearAllDiceAndTopValues();

        if (outcome == DuelOutcome.Win)
        {
            _totalGamePoint += TotalPoint;
            Growth.AwardCredits(TotalPoint);
            TotalGamePointChanged?.Invoke();
            _run.RecordWin();
        }

        DuelChanged?.Invoke();
        EventManager.Instance.TriggerEvent(GameProgressEventType.LOOP_ENDED);
        OpenScorecards();
        string dialogue = outcome switch
        {
            DuelOutcome.Win => RunCleared ? "run_clear" : "round_win",
            DuelOutcome.Loss => "round_loss",
            DuelOutcome.Tie => "round_tie",
            _ => null
        };
        if (dialogue != null)
            GameMasterDialogue.TryPlay(dialogue, () => DuelChanged?.Invoke());
    }

    public void ContinueFromRoundResult()
    {
        if (!HasStarted || IsUiPaused || Phase != ProgressPhase.RoundResult || GameMasterDialogue.IsBlocking)
            return;

        CloseScorecards();
        switch (Outcome)
        {
            case DuelOutcome.Win:
                if (RunCleared)
                {
                    StartNewRun();
                    break;
                }

                Phase = ProgressPhase.Shop;
                _pencilReplacementUsedThisShop = false;
                _pencilOffers.Clear();
                _pencilOffers.AddRange(CategoryOfferDrawer.Draw(pencilOfferWeights, _activeYachtPointTypes,
                    CategoryOfferDrawer.DefaultOfferCount, _shopRandom));
                _diceShopRerollUpgradeUsedThisShop = false;
                UIManager.Instance?.PushPanel(UIPanelType.SHOP_PANEL);
                DuelChanged?.Invoke();
                break;
            case DuelOutcome.Tie:
                _run.RecordTie();
                BeginRound(keepOpponentProfile: true);
                break;
            case DuelOutcome.Loss:
            case DuelOutcome.Interrupted:
                StartNewRun();
                break;
        }
    }

    void WriteDuelLog(string outcome) =>
        _playLog?.WriteDuel(new DuelLogEntry(CurrentLogContext(), _opponentBand?.DisplayName,
            _opponentTargetScore, TotalPoint, OpponentTotal, outcome));

    void WriteRunLog(string endReason) =>
        _playLog?.WriteRun(new RunLogEntry(RunSeed, RollCondition, CurrentDuel, RunCleared, _totalGamePoint,
            endReason));

    void StartNewRun()
    {
        WriteRunLog(_runEndReason);
        for (int i = 0; i < _originalTemplateData.Length; i++)
            GetTemplateDie(i)?.ApplyFrom(_originalTemplateData[i]);
        ResetGameProgress();
        YachtPointTypesChanged?.Invoke();
        TotalGamePointChanged?.Invoke();
        BeginRound();
        PlayDuelIntroduction();
    }

    public void StartNextLoop()
    {
        if (!CanUseShop)
            return;

        UIManager.Instance?.CloseAllShopPanels();
        BeginRound();
    }

    void PlayDuelIntroduction()
    {
        if (Phase == ProgressPhase.Playing)
            GameMasterDialogue.TryPlay("duel_intro", () => DuelChanged?.Invoke());
        DuelChanged?.Invoke();
    }

    void BeginRound(bool keepOpponentProfile = false)
    {
        if (!keepOpponentProfile)
        {
            CurrentDuel = _run.CurrentDuel;
            if (!SelectOpponentProfile())
            {
                InterruptDuel("Null score profile needs a valid weighted band with five dice and a category for each turn.");
                return;
            }
        }

        Phase = ProgressPhase.Playing;
        Outcome = DuelOutcome.None;
        OpponentLastPlay = string.Empty;
        _scorecard?.Reset();
        _opponentScorecard?.Reset();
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
            .Select(group => $"{group.Count()}×D{group.Key}");
        OpponentProfileSummary = $"{_opponentBand.DisplayName} · "
            + $"{string.Join(" + ", diceGroups)} · Rerolls: {_opponentBand.RerollsPerTurn}/turn";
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

    void CloseScorecards()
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
        if (Phase == ProgressPhase.Shop || (_tutorial.Active && !_tutorial.CanScore))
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

        if (templateDice == null || templateDice.Length == 0)
        {
            Debug.LogWarning("GameManager: assign template Die objects from DieStaging.");
            return;
        }

        diceTray.SyncActiveDice();
        bool hasActiveDice = diceTray.HasActiveDice;
        if (!hasActiveDice)
            diceTray.SpawnDiceFromTemplates(templateDice);

        IReadOnlyList<int> selectedFaces;
        RollResolution resolution = null;
        if (_tutorial.Active)
        {
            selectedFaces = _tutorial.GetSelectedFaces(diceTray.Dice);
        }
        else if (diceTray.TryCollectRollingDice(_rollingDice, _fixedRollValues))
        {
            var request = new RollRequest(RollActor.Player, FaceArrays(_rollingDice), _fixedRollValues.ToArray(),
                new RollState(CurrentDuel, _currentTurn, _rerollsRemaining, TotalPoint, OpponentTotal));
            resolution = _rollResolver.Resolve(request, _playerRollRandom);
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
            _playLog?.WriteRoll(CurrentLogContext(), _rollIndexThisTurn - 1, resolution);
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
