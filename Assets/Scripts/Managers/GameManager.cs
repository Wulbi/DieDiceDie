using System;
using System.Collections.Generic;
using DieDiceDie.Charms;
using DieDiceDie.Dice;
using DieDiceDie.Score;
using GameLogic.Enum;
using UnityEngine;
using UnityEngine.Serialization;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GameManager : MonoBehaviour
{
    public enum ProgressPhase { Playing, Shop }

    public ProgressPhase Phase { get; private set; } = ProgressPhase.Playing;

    static GameManager instance;

    public static GameManager Instance => instance;

    [FormerlySerializedAs("dice")]
    [SerializeField] Die[] templateDice;
    [SerializeField] DiceTray diceTray;
    [SerializeField] CategoryCharmManager categoryCharms;
    [SerializeField] int startingRerolls = 3;
    [SerializeField] int diceShopRerollBonus = 1;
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
    public IReadOnlyList<YachtPointEnum> YachtPointTypes => _activeYachtPointTypes;
    public bool CanUsePencilReplacement => Phase == ProgressPhase.Shop && !_pencilReplacementUsedThisShop;
    public bool CanPurchaseRerollUpgrade => Phase == ProgressPhase.Shop && !_diceShopRerollUpgradeUsedThisShop;
    public IReadOnlyList<int> TopValues => _topValues;
    public int RerollsRemaining => _rerollsRemaining;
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

        if (diceTray == null)
            diceTray = FindAnyObjectByType<DiceTray>();

        if (categoryCharms == null)
            categoryCharms = FindAnyObjectByType<CategoryCharmManager>();

        _scoreEvaluator = new YachtScoreEvaluator(GetCategoryModifiers);
        ResetGameProgress();
    }

    void ResetGameProgress()
    {
        Phase = ProgressPhase.Playing;
        _totalGamePoint = 0;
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
        if (Phase != ProgressPhase.Shop)
            return false;

        if (_pencilReplacementUsedThisShop)
            return false;

        if (slotIndex < 0 || slotIndex >= _activeYachtPointTypes.Count)
            return false;

        if (newType == YachtPointEnum.NONE
            || !DieDiceDie.YachtScoreRules.IsContainerCategory(newType))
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
        if (Phase != ProgressPhase.Shop)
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
        if (Phase != ProgressPhase.Shop)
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

    void Start()
    {
        if (diceTray != null)
            diceTray.PrewarmDice(templateDice);

        UIManager.Instance.PushPanel(UIPanelType.GAME_PANEL);
    }

    void ResetTurnState()
    {
        _currentTurn = startingTurn;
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
        var context = new ScoreContext(category, _topValues);
        return _scoreEvaluator.Evaluate(context);
    }

    public bool IsSlotScored(int slotIndex)
    {
        return TryGetSlotScore(slotIndex, out _);
    }

    public bool TryGetSlotScore(int slotIndex, out int score)
    {
        score = 0;
        if (_scorecard == null || slotIndex < 0 || slotIndex >= _scorecard.SlotCount)
            return false;

        int? recorded = _scorecard.GetScore(slotIndex);
        score = recorded.GetValueOrDefault();
        return recorded.HasValue;
    }

    public bool TryCommitSlotScore(int slotIndex)
    {
        if (Phase != ProgressPhase.Playing)
            return false;

        if (_scorecard == null || slotIndex < 0 || slotIndex >= _activeYachtPointTypes.Count
            || IsSlotScored(slotIndex))
            return false;

        YachtPointEnum category = _activeYachtPointTypes[slotIndex];
        if (category == YachtPointEnum.NONE)
            return false;

        ScoreResult result = EvaluateCategoryScore(category);
        if (!result.IsValid || !_scorecard.TryRecord(slotIndex, result.DisplayScore))
            return false;

        bool completesLoop = _currentTurn >= turnsPerLoop;
        CategoryScoresChanged?.Invoke();
        EndTurn();

        if (completesLoop)
            CompleteLoop();

        return true;
    }

    public bool CanSkipCurrentLoop()
    {
        return Phase == ProgressPhase.Playing;
    }

    public void TrySkipCurrentLoop()
    {
        if (!CanSkipCurrentLoop())
            return;

        CompleteLoop();
    }

    void CompleteLoop()
    {
        if (Phase != ProgressPhase.Playing)
            return;

        Phase = ProgressPhase.Shop;
        _totalGamePoint += GetTotalPoint();
        ClearCategoryScores();
        ClearAllDiceAndTopValues();

        TotalGamePointChanged?.Invoke();
        _pencilReplacementUsedThisShop = false;
        _diceShopRerollUpgradeUsedThisShop = false;

        _currentTurn = startingTurn;
        RefillRerolls();

        if (UIManager.Instance != null)
        {
            if (UIManager.Instance.IsPanelOpen(UIPanelType.YACHT_PANEL))
                UIManager.Instance.ClosePanel(UIPanelType.YACHT_PANEL);

            UIManager.Instance.PushPanel(UIPanelType.SHOP_PANEL);
        }

        EventManager.Instance.TriggerEvent(GameProgressEventType.LOOP_ENDED);
    }

    public void StartNextLoop()
    {
        if (Phase != ProgressPhase.Shop)
            return;

        Phase = ProgressPhase.Playing;
        ResetTurnState();
        ClearAllDiceAndTopValues();

        if (UIManager.Instance != null)
            UIManager.Instance.CloseAllShopPanels();

        EventManager.Instance.TriggerEvent(GameProgressEventType.GAME_RESTARTED);
    }

    void ClearAllDiceAndTopValues()
    {
        if (diceTray != null)
            diceTray.ClearAllDice();

        RefreshTopValues();
    }

    void EndTurn()
    {
        _currentTurn++;
        RefillRerolls();

        ClearAllDiceAndTopValues();
        EventManager.Instance.TriggerEvent(GameProgressEventType.TURN_ENDED);

        if (UIManager.Instance != null && UIManager.Instance.IsPanelOpen(UIPanelType.YACHT_PANEL))
            UIManager.Instance.ClosePanel(UIPanelType.YACHT_PANEL);
    }

    public void ClearCategoryScores()
    {
        if (_scorecard == null || _scorecard.RecordedCount == 0)
            return;

        _scorecard.Reset();
        CategoryScoresChanged?.Invoke();
    }

    int GetTotalPoint()
    {
        return _scorecard?.Total ?? 0;
    }

    void OnEnable()
    {
        Die.SettleStateChanged += HandleDieSettleStateChanged;
    }

    void OnDisable()
    {
        Die.SettleStateChanged -= HandleDieSettleStateChanged;
    }

    void OnDestroy()
    {
        if (instance != this)
            return;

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
            if (die != null && die.IsSettled)
                _topValues.Add(die.TopValue);
        }

        TopValuesChanged?.Invoke();
    }

    void Update()
    {
        if (Phase != ProgressPhase.Playing)
            return;

        if (WasShiftPressedThisFrame())
            UIManager.Instance.TogglePanel(UIPanelType.YACHT_PANEL);

        if (!WasSpacePressedThisFrame())
            return;

        RollDice();
    }

    public void RollDice()
    {
        if (Phase != ProgressPhase.Playing)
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

        bool rolled = false;

        diceTray.SyncActiveDice();

        if (!diceTray.HasActiveDice)
        {
            diceTray.SpawnDiceFromTemplates(templateDice);
            diceTray.RollDice();
            RefreshTopValues();
            rolled = true;
        }
        else if (diceTray.HasRerollableDice)
        {
            diceTray.RerollNonFixedDice();
            RefreshTopValues();
            rolled = true;
        }

        if (!rolled)
            return;

        _rerollsRemaining--;
        RerollsChanged?.Invoke();
        EventManager.Instance.TriggerEvent(GameProgressEventType.DICE_ROLLED);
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
