using System.Collections.Generic;

namespace DieDiceDie.Rolls
{
    /// <summary>Game state visible to roll adjusters (stage 4 inputs).</summary>
    public readonly struct RollState
    {
        public RollState(int duel, int turn, int rerollsRemaining, int playerTotal, int opponentTotal)
        {
            Duel = duel;
            Turn = turn;
            RerollsRemaining = rerollsRemaining;
            PlayerTotal = playerTotal;
            OpponentTotal = opponentTotal;
        }

        public int Duel { get; }
        public int Turn { get; }
        public int RerollsRemaining { get; }
        public int PlayerTotal { get; }
        public int OpponentTotal { get; }
    }

    /// <summary>One roll to resolve: the rolling dice's face values plus context.</summary>
    public sealed class RollRequest
    {
        public RollRequest(RollActor actor, IReadOnlyList<int[]> rollingFaceValues,
            IReadOnlyList<int> fixedValues, RollState state)
        {
            Actor = actor;
            RollingFaceValues = rollingFaceValues;
            FixedValues = fixedValues;
            State = state;
        }

        public RollActor Actor { get; }
        public IReadOnlyList<int[]> RollingFaceValues { get; }
        public IReadOnlyList<int> FixedValues { get; }
        public RollState State { get; }
    }
}
