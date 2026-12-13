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
                GameManager.Instance.RerollsChanged -= RefreshRerolls;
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

            RefreshRerolls();
            RefreshDuel();
        }

        void RefreshDuel()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;

            // The practice round has no opponent: the plate gives way to the tutorial card.
            versusPlate.gameObject.SetActive(!game.TutorialActive);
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

        void RefreshRerolls()
        {
            if (GameManager.Instance == null)
                return;
            rerollIcons.SetCount(GameManager.Instance.RerollsRemaining, GameManager.Instance.MaxRerollsPerTurn);
        }
    }
}
