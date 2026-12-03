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

        TMP_Text duelStatus;
        RerollDiceIcons rerollIcons;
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
            if (duelStatus == null)
                BuildDuelStatus();

            string status = game.Phase switch
            {
                GameManager.ProgressPhase.OpponentTurn => "Null’s turn",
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

            duelStatus.gameObject.SetActive(!game.TutorialActive);
            duelStatus.transform.parent.GetComponent<UnityEngine.UI.Image>().enabled = !game.TutorialActive;
            if (game.TutorialActive)
                GameMasterDialogue.ShowTutorial();
            else
            {
                GameMasterDialogue.HideTutorial();
                duelStatus.text = $"Duel {game.CurrentDuel}/{game.DuelCount}  ·  {status}";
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
            cardRect.pivot = new Vector2(0.5f, 1f);
            cardRect.anchoredPosition = new Vector2(0f, -12f);
            cardRect.sizeDelta = new Vector2(640f, 44f);
            var background = card.GetComponent<UnityEngine.UI.Image>();
            CasinoTheme.ApplySurface(background);
            background.raycastTarget = false;
            duelStatus = CreateDuelLabel("Scores", cardRect, 22f);
            duelStatus.enableAutoSizing = true;
            duelStatus.fontSizeMin = 14f;
            duelStatus.fontSizeMax = 22f;

            // Action buttons sit in the bottom margin (the tray fills the area just below the top line).
            var panelRect = (RectTransform)transform;
            (continueButton, continueLabel) = CreateAction("Duel Continue", panelRect, 560f,
                () => GameManager.Instance?.ContinueFromRoundResult());
            (practiceButton, practiceLabel) = CreateAction("Tutorial Action", panelRect, -560f,
                () => GameManager.Instance?.ToggleTutorial());
            // Continue (RoundResult only) and Token (only while the player can act) are never active together, so sharing x = +560 is intentional.
            (tokenButton, tokenLabel) = CreateAction("Reroll Token Action", panelRect, 560f,
                () => GameManager.Instance?.TryUseRerollToken());

            rerollIcons = RerollDiceIcons.Create(panelRect);
            var iconRect = (RectTransform)rerollIcons.transform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0f);
            iconRect.pivot = new Vector2(0.5f, 0f);
            iconRect.anchoredPosition = new Vector2(0f, 14f);
            ApplyTheme();
        }

        void ApplyTheme() => CasinoTheme.Apply(transform);

        (UnityEngine.UI.Button, TMP_Text) CreateAction(string name, RectTransform parent, float x, UnityEngine.Events.UnityAction action)
        {
            var button = new GameObject(name, typeof(RectTransform),
                typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            var buttonRect = (RectTransform)button.transform;
            buttonRect.SetParent(parent, false);
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 0f);
            buttonRect.anchoredPosition = new Vector2(x, 14f);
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
            if (GameManager.Instance == null)
                return;
            if (rerollIcons == null)
                BuildDuelStatus();
            rerollIcons.SetCount(GameManager.Instance.RerollsRemaining, GameManager.Instance.MaxRerollsPerTurn);
        }
    }
}
