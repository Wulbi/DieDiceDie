using System;
using System.Collections.Generic;
using DieDiceDie.Decision;

namespace DieDiceDie.Rolls.Adjust
{
    /// <summary>
    /// DDA Null side (spec §5.3.2 "Null 확률"): tilts the opponent's face weights linearly in face value.
    /// Player behind favors low faces, player ahead favors high faces; the extreme faces reach 1 ± nullTiltMax·S.
    /// </summary>
    public sealed class NullTiltAdjuster : IRollAdjuster
    {
        readonly DdaTuning _tuning;

        public NullTiltAdjuster(DdaTuning t)
        {
            _tuning = t ?? throw new ArgumentNullException(nameof(t));
        }

        public string Name => "dda-null";

        public bool Adjust(RollRequest request, int dieIndex, IReadOnlyList<int> resolvedSoFar, double[] weights)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));
            if (weights == null)
                throw new ArgumentNullException(nameof(weights));

            if (request.Actor != RollActor.Opponent)
                return false;

            DdaReading dda = DdaStrength.Of(request.State.PlayerTotal - request.State.OpponentTotal, _tuning);
            if (dda.Direction == 0 || dda.S <= 0)
                return false;

            int[] faces = request.RollingFaceValues[dieIndex];
            int lo = int.MaxValue, hi = int.MinValue;
            foreach (int v in faces)
            {
                lo = Math.Min(lo, v);
                hi = Math.Max(hi, v);
            }
            if (hi == lo)
                return false;

            double tau = _tuning.nullTiltMax * dda.S * (dda.Direction > 0 ? 1 : -1);
            double mid = (lo + hi) / 2.0;
            double half = (hi - lo) / 2.0;
            for (int f = 0; f < weights.Length; f++)
                weights[f] *= 1 + tau * (faces[f] - mid) / half;
            return true;
        }
    }
}
