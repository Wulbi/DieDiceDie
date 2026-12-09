using System.Collections.Generic;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;

namespace DieDiceDie
{
    public sealed class GameMasterScorePanel : BasePanel
    {
        static readonly Color Ink = new(0.16f, 0.19f, 0.22f);
        static readonly Color MutedInk = new(0.34f, 0.37f, 0.40f);
        static readonly Color PalePaper = new(0.92f, 0.93f, 0.89f);

        [SerializeField] TMP_FontAsset font;

        readonly List<(TMP_Text Category, TMP_Text Score, UnityEngine.UI.Image Art)> rows = new();
        TMP_Text profileText;
        TMP_Text totalText;

        public override UIPanelType TypeOfPanel => UIPanelType.OPPONENT_SCORE_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;

        public override void OnEnter(params object[] data)
        {
            gameObject.SetActive(true);
            DieDiceDie.UI.CasinoTheme.Apply(transform, true);
        }
        public override void OnExit() => gameObject.SetActive(false);
        public override void OnClose() => UIManager.Instance.ClosePanel(TypeOfPanel);

        void Awake()
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(0.78f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(0f, 80f);
            rect.offsetMax = new Vector2(-16f, -80f);

            var background = gameObject.AddComponent<UnityEngine.UI.Image>();
            background.color = PalePaper;
            background.raycastTarget = false;
            AddLabel("Heading", "Null", 34f, 0.06f, 0.90f, 0.94f, 0.97f, TextAlignmentOptions.Left)
                .gameObject.AddComponent<LocalizedText>().SetKey("ui.opponent.heading");
            profileText = AddLabel("Last Play", string.Empty, 18f, 0.06f, 0.16f, 0.94f, 0.23f, TextAlignmentOptions.Left);
            profileText.textWrappingMode = TextWrappingModes.Normal;
            profileText.overflowMode = TextOverflowModes.Ellipsis;
            totalText = AddLabel("Total", string.Empty, 40f, 0.06f, 0.04f, 0.94f, 0.14f, TextAlignmentOptions.Right);
        }

        void OnEnable()
        {
            Localization.Changed += Refresh;
            if (GameManager.Instance == null)
                return;
            GameManager.Instance.DuelChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Localization.Changed -= Refresh;
            if (GameManager.Instance != null)
                GameManager.Instance.DuelChanged -= Refresh;
        }

        void Refresh()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;

            profileText.text = game.OpponentLastPlayInfo.HasPlay
                ? $"Null: {OpponentText.LastPlay(game.OpponentLastPlayInfo)}"
                : OpponentText.Summary(game.OpponentProfile);
            totalText.text = Localization.Get("ui.opponent.total",
                game.OpponentTotal.ToString(System.Globalization.CultureInfo.InvariantCulture));
            int count = game.OpponentCategories.Count;
            if (rows.Count != count)
                BuildRows(count);

            for (int i = 0; i < count; i++)
            {
                var row = rows[i];
                row.Category.text = YachtScoreRules.GetDisplayName(game.OpponentCategories[i]);
                row.Art.sprite = CasinoArt.ScoreRow(game.OpponentCategories[i]);
                row.Art.enabled = row.Art.sprite != null;
                bool recorded = game.TryGetOpponentSlotScore(i, out int points);
                row.Score.text = recorded ? points.ToString() : "—";
                row.Score.color = recorded ? Ink : MutedInk;
            }
        }

        void BuildRows(int count)
        {
            foreach (var row in rows)
            {
                row.Category.gameObject.SetActive(false);
                row.Score.gameObject.SetActive(false);
                row.Art.gameObject.SetActive(false);
                Destroy(row.Category.gameObject);
                Destroy(row.Score.gameObject);
                Destroy(row.Art.gameObject);
            }
            rows.Clear();

            for (int i = 0; i < count; i++)
            {
                float top = Mathf.Lerp(0.84f, 0.24f, (float)i / count);
                float bottom = Mathf.Lerp(0.84f, 0.24f, (float)(i + 1) / count);
                var artRect = CasinoUI.Rect("Category Art", transform,
                    new Vector2(0.04f, bottom), new Vector2(0.96f, top));
                var art = artRect.gameObject.AddComponent<UnityEngine.UI.Image>();
                art.raycastTarget = false;
                art.preserveAspect = true;
                rows.Add((
                    AddLabel($"Category {i + 1}", string.Empty, 24f, 0.32f, bottom, 0.63f, top, TextAlignmentOptions.Center),
                    AddLabel($"Score {i + 1}", string.Empty, 28f, 0.75f, bottom, 0.94f, top, TextAlignmentOptions.Center), art));
            }
        }

        TMP_Text AddLabel(string objectName, string content, float maxSize, float left, float bottom,
            float right, float top, TextAlignmentOptions alignment)
        {
            var label = new GameObject(objectName, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(transform, false);
            label.rectTransform.anchorMin = new Vector2(left, bottom);
            label.rectTransform.anchorMax = new Vector2(right, top);
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            TMP_FontAsset themedFont = CasinoTheme.FontFor(objectName);
            if (themedFont != null || font != null)
                label.font = themedFont != null ? themedFont : font;
            label.text = content;
            label.alignment = alignment;
            label.color = Ink;
            label.raycastTarget = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12f;
            label.fontSizeMax = maxSize;
            return label;
        }
    }
}
