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

        [SerializeField] TMP_Text totalGamePointNumText;
        [SerializeField] TMP_Text rerollNumText;
        [SerializeField] TMP_Text turnNumText;

        TMP_Text duelStatus;
        TMP_Text continueLabel;
        UnityEngine.UI.Button continueButton;
        UnityEngine.UI.Button practiceButton;
        TMP_Text practiceLabel;
        UnityEngine.UI.Button tokenButton;
        TMP_Text tokenLabel;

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
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TotalGamePointChanged += RefreshTotalGamePoint;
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
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TotalGamePointChanged -= RefreshTotalGamePoint;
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

            RefreshTotalGamePoint();
            RefreshRerolls();

            if (turnNumText != null)
                turnNumText.text = GameManager.Instance.CurrentTurn.ToString();
            RefreshDuel();
        }

        void RefreshDuel()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;
            if (duelStatus == null)
                BuildDuelStatus();

            string status = game.Phase switch
            {
                GameManager.ProgressPhase.OpponentTurn => "Game Master’s turn",
                GameManager.ProgressPhase.RoundResult => game.Outcome switch
                {
                    GameManager.DuelOutcome.Win => game.RunCleared ? "Run cleared" : "You win the round",
                    GameManager.DuelOutcome.Tie => "Draw",
                    GameManager.DuelOutcome.Loss => "Run ended",
                    _ => "Round interrupted"
                },
                GameManager.ProgressPhase.Shop => "Round won",
                _ => "Your turn"
            };

            string totals = $"You {game.TotalPoint}   /   Game Master {game.OpponentTotal}";
            string detail = string.IsNullOrEmpty(game.OpponentLastPlay)
                ? game.OpponentProfileSummary
                : $"GM: {game.OpponentLastPlay}";
            duelStatus.gameObject.SetActive(!game.TutorialActive);
            duelStatus.transform.parent.GetComponent<UnityEngine.UI.Image>().enabled = !game.TutorialActive;
            if (game.TutorialActive)
                GameMasterDialogue.ShowTutorial();
            else
            {
                GameMasterDialogue.HideTutorial();
                duelStatus.text = $"Duel {game.CurrentDuel}/{game.DuelCount}   |   {status}   |   {totals}\n{detail}";
            }

            practiceButton.gameObject.SetActive(game.CanStartTutorial);
            practiceLabel.text = game.TutorialComplete ? "Start duel" : game.TutorialActive ? "Skip practice" : "Learn controls";
            tokenButton.gameObject.SetActive(game.CanUsePlayerControls && !game.TutorialActive && game.Growth.RerollTokenCount > 0);
            tokenButton.interactable = game.CanUseRerollToken;
            tokenLabel.text = $"Extra roll ({game.Growth.RerollTokenCount})";

            continueButton.gameObject.SetActive(game.Phase == GameManager.ProgressPhase.RoundResult);
            continueLabel.text = game.Outcome switch
            {
                GameManager.DuelOutcome.Win => game.RunCleared ? "New run" : "Open shop",
                GameManager.DuelOutcome.Tie => "Rematch",
                _ => "New run"
            };
        }

        void BuildDuelStatus()
        {
            var card = new GameObject("Duel Status", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var cardRect = (RectTransform)card.transform;
            cardRect.SetParent(transform, false);
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(0.5f, 1f);
            cardRect.pivot = new Vector2(0.5f, 0f);
            cardRect.anchoredPosition = new Vector2(0f, 8f);
            cardRect.sizeDelta = new Vector2(720f, 104f);
            var background = card.GetComponent<UnityEngine.UI.Image>();
            CasinoTheme.ApplySurface(background);
            background.raycastTarget = false;
            duelStatus = CreateDuelLabel("Scores", cardRect, 28f);
            duelStatus.enableAutoSizing = true;
            duelStatus.fontSizeMin = 18f;
            duelStatus.fontSizeMax = 28f;

            (continueButton, continueLabel) = CreateAction("Duel Continue", cardRect, 0f,
                () => GameManager.Instance?.ContinueFromRoundResult());
            (practiceButton, practiceLabel) = CreateAction("Tutorial Action", cardRect, -116f,
                () => GameManager.Instance?.ToggleTutorial());
            (tokenButton, tokenLabel) = CreateAction("Reroll Token Action", cardRect, 116f,
                () => GameManager.Instance?.TryUseRerollToken());
            ApplyTheme();
        }

        void ApplyTheme() => CasinoTheme.Apply(transform);

        (UnityEngine.UI.Button, TMP_Text) CreateAction(string name, RectTransform parent, float x, UnityEngine.Events.UnityAction action)
        {
            var button = new GameObject(name, typeof(RectTransform),
                typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            var buttonRect = (RectTransform)button.transform;
            buttonRect.SetParent(parent, false);
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 1f);
            buttonRect.pivot = new Vector2(0.5f, 0f);
            buttonRect.anchoredPosition = new Vector2(x == 0f ? 0f : Mathf.Sign(x) * 220f, 10f);
            buttonRect.sizeDelta = new Vector2(200f, 48f);
            var buttonImage = button.GetComponent<UnityEngine.UI.Image>();
            var control = button.GetComponent<UnityEngine.UI.Button>();
            control.targetGraphic = buttonImage;
            CasinoTheme.ApplyButton(control);
            control.onClick.AddListener(action);
            return (control, CreateDuelLabel("Action", buttonRect, 24f));
        }

        TMP_Text CreateDuelLabel(string label, Transform parent, float size)
        {
            var textObject = new GameObject(label, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)textObject.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(20f, 6f);
            rect.offsetMax = new Vector2(-20f, -6f);
            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = CasinoTheme.Font;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = CasinoTheme.Text;
            text.raycastTarget = false;
            return text;
        }

        void RefreshRerolls()
        {
            if (rerollNumText == null || GameManager.Instance == null)
                return;

            rerollNumText.text = GameManager.Instance.RerollsRemaining.ToString();
        }

        void RefreshTotalGamePoint()
        {
            if (totalGamePointNumText == null || GameManager.Instance == null)
                return;

            totalGamePointNumText.text = GameManager.Instance.TotalGamePoint.ToString();
        }
    }
}
