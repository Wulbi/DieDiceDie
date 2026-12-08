using System;
using System.Collections.Generic;
using DieDiceDie.Decision;
using GameLogic.Enum;

namespace DieDiceDie.Rolls.Adjust
{
    /// <summary>
    /// DDA player side (spec §5.3.4): while the player trails, faces useful for the categories their held
    /// dice point at get likelier. Each candidate's most useful face reaches ×(1 + playerHelpMax·s); the
    /// result is scaled back (PlayerSafety.SafeScale) so no candidate ever loses, or dropped if it must.
    /// </summary>
    public sealed class PlayerHelpAdjuster : IRollAdjuster
    {
        readonly DdaTuning _tuning;

        public PlayerHelpAdjuster(DdaTuning t)
        {
            _tuning = t ?? throw new ArgumentNullException(nameof(t));
        }

        public string Name => "dda-player";

        public bool Adjust(RollRequest request, int dieIndex, IReadOnlyList<int> resolvedSoFar, double[] weights)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));
            if (weights == null)
                throw new ArgumentNullException(nameof(weights));

            if (request.Actor != RollActor.Player || request.Intent?.Engine == null)
                return false;

            DdaReading dda = DdaStrength.Of(request.State.PlayerTotal - request.State.OpponentTotal, _tuning);
            if (dda.Direction >= 0 || dda.S <= 0)
                return false;

            List<YachtPointEnum> candidates = IntentReader.Candidates(request.FixedValues, request.Intent.OpenCategories);
            if (candidates.Count == 0)
                return false;

            // Signed gains once per candidate: their positive part drives the boost, the whole goes to the safety check.
            var gains = new List<double[]>(candidates.Count);
            var v = new double[weights.Length];
            foreach (YachtPointEnum c in candidates)
            {
                double[] g = FaceUsefulness.Gains(request, dieIndex, resolvedSoFar, c);
                gains.Add(g);
                double[] u = FaceUsefulness.PositivePart(g);

                double max = 0;
                foreach (double x in u)
                    max = Math.Max(max, x);
                if (max <= 0)
                    continue; // no face helps this candidate: it adds nothing (and no division by zero)

                for (int f = 0; f < v.Length; f++)
                    v[f] = Math.Max(v[f], u[f] / max);
            }

            double strength = _tuning.playerHelpMax * dda.S;
            var boosted = new double[weights.Length];
            bool any = false;
            for (int f = 0; f < weights.Length; f++)
            {
                boosted[f] = weights[f] * (1 + strength * v[f]);
                any |= boosted[f] != weights[f];
            }

            if (!any)
                return false;

            double scale = PlayerSafety.SafeScale(weights, boosted, gains, _tuning.safetyHalvings);
            if (scale <= 0)
                return false;

            for (int f = 0; f < weights.Length; f++)
                weights[f] += scale * (boosted[f] - weights[f]);
            return true;
        }
    }
}
