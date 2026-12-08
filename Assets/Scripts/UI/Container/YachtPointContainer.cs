using System.Collections.Generic;
using DieDiceDie.Score;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie
{
    public class YachtPointContainer : MonoBehaviour
    {
        static readonly Color CommittedScoreColor = new(0.1f, 0.1f, 0.1f, 1f);
        static readonly Color PreviewScoreColor = new(0.35f, 0.35f, 0.35f, 1f);
        static readonly Color EmptyScoreColor = new(0.35f, 0.35f, 0.35f, 0.5f);
        // Applied category stickers: small icons in the gap between the name and the score box.
        static readonly Vector2 StickerIconsMin = new(0.545f, 0.1f);
        static readonly Vector2 StickerIconsMax = new(0.635f, 0.9f);

        [SerializeField] YachtPointEnum pointType;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text pointText;
        [SerializeField] SimpleButton pointButton;

        int slotIndex = -1;
        RectTransform stickerIcons;
        readonly List<RawImage> stickerIconImages = new();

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
            ApplyStickerIcons();
        }

        // The icons are sized in pixels from the row's height: lay them out again when the row is resized.
        void OnRectTransformDimensionsChange()
        {
            if (stickerIcons != null)
                ApplyStickerIcons();
        }

        void ApplyStickerIcons()
        {
            StickerBoard board = GameManager.Instance != null ? GameManager.Instance.Stickers : null;
            List<StickerId> icons = StickerArt.RowIcons(pointType, board != null ? board.Applied : null);
            if (icons.Count == 0 && stickerIcons == null)
                return;

            if (stickerIcons == null)
            {
                var go = new GameObject("StickerIcons", typeof(RectTransform));
                stickerIcons = (RectTransform)go.transform;
                stickerIcons.SetParent(transform, false);
                stickerIcons.anchorMin = StickerIconsMin;
                stickerIcons.anchorMax = StickerIconsMax;
                stickerIcons.offsetMin = stickerIcons.offsetMax = Vector2.zero;
            }

            while (stickerIconImages.Count < icons.Count)
            {
                var go = new GameObject("StickerIcon", typeof(RectTransform));
                go.transform.SetParent(stickerIcons, false);
                var image = go.AddComponent<RawImage>();
                image.texture = StickerArt.Atlas;
                image.raycastTarget = false;
                stickerIconImages.Add(image);
            }

            // One square per sticker, stacked top to bottom down the gap; they overlap once there is no room.
            Rect area = stickerIcons.rect;
            float size = Mathf.Min(area.width, area.height);
            float pitch = icons.Count > 1 ? Mathf.Min(size, (area.height - size) / (icons.Count - 1)) : 0f;
            float top = 0.5f * (Mathf.Min(area.height, size + pitch * (icons.Count - 1)));
            for (int i = 0; i < stickerIconImages.Count; i++)
            {
                RawImage image = stickerIconImages[i];
                bool shown = i < icons.Count;
                image.gameObject.SetActive(shown);
                if (!shown)
                    continue;

                Rect uv = StickerArt.Uv(icons[i]);
                image.uvRect = uv;
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.sizeDelta = new Vector2(size * uv.width / uv.height, size);
                rect.anchoredPosition = new Vector2(0f, top - i * pitch);
            }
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
