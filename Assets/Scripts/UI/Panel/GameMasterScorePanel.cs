using System.Collections.Generic;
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

        readonly List<(TMP_Text Category, TMP_Text Score)> rows = new();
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
            var background = gameObject.AddComponent<UnityEngine.UI.Image>();
            background.color = PalePaper;
            background.raycastTarget = false;
            AddLabel("Heading", "Game Master", 34f, 0.06f, 0.86f, 0.94f, 0.97f, TextAlignmentOptions.Left);
            profileText = AddLabel("Profile", string.Empty, 22f, 0.06f, 0.73f, 0.94f, 0.87f, TextAlignmentOptions.Left);
            totalText = AddLabel("Total", string.Empty, 29f, 0.06f, 0.04f, 0.94f, 0.14f, TextAlignmentOptions.Right);
        }

        void OnEnable()
        {
            if (GameManager.Instance == null)
                return;
            GameManager.Instance.DuelChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.DuelChanged -= Refresh;
        }

        void Refresh()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;

            profileText.text = game.OpponentProfileSummary;
            totalText.text = $"Total   {game.OpponentTotal}";
            int count = game.OpponentCategories.Count;
            if (rows.Count != count)
                BuildRows(count);

            for (int i = 0; i < count; i++)
            {
                var row = rows[i];
                row.Category.text = YachtScoreRules.GetDisplayName(game.OpponentCategories[i]);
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
                Destroy(row.Category.gameObject);
                Destroy(row.Score.gameObject);
            }
            rows.Clear();

            for (int i = 0; i < count; i++)
            {
                float top = Mathf.Lerp(0.72f, 0.16f, (float)i / count);
                float bottom = Mathf.Lerp(0.72f, 0.16f, (float)(i + 1) / count);
                rows.Add((
                    AddLabel($"Category {i + 1}", string.Empty, 26f, 0.06f, bottom, 0.72f, top, TextAlignmentOptions.Left),
                    AddLabel($"Score {i + 1}", string.Empty, 28f, 0.74f, bottom, 0.94f, top, TextAlignmentOptions.Right)));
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
            if (font != null)
                label.font = font;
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
