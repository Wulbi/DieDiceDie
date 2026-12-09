using System;
using DieDiceDie.Rolls;

namespace DieDiceDie.Decision
{
    /// <summary>
    /// The DDA comparison point of one duel turn (spec §5.3.1): both totals taken at the start of the player's
    /// turn t, when both sides have finished t − 1 turns. Every roll of turn t — the player's and Null's — is
    /// built from this one reading, so both sides' adjusters (which read the gap from <see cref="RollState"/>) and
    /// Null's behaviour tolerance see the same gap. Take it once per turn, before the player's first roll, and
    /// keep it through Null's turn; do not re-read live totals after the player has recorded turn t.
    /// </summary>
    public readonly struct TurnStartReading
    {
        TurnStartReading(int duel, int turn, int playerTotal, int opponentTotal, DdaReading dda)
        {
            Duel = duel;
            Turn = turn;
            PlayerTotal = playerTotal;
            OpponentTotal = opponentTotal;
            Dda = dda;
        }

        public int Duel { get; }
        public int Turn { get; }
        public int PlayerTotal { get; }
        public int OpponentTotal { get; }
        /// <summary>DDA strength and direction of the gap PlayerTotal − OpponentTotal.</summary>
        public DdaReading Dda { get; }

        /// <summary>S × direction: negative when the player is behind.</summary>
        public double SignedStrength => Dda.S * Dda.Direction;

        /// <summary>Call at the start of turn <paramref name="turn"/>, before either side has played it.</summary>
        public static TurnStartReading Take(int duel, int turn, int playerTotal, int opponentTotal, DdaTuning tuning)
        {
            if (tuning == null)
                throw new ArgumentNullException(nameof(tuning));
            return new TurnStartReading(duel, turn, playerTotal, opponentTotal,
                DdaStrength.Of(playerTotal - opponentTotal, tuning));
        }

        /// <summary>The state of one roll this turn, for either side.</summary>
        /// <param name="rerollsRemaining">Rolls left this turn including this one.</param>
        public RollState StateFor(int rerollsRemaining) =>
            new RollState(Duel, Turn, rerollsRemaining, PlayerTotal, OpponentTotal);
    }
}
