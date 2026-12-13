using System.Collections.Generic;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;

namespace DieDiceDie
{
    public sealed class GameMasterScorePanel : BasePanel
    {
        // The rows fill the same band of the card as the player's PointZone (YachtPaperPanel), so both scorecards
        // line up side by side.
        static readonly Vector2 RowZoneMin = new(0.06f, 0.265f);
        static readonly Vector2 RowZoneMax = new(0.94f, 0.82f);

        // Heading and total ("합계" + number, as on the player's card) are in the prefab; one row prefab copy per
        // category of the current scorecard.
        [SerializeField] TMP_Text totalText;
        [SerializeField] BonusProgressView bonusProgress;
        [SerializeField] OpponentScoreRow rowPrefab;

        // Null has no stickers in the rules yet, so this strip always reads "스티커 0" and opens nothing.
        [SerializeField] StickerStripView stickerStrip;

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

            stickerStrip.Show(null);
            totalText.text = game.OpponentTotal.ToString(System.Globalization.CultureInfo.InvariantCulture);
            bonusProgress.Show(game.OpponentBonus);
            int count = game.OpponentCategories.Count;
            if (rows.Count != count)
                BuildRows(count);

            for (int i = 0; i < count; i++)
            {
                var row = rows[i];
                row.Category.text = YachtScoreRules.GetDisplayName(game.OpponentCategories[i]);
                row.Art.sprite = CasinoArt.ScoreIcon(game.OpponentCategories[i]);
                row.Art.enabled = row.Art.sprite != null;
                bool recorded = game.TryGetOpponentSlotScore(i, out int points);
                row.Score.text = recorded ? points.ToString() : YachtPointContainer.EmptyHandScore;
                // Null's card has no previews and no stickers: a row is either blank or written in ink.
                row.Score.color = ScoreBoxStyle.For(recorded ? ScoreBoxState.Committed : ScoreBoxState.Empty, false).Text;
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

        /// <summary>Row <paramref name="index"/> of <paramref name="count"/>, stacked down the row zone between the
        /// heading and the total. Its labels get the theme font (with the Korean fallback) at once.</summary>
        internal OpponentScoreRow CreateRow(int index, int count)
        {
            float top = Mathf.Lerp(RowZoneMax.y, RowZoneMin.y, (float)index / count);
            float bottom = Mathf.Lerp(RowZoneMax.y, RowZoneMin.y, (float)(index + 1) / count);
            var row = Instantiate(rowPrefab, transform, false);
            row.name = $"Row {index + 1}";
            CasinoUI.Place((RectTransform)row.transform, new Vector2(RowZoneMin.x, bottom), new Vector2(RowZoneMax.x, top));
            row.Category.color = CasinoTheme.Ink;
            row.Category.name = $"Category {index + 1}";
            row.Score.name = $"Score {index + 1}";
            CasinoTheme.ApplyFonts(row.transform);
            row.gameObject.SetActive(true);
            return row;
        }
    }
}
