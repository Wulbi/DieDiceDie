using System.Collections.Generic;

namespace DieDiceDie.Rolls
{
    public sealed class DieRollRecord
    {
        public int[] FaceValues;
        public double[] BaseProbabilities;
        public double[] FinalProbabilities;
        public string[] Modules;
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
