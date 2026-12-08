using System.Globalization;
using System.Linq;

namespace DieDiceDie
{
    /// <summary>Builds the translated opponent summary and last-play lines from language-neutral data.</summary>
    public static class OpponentText
    {
        public static string Summary(GameManager.OpponentProfileInfo p)
        {
            if (string.IsNullOrEmpty(p.BandKey))
                return string.Empty;
            string dice = p.Dice == null ? string.Empty
                : string.Join(" + ", p.Dice.Select(group => $"{group.count}×D{group.faces}"));
            return Localization.Get("ui.opponent.summary", Localization.Get(p.BandKey), dice,
                p.RerollsPerTurn.ToString(CultureInfo.InvariantCulture));
        }

        public static string LastPlay(GameManager.OpponentPlayInfo p)
        {
            if (!p.HasPlay)
                return string.Empty;

            string faces = p.Faces == null ? string.Empty : string.Join(" · ", p.Faces);
            string category = YachtScoreRules.GetDisplayName(p.Category);
            string score = p.Score.ToString(CultureInfo.InvariantCulture);
            return p.RerollsUsed == 0
                ? Localization.Get("ui.opponent.last_play", faces, category, score)
                : Localization.Get("ui.opponent.last_play_rerolls", faces, category, score,
                    p.RerollsUsed.ToString(CultureInfo.InvariantCulture));
        }
    }
}
