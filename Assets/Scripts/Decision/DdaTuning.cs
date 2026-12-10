using System;

namespace DieDiceDie.Decision
{
    [Serializable]
    public sealed class DdaTuning
    {
        public int deadZone = 5;
        public int fullAt = 25;
        public double nullTiltMax = 0.2;      // weight ratio (1+0.2)/(1-0.2)=1.5
        public double playerHelpMax = 0.25;   // most useful face x1.25
        public double nearMissBaseK = 2.0, nearMissMaxK = 3.0;
        public double nullEpsilonDda = 3.0;   // extra tolerance in points, tuned by simulation
        public int safetyHalvings = 4;
    }

    public readonly struct DdaReading
    {
        public DdaReading(double s, int direction)
        {
            S = s;
            Direction = direction;
        }

        public double S { get; }
        /// <summary>-1 player behind, +1 player ahead, 0 none.</summary>
        public int Direction { get; }
    }

    public static class DdaStrength
    {
        public static DdaReading Of(int playerMinusNull, DdaTuning t)
        {
            int gap = Math.Abs(playerMinusNull);
            if (gap <= t.deadZone)
                return new DdaReading(0, 0);
            double s = t.fullAt <= t.deadZone
                ? 1.0
                : Math.Min(1.0, (double)(gap - t.deadZone) / (t.fullAt - t.deadZone));
            return new DdaReading(s, playerMinusNull < 0 ? -1 : 1);
        }
    }
}
