using System.Globalization;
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

        [SerializeField] TMP_Text duelStatus;
        [SerializeField] RerollDiceIcons rerollIcons;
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
                GameManager.Instance.RerollsChanged += RefreshRerolls;
                GameManager.Instance.DuelChanged += RefreshDuel;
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
                GameManager.Instance.RerollsChanged -= RefreshRerolls;
                GameManager.Instance.DuelChanged -= RefreshDuel;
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

            RefreshRerolls();
            RefreshDuel();
        }

        void RefreshDuel()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;

            // A dialogue beat hides this HUD; after a duel it keeps the result line, before the first duel "your turn".
            bool showResult = game.Phase == GameManager.ProgressPhase.RoundResult
                || (game.Phase == GameManager.ProgressPhase.Dialogue && game.Outcome != GameManager.DuelOutcome.None);
            string statusKey = showResult
                ? game.Outcome switch
                {
                    GameManager.DuelOutcome.Win => game.RunCleared ? "ui.duel.status.run_cleared" : "ui.duel.status.you_win_round",
                    GameManager.DuelOutcome.Tie => "ui.duel.status.draw",
                    GameManager.DuelOutcome.Loss => "ui.duel.status.run_ended",
                    _ => "ui.duel.status.interrupted"
                }
                : game.Phase switch
                {
                    GameManager.ProgressPhase.OpponentTurn => "ui.duel.status.null_turn",
                    GameManager.ProgressPhase.Shop => "ui.duel.status.round_won",
                    _ => "ui.duel.status.your_turn"
                };

            duelStatus.gameObject.SetActive(!game.TutorialActive);
            duelStatus.transform.parent.GetComponent<UnityEngine.UI.Image>().enabled = !game.TutorialActive;
            if (game.TutorialActive)
                GameMasterDialogue.ShowTutorial();
            else
            {
                GameMasterDialogue.HideTutorial();
                duelStatus.text = Localization.Get("ui.duel.header",
                    game.CurrentDuel.ToString(CultureInfo.InvariantCulture),
                    game.DuelCount.ToString(CultureInfo.InvariantCulture), Localization.Get(statusKey));
            }

            practiceButton.gameObject.SetActive(game.CanStartTutorial);
            practiceLabel.text = Localization.Get(game.TutorialComplete ? "ui.duel.practice.start_duel"
                : game.TutorialActive ? "ui.duel.practice.skip" : "ui.duel.practice.learn");
        }

        void ApplyTheme() => CasinoTheme.Apply(transform);

        void RefreshRerolls()
        {
            if (GameManager.Instance == null)
                return;
            rerollIcons.SetCount(GameManager.Instance.RerollsRemaining, GameManager.Instance.MaxRerollsPerTurn);
        }
    }
}
