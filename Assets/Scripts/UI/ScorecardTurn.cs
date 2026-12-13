namespace DieDiceDie.UI
{
    /// <summary>Which scorecard is playing: the stamp goes on that one and the other dims.</summary>
    public static class ScorecardTurn
    {
        /// <summary>The player's card is active while they play, Null's while Null plays. Otherwise neither.</summary>
        public static bool IsActive(bool isPlayerCard, GameManager.ProgressPhase phase)
            => phase == (isPlayerCard ? GameManager.ProgressPhase.Playing : GameManager.ProgressPhase.OpponentTurn);

        /// <summary>A card waits (dims) only while the other card is active.</summary>
        public static bool IsWaiting(bool isPlayerCard, GameManager.ProgressPhase phase)
            => IsActive(!isPlayerCard, phase);
    }
}
