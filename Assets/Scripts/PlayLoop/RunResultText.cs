using System.Globalization;
using DieDiceDie.Dialogue;

namespace DieDiceDie.PlayLoop
{
    /// <summary>
    /// The values the run result screen shows, taken when the run ended (before a new run resets them), plus the
    /// Null dialogue event chosen for it (null when none exists).
    /// </summary>
    public readonly struct RunResultSummary
    {
        public readonly bool Cleared;
        public readonly int ReachedDuel, DuelCount, PlayerTotal, OpponentTotal, TotalGamePoint;
        public readonly string NullEventId;

        public RunResultSummary(bool cleared, int reachedDuel, int duelCount, int playerTotal, int opponentTotal,
            int totalGamePoint, string nullEventId)
        {
            Cleared = cleared;
            ReachedDuel = reachedDuel;
            DuelCount = duelCount;
            PlayerTotal = playerTotal;
            OpponentTotal = opponentTotal;
            TotalGamePoint = totalGamePoint;
            NullEventId = nullEventId;
        }
    }

    /// <summary>Lines of the run result screen in the current language (<c>ui.run_result.*</c> keys).</summary>
    public static class RunResultText
    {
        public static string Title(RunResultSummary s) =>
            Localization.Get(s.Cleared ? "ui.run_result.title.clear" : "ui.run_result.title.loss");

        public static string Reached(RunResultSummary s) =>
            Localization.Get("ui.run_result.reached", Number(s.ReachedDuel), Number(s.DuelCount));

        public static string ThisDuel(RunResultSummary s) =>
            Localization.Get("ui.run_result.this_duel", Number(s.PlayerTotal), Number(s.OpponentTotal));

        public static string Total(RunResultSummary s) =>
            Localization.Get("ui.run_result.total", Number(s.TotalGamePoint));

        /// <summary>Null's run end dialogue as one quoted paragraph; empty when the event has no lines.</summary>
        public static string NullLine(RunResultSummary s)
        {
            string text = GameMasterDialogue.GetEventText(s.NullEventId);
            return string.IsNullOrEmpty(text) ? string.Empty : Localization.Get("ui.run_result.null_says", text);
        }

        static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
