using System;
using System.Collections.Generic;

namespace DieDiceDie.Rolls.Adjust
{
    /// <summary>
    /// "Never worse for the player" (spec §5.3.4): a player-side adjustment may not lower any candidate
    /// category's success probability (P of faces with u &gt; 0) or expected gain (Σ P·u).
    /// </summary>
    public static class PlayerSafety
    {
        const double Tolerance = 1e-12;

        /// <summary>
        /// True when, for every candidate, both measures under <paramref name="after"/> are at least those
        /// under <paramref name="before"/> (within 1e-12). Weights need not be normalized.
        /// </summary>
        public static bool IsSafe(double[] before, double[] after, IReadOnlyList<double[]> usefulnessByCandidate)
        {
            if (before == null)
                throw new ArgumentNullException(nameof(before));
            if (after == null)
                throw new ArgumentNullException(nameof(after));
            if (usefulnessByCandidate == null)
                throw new ArgumentNullException(nameof(usefulnessByCandidate));
            if (before.Length != after.Length)
                throw new ArgumentException("Need one weight per face in both vectors.", nameof(after));

            double beforeSum = Sum(before);
            double afterSum = Sum(after);

            foreach (double[] u in usefulnessByCandidate)
            {
                if (u.Length != before.Length)
                    throw new ArgumentException("Need one usefulness per face.", nameof(usefulnessByCandidate));

                double successBefore = 0, successAfter = 0, gainBefore = 0, gainAfter = 0;
                for (int f = 0; f < u.Length; f++)
                {
                    double pBefore = before[f] / beforeSum;
                    double pAfter = after[f] / afterSum;
                    if (u[f] > 0)
                    {
                        successBefore += pBefore;
                        successAfter += pAfter;
                    }

                    gainBefore += pBefore * u[f];
                    gainAfter += pAfter * u[f];
                }

                if (successAfter < successBefore - Tolerance || gainAfter < gainBefore - Tolerance)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// The first of 1, 1/2, 1/4 … (<paramref name="halvings"/> halvings) for which
        /// base + scale·(boosted − base) is safe against base; 0 if none is.
        /// </summary>
        public static double SafeScale(double[] baseWeights, double[] boosted, IReadOnlyList<double[]> u, int halvings)
        {
            if (baseWeights == null)
                throw new ArgumentNullException(nameof(baseWeights));
            if (boosted == null)
                throw new ArgumentNullException(nameof(boosted));
            if (baseWeights.Length != boosted.Length)
                throw new ArgumentException("Need one weight per face in both vectors.", nameof(boosted));

            var mixed = new double[baseWeights.Length];
            double scale = 1.0;
            for (int step = 0; step <= halvings; step++, scale /= 2)
            {
                for (int f = 0; f < mixed.Length; f++)
                    mixed[f] = baseWeights[f] + scale * (boosted[f] - baseWeights[f]);
                if (IsSafe(baseWeights, mixed, u))
                    return scale;
            }

            return 0.0;
        }

        static double Sum(double[] weights)
        {
            double total = 0;
            foreach (double w in weights)
                total += w;
            if (!(total > 0))
                throw new ArgumentException("Weights must sum to a positive number.");
            return total;
        }
    }
}
