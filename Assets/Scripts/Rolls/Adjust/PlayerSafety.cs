using System;
using System.Collections.Generic;

namespace DieDiceDie.Rolls.Adjust
{
    /// <summary>
    /// "Never worse for the player" (spec §2, §5.3.4): a player-side adjustment may not lower any candidate
    /// category's success probability or expected score. Each candidate is given as its signed gains g per
    /// face index (<see cref="FaceUsefulness.Gains"/>), so the checks see faces that hurt it, not only
    /// faces that help it.
    /// </summary>
    public static class PlayerSafety
    {
        const double Tolerance = 1e-12;

        /// <summary>
        /// True when, for every candidate, each of these under <paramref name="after"/> is at least its value
        /// under <paramref name="before"/> (within 1e-12): (a) P(faces with g &gt; 0) — success probability,
        /// (b) Σ P·max(0, g) — expected usefulness, (c) Σ P·g — the change in the candidate's expected score.
        /// Weights need not be normalized.
        /// </summary>
        public static bool IsSafe(double[] before, double[] after, IReadOnlyList<double[]> gainsByCandidate)
        {
            if (before == null)
                throw new ArgumentNullException(nameof(before));
            if (after == null)
                throw new ArgumentNullException(nameof(after));
            if (gainsByCandidate == null)
                throw new ArgumentNullException(nameof(gainsByCandidate));
            if (before.Length != after.Length)
                throw new ArgumentException("Need one weight per face in both vectors.", nameof(after));

            double beforeSum = Sum(before);
            double afterSum = Sum(after);

            foreach (double[] g in gainsByCandidate)
            {
                if (g.Length != before.Length)
                    throw new ArgumentException("Need one gain per face.", nameof(gainsByCandidate));

                double successBefore = 0, successAfter = 0;
                double usefulBefore = 0, usefulAfter = 0;
                double expectedBefore = 0, expectedAfter = 0;
                for (int f = 0; f < g.Length; f++)
                {
                    double pBefore = before[f] / beforeSum;
                    double pAfter = after[f] / afterSum;
                    if (g[f] > 0)
                    {
                        successBefore += pBefore;
                        successAfter += pAfter;
                        usefulBefore += pBefore * g[f];
                        usefulAfter += pAfter * g[f];
                    }

                    expectedBefore += pBefore * g[f];
                    expectedAfter += pAfter * g[f];
                }

                if (successAfter < successBefore - Tolerance
                    || usefulAfter < usefulBefore - Tolerance
                    || expectedAfter < expectedBefore - Tolerance)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// The first of 1, 1/2, 1/4 … (<paramref name="halvings"/> halvings) for which
        /// base + scale·(boosted − base) passes <see cref="IsSafe"/> against base; 0 if none does.
        /// </summary>
        public static double SafeScale(double[] baseWeights, double[] boosted, IReadOnlyList<double[]> gainsByCandidate, int halvings)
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
                if (IsSafe(baseWeights, mixed, gainsByCandidate))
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
