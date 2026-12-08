using System;
using System.Collections.Generic;
using GameLogic.Enum;

namespace DieDiceDie.Rolls.Adjust
{
    /// <summary>
    /// How much each face of a rolling die helps one category (spec §5.3.4):
    /// signed gain g_f = E[c | this die shows face f] − E[c | this die random], usefulness u_f = max(0, g_f).
    /// </summary>
    public static class FaceUsefulness
    {
        // Differences this small are rounding, not usefulness (keeps "no help" faces at exactly 0).
        const double Tolerance = 1e-9;

        /// <summary>
        /// One u ≥ 0 per face index of rolling die <paramref name="dieIndex"/>: the positive part of
        /// <see cref="Gains"/>. Faces with equal values get equal u.
        /// </summary>
        public static double[] For(RollRequest request, int dieIndex, IReadOnlyList<int> resolvedSoFar, YachtPointEnum category) =>
            PositivePart(Gains(request, dieIndex, resolvedSoFar, category));

        /// <summary>u_f = max(0, g_f) for each signed gain.</summary>
        public static double[] PositivePart(double[] gains)
        {
            if (gains == null)
                throw new ArgumentNullException(nameof(gains));
            var usefulness = new double[gains.Length];
            for (int f = 0; f < gains.Length; f++)
                usefulness[f] = Math.Max(0.0, gains[f]);
            return usefulness;
        }

        /// <summary>
        /// One signed gain g per face index of rolling die <paramref name="dieIndex"/>; faces with equal
        /// values get equal g, and gains within rounding of 0 are exactly 0. Under face probabilities P,
        /// Σ P·g is how far the category's expected score sits above its value with this die uniform.
        /// Known while computing: the held dice (<see cref="RollRequest.FixedValues"/>, never rerolled
        /// later) and the earlier rolling dice of this roll (<paramref name="resolvedSoFar"/>). The later
        /// rolling dice are random; afterwards RerollsRemaining − 1 rerolls aim only at the category.
        /// </summary>
        public static double[] Gains(RollRequest request, int dieIndex, IReadOnlyList<int> resolvedSoFar, YachtPointEnum category)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));
            if (request.Intent?.Engine == null)
                throw new ArgumentException("Need an intent with an expected value engine.", nameof(request));
            if (resolvedSoFar == null)
                throw new ArgumentNullException(nameof(resolvedSoFar));

            IReadOnlyList<int[]> rolling = request.RollingFaceValues;
            if (dieIndex < 0 || dieIndex >= rolling.Count)
                throw new ArgumentOutOfRangeException(nameof(dieIndex));
            if (resolvedSoFar.Count > dieIndex)
                throw new ArgumentException("Only dice before dieIndex can be resolved.", nameof(resolvedSoFar));

            IReadOnlyList<int> held = request.FixedValues;
            int heldCount = held.Count;
            int total = heldCount + rolling.Count;
            var faces = new int[total][];
            var known = new int?[total];

            // Held dice: a single face, so the engine treats them as fixed for the rest of the turn.
            for (int i = 0; i < heldCount; i++)
            {
                faces[i] = new[] { held[i] };
                known[i] = held[i];
            }

            for (int d = 0; d < rolling.Count; d++)
            {
                faces[heldCount + d] = rolling[d];
                known[heldCount + d] = d < resolvedSoFar.Count ? resolvedSoFar[d] : (int?)null;
            }

            int rerollsLeft = Math.Max(0, request.State.RerollsRemaining - 1);
            int self = heldCount + dieIndex;
            int[] dieFaces = rolling[dieIndex];

            var byValue = new Dictionary<int, double>();
            var given = new double[dieFaces.Length];
            for (int f = 0; f < dieFaces.Length; f++)
            {
                int value = dieFaces[f];
                if (!byValue.TryGetValue(value, out double expected))
                {
                    known[self] = value;
                    expected = request.Intent.Engine.CategoryExpectation(category, faces, known, rerollsLeft);
                    byValue[value] = expected;
                }

                given[f] = expected;
            }

            // E[c | die random] is the face-average of the conditionals (law of total expectation). Using
            // it instead of a separate engine call keeps the baseline consistent with the conditionals
            // even on the engine's sampled path, so a face with u > 0 is always above average.
            double random = 0;
            foreach (double e in given)
                random += e;
            random /= given.Length;

            double noise = Tolerance * Math.Max(1.0, Math.Abs(random));
            var gains = new double[given.Length];
            for (int f = 0; f < given.Length; f++)
            {
                double gain = given[f] - random;
                gains[f] = Math.Abs(gain) > noise ? gain : 0.0;
            }

            return gains;
        }
    }
}
