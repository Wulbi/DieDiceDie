using System.Collections.Generic;
using DieDiceDie.Score;
using DieDiceDie.Stickers;
using DieDiceDie.UI;
using GameLogic.Enum;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie
{
    /// <summary>
    /// One category row of the player's scorecard (Resources/UI/Containers/YachtPointContainerOnes): figure, name,
    /// the stamp of the row's stickers, what the dice gave, and the score written by hand.
    /// </summary>
    public class YachtPointContainer : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler,
        UnityEngine.EventSystems.IPointerExitHandler
    {
        // Null's scorecard (GameMasterScorePanel) uses the same score marks.
        internal const string EmptyScoreText = "-";
        // An empty score on the ledger is an en dash in the faint line colour.
        internal const string EmptyHandScore = "–";
        internal static Color CommittedScoreColor => CasinoTheme.InkBlue;
        internal static Color EmptyScoreColor => CasinoTheme.NoteLine;

        [SerializeField] YachtPointEnum pointType;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text pointText;

        // What the dice alone gave, left of the score box; the score box shows the score after stickers.
        [SerializeField] TMP_Text dicePointText;
        [SerializeField] SimpleButton pointButton;

        // In the prefab: the category figure, the red circle behind the score (off until the row is under the
        // pointer), the row's own image (its tint) and the stamp that says what the row's stickers do.
        [SerializeField] Image categoryArt;
        [SerializeField] Image circle;
        [SerializeField] Image tint;
        [SerializeField] RectTransform badge;
        [SerializeField] TMP_Text badgeText;
        [SerializeField] LayoutElement badgeLayout;

        static readonly Color RowTintColor = new(CasinoTheme.Stamp.r, CasinoTheme.Stamp.g, CasinoTheme.Stamp.b, 0.07f);
        const float BadgePadding = 14f;

        ScoreBoxState state = ScoreBoxState.Empty;
        bool boosted;
        bool hovered;

        int slotIndex = -1;

        public YachtPointEnum PointType => pointType;
        public bool IsCommitted { get; private set; }
        public int Points { get; private set; }
        public int BasePoints { get; private set; }

        void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TopValuesChanged += RefreshDisplay;
                GameManager.Instance.CategoryScoresChanged += RefreshDisplay;
                GameManager.Instance.RerollsChanged += RefreshDisplay;

                if (GameManager.Instance.Stickers != null)
                    GameManager.Instance.Stickers.ModifiersChanged += RefreshDisplay;
            }

            if (pointButton != null)
                pointButton.OnClick += CommitScore;

            Localization.Changed += ApplyCategoryLabel;
            RefreshDisplay();
        }

        void OnDisable()
        {
            Localization.Changed -= ApplyCategoryLabel;

            if (pointButton != null)
                pointButton.OnClick -= CommitScore;

            if (GameManager.Instance == null)
                return;

            GameManager.Instance.TopValuesChanged -= RefreshDisplay;
            GameManager.Instance.CategoryScoresChanged -= RefreshDisplay;
            GameManager.Instance.RerollsChanged -= RefreshDisplay;

            if (GameManager.Instance.Stickers != null)
                GameManager.Instance.Stickers.ModifiersChanged -= RefreshDisplay;
        }

        void CommitScore()
        {
            if (GameManager.Instance == null || IsCommitted)
                return;

            GameManager.Instance.TryCommitSlotScore(slotIndex);
        }

        public void Setup(YachtPointEnum type, int index)
        {
            slotIndex = index;
            pointType = type;
            RefreshDisplay();
        }

        public void RefreshDisplay()
        {
            ApplyCategoryLabel();
            ApplyScoreLabel();
            ApplyButtonState();
            ApplyBadge();
            RefreshArt();
        }

        /// <summary>Restores what a shared theme pass paints over: the figure, the clear score cell and the look.</summary>
        public void RefreshArt()
        {
            Sprite sprite = CasinoArt.ScoreIcon(pointType);
            categoryArt.sprite = sprite;
            categoryArt.enabled = sprite != null;

            if (pointButton != null)
            {
                // The score has no box: the cell only catches the click.
                if (pointButton.TryGetComponent(out Image hitArea))
                {
                    hitArea.sprite = null;
                    hitArea.color = Color.clear;
                    hitArea.raycastTarget = true;
                }
                if (pointButton.TryGetComponent(out Button button))
                    button.transition = Selectable.Transition.None;
            }

            ApplyLook();
        }

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
        {
            hovered = true;
            ApplyLook();
        }

        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
        {
            hovered = false;
            ApplyLook();
        }

        /// <summary>Writes the score in the given state. The pointer only turns a preview into the hover look.</summary>
        internal void ShowLook(ScoreBoxState next, bool isBoosted)
        {
            state = next;
            boosted = isBoosted;
            ApplyLook();
        }

        void ApplyLook()
        {
            bool underPointer = hovered && state == ScoreBoxState.Preview && CanCommitScore();
            ScoreBoxLook look = ScoreBoxStyle.For(underPointer ? ScoreBoxState.Hover : state, boosted);
            pointText.color = look.Text;
            circle.enabled = look.Circle;
            tint.color = look.RowTint ? RowTintColor : Color.clear;
            dicePointText.color = state == ScoreBoxState.Empty ? CasinoTheme.NoteLine : CasinoTheme.NoteInkSoft;
        }

        void ApplyBadge()
        {
            StickerBoard board = GameManager.Instance != null ? GameManager.Instance.Stickers : null;
            ShowBadge(board != null ? StickerText.RowBadge(pointType, board.Applied) : string.Empty);
        }

        /// <summary>Shows the stamp with <paramref name="text"/>, or hides it when the text is empty.</summary>
        internal void ShowBadge(string text)
        {
            bool shown = !string.IsNullOrEmpty(text);
            badge.gameObject.SetActive(shown);
            if (!shown)
                return;

            badgeText.text = text;
            badgeText.color = CasinoTheme.Stamp;
            // The stamp is as wide as its text; the name gets what is left of the row.
            float width = badgeText.GetPreferredValues(text).x + BadgePadding;
            badgeLayout.minWidth = badgeLayout.preferredWidth = width;
        }

        void ApplyCategoryLabel()
        {
            if (nameText == null)
                return;

            nameText.text = YachtScoreRules.GetDisplayName(pointType);
        }

        void ApplyScoreLabel()
        {
            if (pointText == null)
                return;

            if (GameManager.Instance == null)
            {
                ApplyEmptyScore();
                return;
            }

            if (GameManager.Instance.IsSlotScored(slotIndex))
            {
                GameManager.Instance.TryGetSlotScore(slotIndex, out int score);
                GameManager.Instance.TryGetSlotDiceScore(slotIndex, out int diceScore);
                ApplyCommittedScore(score, diceScore);
                return;
            }

            if (GameManager.Instance.TopValues.Count == 0)
            {
                ApplyEmptyScore();
                return;
            }

            ApplyPreviewScore();
        }

        void ApplyCommittedScore(int score, int diceScore)
        {
            IsCommitted = true;
            ShowScores(score, diceScore, ScoreBoxState.Committed);
        }

        // A score that stickers changed is written in red (ScoreBoxStyle).
        void ShowScores(int score, int diceScore, ScoreBoxState next)
        {
            Points = score;
            BasePoints = diceScore;
            pointText.text = score.ToString();
            dicePointText.text = diceScore.ToString();
            ShowLook(next, score != diceScore);
        }

        void ApplyPreviewScore()
        {
            IsCommitted = false;

            if (GameManager.Instance == null)
            {
                ApplyEmptyScore();
                return;
            }

            ScoreResult result = slotIndex < 0
                ? ScoreResult.Invalid
                : GameManager.Instance.EvaluateSlotScore(slotIndex);
            if (!result.IsValid)
            {
                ApplyEmptyScore();
                return;
            }

            ShowScores(result.DisplayScore, result.BaseScore, ScoreBoxState.Preview);
        }

        void ApplyEmptyScore()
        {
            IsCommitted = false;
            Points = 0;
            BasePoints = 0;
            pointText.text = EmptyHandScore;
            dicePointText.text = EmptyHandScore;
            ShowLook(ScoreBoxState.Empty, false);
        }

        void ApplyButtonState()
        {
            if (pointButton == null)
                return;

            pointButton.SetInteractable(CanCommitScore());
        }

        bool CanCommitScore()
        {
            if (slotIndex < 0 || IsCommitted || GameManager.Instance == null)
                return false;

            if (GameManager.Instance.IsSlotScored(slotIndex))
                return false;

            return GameManager.Instance.EvaluateSlotScore(slotIndex).IsValid;
        }
    }
}
