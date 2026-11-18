using DieDiceDie.Score;
using GameLogic.Enum;
using TMPro;
using UnityEngine;

namespace DieDiceDie
{
    public class YachtPointContainer : MonoBehaviour
    {
        static readonly Color CommittedScoreColor = new(0.1f, 0.1f, 0.1f, 1f);
        static readonly Color PreviewScoreColor = new(0.35f, 0.35f, 0.35f, 1f);
        static readonly Color EmptyScoreColor = new(0.35f, 0.35f, 0.35f, 0.5f);

        [SerializeField] YachtPointEnum pointType;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text pointText;
        [SerializeField] SimpleButton pointButton;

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

                if (GameManager.Instance.CategoryCharms != null)
                    GameManager.Instance.CategoryCharms.ModifiersChanged += RefreshDisplay;
            }

            if (pointButton != null)
                pointButton.OnClick += CommitScore;

            RefreshDisplay();
        }

        void OnDisable()
        {
            if (pointButton != null)
                pointButton.OnClick -= CommitScore;

            if (GameManager.Instance == null)
                return;

            GameManager.Instance.TopValuesChanged -= RefreshDisplay;
            GameManager.Instance.CategoryScoresChanged -= RefreshDisplay;

            if (GameManager.Instance.CategoryCharms != null)
                GameManager.Instance.CategoryCharms.ModifiersChanged -= RefreshDisplay;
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
                ApplyCommittedScore(GameManager.Instance.TryGetSlotScore(slotIndex, out int score)
                    ? score
                    : 0);
                return;
            }

            if (GameManager.Instance.TopValues.Count == 0)
            {
                ApplyEmptyScore();
                return;
            }

            ApplyPreviewScore();
        }

        void ApplyCommittedScore(int score)
        {
            IsCommitted = true;
            Points = score;
            BasePoints = score;
            pointText.text = score.ToString();
            pointText.color = CommittedScoreColor;
        }

        void ApplyPreviewScore()
        {
            IsCommitted = false;

            if (GameManager.Instance == null)
            {
                ApplyEmptyScore();
                return;
            }

            ScoreResult result = GameManager.Instance.EvaluateCategoryScore(pointType);
            if (!result.IsValid)
            {
                ApplyEmptyScore();
                return;
            }

            BasePoints = result.BaseScore;
            Points = result.DisplayScore;
            pointText.text = Points.ToString();
            pointText.color = PreviewScoreColor;
        }

        void ApplyEmptyScore()
        {
            IsCommitted = false;
            Points = 0;
            BasePoints = 0;
            pointText.text = "-";
            pointText.color = EmptyScoreColor;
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

            return GameManager.Instance.EvaluateCategoryScore(pointType).IsValid;
        }
    }
}
