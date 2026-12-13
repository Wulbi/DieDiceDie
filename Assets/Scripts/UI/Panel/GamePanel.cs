using TMPro;
using UnityEngine;
using DieDiceDie.UI;
using DieDiceDie.Dialogue;

namespace DieDiceDie
{
    public class GamePanel : BasePanel
    {
        public override UIPanelType TypeOfPanel => UIPanelType.GAME_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.PANEL;

        [SerializeField] VersusPlateView versusPlate;
        [SerializeField] DuelActionBar actionBar;
        [SerializeField] HoldCountLabel holdCount;
        [SerializeField] DieTooltipView dieTooltip;
        DieDiceDie.Dice.DiceFixController _dicePicker;
        const float DieTooltipOffset = 54f; // from the die's centre: clears a die seen from above
        [SerializeField] UnityEngine.UI.Button practiceButton;
        [SerializeField] TMP_Text practiceLabel;

        void Awake() => practiceButton.onClick.AddListener(() => GameManager.Instance?.ToggleTutorial());

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
            Refresh();
        }

        public override void OnExit()
        {
            gameObject.SetActive(false);
        }

        void OnEnable()
        {
            CasinoTheme.Changed += ApplyTheme;
            Localization.Changed += RefreshDuel;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.DuelChanged += RefreshDuel;
                GameManager.Instance.TotalGamePointChanged += RefreshDuel;
                GameManager.Instance.TopValuesChanged += RefreshDuel;
                GameManager.Instance.Growth.Changed += RefreshDuel;
            }

            EventManager.Instance.AddListener(GameProgressEventType.DICE_ROLLED, Refresh);
            EventManager.Instance.AddListener(GameProgressEventType.TURN_ENDED, Refresh);
            EventManager.Instance.AddListener(GameProgressEventType.GAME_RESTARTED, Refresh);
            EventManager.Instance.AddListener(GameProgressEventType.LOOP_ENDED, Refresh);
            Refresh();
        }

        void OnDisable()
        {
            GameMasterDialogue.HideTutorial();
            CasinoTheme.Changed -= ApplyTheme;
            Localization.Changed -= RefreshDuel;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.DuelChanged -= RefreshDuel;
                GameManager.Instance.TotalGamePointChanged -= RefreshDuel;
                GameManager.Instance.TopValuesChanged -= RefreshDuel;
                GameManager.Instance.Growth.Changed -= RefreshDuel;
            }

            if (!EventManager.HasInstance)
                return;

            EventManager.Instance.RemoveListener(GameProgressEventType.DICE_ROLLED, Refresh);
            EventManager.Instance.RemoveListener(GameProgressEventType.TURN_ENDED, Refresh);
            EventManager.Instance.RemoveListener(GameProgressEventType.GAME_RESTARTED, Refresh);
            EventManager.Instance.RemoveListener(GameProgressEventType.LOOP_ENDED, Refresh);
        }

        public void Refresh()
        {
            if (GameManager.Instance == null)
                return;

            RefreshDuel();
        }

        void Update() => RefreshDieTooltip();

        /// <summary>Shows "D6 | 눈 4" over the landed die under the pointer, in the tray or in a hold slot.</summary>
        void RefreshDieTooltip()
        {
            var game = GameManager.Instance;
            var events = UnityEngine.EventSystems.EventSystem.current;
            bool open = game != null && game.HasStarted && !game.IsUiPaused
                && game.Phase == GameManager.ProgressPhase.Playing && !GameMasterDialogue.IsBlocking
                && (events == null || !events.IsPointerOverGameObject());
            if (open && _dicePicker == null)
                _dicePicker = FindAnyObjectByType<DieDiceDie.Dice.DiceFixController>();

            if (!open || _dicePicker == null || !_dicePicker.TryGetDieUnderPointer(out var die)
                || !DieTooltip.ShouldShow(die.IsSettled, die.IsRolling, die.TopValue))
            {
                if (dieTooltip.gameObject.activeSelf)
                    dieTooltip.Hide();
                return;
            }

            // The tooltip is positioned from the bottom-left of its parent, in canvas units.
            var area = (RectTransform)dieTooltip.transform.parent;
            var canvas = area.GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 screen = _dicePicker.RaycastCamera.WorldToScreenPoint(die.transform.position);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, uiCamera, out Vector2 local))
                return;
            Vector2 at = local - area.rect.min;

            // Show first so the pill has its real width, then place it.
            dieTooltip.Show(DieTooltip.Kind(die.FaceCount), die.TopValue, dieTooltip.Anchored, false);
            Vector2 size = dieTooltip.Size;
            dieTooltip.Show(DieTooltip.Kind(die.FaceCount), die.TopValue,
                DieTooltip.Place(at, size, area.rect.size, DieTooltipOffset),
                DieTooltip.IsBelow(at, size, area.rect.size, DieTooltipOffset));
        }

        /// <summary>The duel's own widgets (score plate, action bar, hold count) step aside while the shop is open.</summary>
        public static bool ShowsDuelHud(GameManager.ProgressPhase phase) => phase != GameManager.ProgressPhase.Shop;

        void RefreshDuel()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;

            bool duelHud = ShowsDuelHud(game.Phase);
            actionBar.gameObject.SetActive(duelHud);
            holdCount.gameObject.SetActive(duelHud);
            // The practice round has no opponent: the plate gives way to the tutorial card.
            versusPlate.gameObject.SetActive(duelHud && !game.TutorialActive);
            if (game.TutorialActive)
                GameMasterDialogue.ShowTutorial();
            else
            {
                GameMasterDialogue.HideTutorial();
                versusPlate.Show(game.TotalPoint, game.OpponentTotal,
                    Localization.Get(VersusPlate.StatusKey(game.Phase, game.Outcome, game.RunCleared)));
            }

            practiceButton.gameObject.SetActive(game.CanStartTutorial);
            practiceLabel.text = Localization.Get(game.TutorialComplete ? "ui.duel.practice.start_duel"
                : game.TutorialActive ? "ui.duel.practice.skip" : "ui.duel.practice.learn");
        }

        void ApplyTheme() => CasinoTheme.Apply(transform);
    }
}
