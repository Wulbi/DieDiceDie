using System;

namespace DieDiceDie.PlayLoop
{
    /// <summary>One duel of the run on the result sheet: won, the one the run ended on, or never reached.</summary>
    public enum PipState { Won, Lost, Ahead }

    /// <summary>The row of duel pips on the run result sheet.</summary>
    public static class RunPips
    {
        /// <summary>
        /// One state per duel of a run of <paramref name="total"/> duels that ended on duel <paramref name="reached"/>
        /// (1-based). A cleared run is all won; otherwise the duels before the last are won, the last is lost and the
        /// rest were never reached.
        /// </summary>
        public static PipState[] For(int reached, int total, bool cleared)
        {
            var pips = new PipState[Math.Max(total, 0)];
            for (int i = 0; i < pips.Length; i++)
                pips[i] = cleared || i < reached - 1 ? PipState.Won
                    : i == reached - 1 ? PipState.Lost
                    : PipState.Ahead;
            return pips;
        }
    }
}
