using System.Collections.Generic;

namespace DieDiceDie.Rolls
{
    public sealed class DieRollRecord
    {
        public int[] FaceValues;
        public double[] BaseProbabilities;
        public double[] FinalProbabilities;
        public string[] Modules;
        /// <summary>Modules that computed a change for this die and declined it (<see cref="IRollAdjusterNoOp"/>).</summary>
        public string[] NoOpModules;
        public int FaceIndex;
        public int Value;
    }

    public sealed class RollResolution
    {
        public RollRequest Request;
        public IReadOnlyList<DieRollRecord> Dice;
        public int[] FaceIndices;
        public string Condition;
    }
}
