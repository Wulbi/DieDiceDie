namespace DieDiceDie.UI
{
    public enum VersusLead { None, Mine, Null }

    /// <summary>What the score plate at the top of the duel screen says: who is ahead and whose turn it is.</summary>
    public static class VersusPlate
    {
        public static VersusLead Lead(int mine, int nulls)
            => mine > nulls ? VersusLead.Mine : nulls > mine ? VersusLead.Null : VersusLead.None;

        /// <summary>
        /// The string key for the middle of the plate. Once a duel is decided the result stays up, also through the
        /// dialogue beat that follows it; a dialogue beat before the first duel shows the turn that comes next.
        /// </summary>
        public static string StatusKey(GameManager.ProgressPhase phase, GameManager.DuelOutcome outcome, bool runCleared)
        {
            bool decided = phase == GameManager.ProgressPhase.RoundResult
                || phase == GameManager.ProgressPhase.Dialogue && outcome != GameManager.DuelOutcome.None;
            if (decided)
                return outcome switch
                {
                    GameManager.DuelOutcome.Win => runCleared ? "ui.duel.status.run_cleared" : "ui.duel.status.you_win_round",
                    GameManager.DuelOutcome.Tie => "ui.duel.status.draw",
                    GameManager.DuelOutcome.Loss => "ui.duel.status.run_ended",
                    _ => "ui.duel.status.interrupted"
                };

            return phase switch
            {
                GameManager.ProgressPhase.OpponentTurn => "ui.duel.turn.null",
                GameManager.ProgressPhase.Shop => "ui.duel.status.round_won",
                _ => "ui.duel.turn.mine"
            };
        }
    }
}
