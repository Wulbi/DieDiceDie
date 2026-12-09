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

        // Heading, last play and total are in the prefab; one row prefab copy per category of the current scorecard.
        [SerializeField] TMP_Text profileText;
        [SerializeField] TMP_Text totalText;
        [SerializeField] OpponentScoreRow rowPrefab;

        readonly List<OpponentScoreRow> rows = new();

        public override UIPanelType TypeOfPanel => UIPanelType.OPPONENT_SCORE_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;

        public override void OnEnter(params object[] data)
        {
            gameObject.SetActive(true);
            DieDiceDie.UI.CasinoTheme.Apply(transform, true);
        }
        public override void OnExit() => gameObject.SetActive(false);
        public override void OnClose() => UIManager.Instance.ClosePanel(TypeOfPanel);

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
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
            rows.Clear();

            for (int i = 0; i < count; i++)
                rows.Add(CreateRow(i, count));
        }

        /// <summary>Row <paramref name="index"/> of <paramref name="count"/>, stacked down the card between the
        /// heading and the last play line. Its labels get the theme font (with the Korean fallback) at once.</summary>
        internal OpponentScoreRow CreateRow(int index, int count)
        {
            float top = Mathf.Lerp(0.84f, 0.24f, (float)index / count);
            float bottom = Mathf.Lerp(0.84f, 0.24f, (float)(index + 1) / count);
            var row = Instantiate(rowPrefab, transform, false);
            row.name = $"Row {index + 1}";
            CasinoUI.Place((RectTransform)row.transform, new Vector2(0f, bottom), new Vector2(1f, top));
            row.Category.name = $"Category {index + 1}";
            row.Score.name = $"Score {index + 1}";
            CasinoTheme.ApplyFonts(row.transform);
            row.gameObject.SetActive(true);
            return row;
        }
    }
}
