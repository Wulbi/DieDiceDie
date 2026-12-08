using System;
using System.Collections.Generic;
using DieDiceDie.Decision;
using GameLogic.Enum;

namespace DieDiceDie.Rolls.Adjust
{
    public enum NearMissOutcome
    {
        /// <summary>Not the player's roll, no single candidate, or no S/A faces to work with.</summary>
        NotApplicable,
        Applied,
        /// <summary>S and A existed and a change was computed, but it failed PlayerSafety; weights restored.</summary>
        RefusedUnsafe,
    }

    /// <summary>
    /// Near-miss (spec §5.3.5): when the player's held dice point at exactly one open category, the
    /// "almost" faces A (values next to the most useful faces S) get ×k, then S is rescaled so its total
    /// probability stays what it was coming in (DDA player help runs first, §5.3.6). If the result would
    /// lower the candidate's success probability or expected score (PlayerSafety), nothing changes and the
    /// call counts as <see cref="NearMissOutcome.RefusedUnsafe"/>.
    /// </summary>
    public sealed class NearMissAdjuster : IRollAdjuster
    {
        // Faces whose usefulness is this close to the best one tie with it.
        const double TieTolerance = 1e-9;

        readonly DdaTuning _tuning;
        readonly bool _riseWhenAhead;

        public NearMissAdjuster(DdaTuning t, bool riseWhenAhead = true)
        {
            _tuning = t ?? throw new ArgumentNullException(nameof(t));
            _riseWhenAhead = riseWhenAhead;
        }

        public string Name => "nearmiss";

        /// <summary>The A-face multiplier: base k, rising toward max k with s while the player is ahead.</summary>
        public static double K(DdaReading r, DdaTuning t, bool riseWhenAhead)
        {
            if (t == null)
                throw new ArgumentNullException(nameof(t));
            return riseWhenAhead && r.Direction > 0
                ? t.nearMissBaseK + (t.nearMissMaxK - t.nearMissBaseK) * r.S
                : t.nearMissBaseK;
        }

        /// <summary>What the last <see cref="Adjust"/> call did; a refusal is a no-op the logs should count.</summary>
        public NearMissOutcome LastOutcome { get; private set; } = NearMissOutcome.NotApplicable;

        /// <summary>Adjust calls that applied near-miss since construction or <see cref="ResetCounts"/>.</summary>
        public int AppliedCount { get; private set; }

        /// <summary>Adjust calls refused by the safety check since construction or <see cref="ResetCounts"/>.</summary>
        public int RefusedCount { get; private set; }

        public void ResetCounts()
        {
            AppliedCount = 0;
            RefusedCount = 0;
        }

        public bool Adjust(RollRequest request, int dieIndex, IReadOnlyList<int> resolvedSoFar, double[] weights)
        {
            LastOutcome = Apply(request, dieIndex, resolvedSoFar, weights);
            if (LastOutcome == NearMissOutcome.Applied)
                AppliedCount++;
            else if (LastOutcome == NearMissOutcome.RefusedUnsafe)
                RefusedCount++;
            return LastOutcome == NearMissOutcome.Applied;
        }

        NearMissOutcome Apply(RollRequest request, int dieIndex, IReadOnlyList<int> resolvedSoFar, double[] weights)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));
            if (weights == null)
                throw new ArgumentNullException(nameof(weights));

            if (request.Actor != RollActor.Player || request.Intent?.Engine == null)
                return NearMissOutcome.NotApplicable;

            List<YachtPointEnum> candidates = IntentReader.Candidates(request.FixedValues, request.Intent.OpenCategories);
            if (candidates.Count != 1)
                return NearMissOutcome.NotApplicable;

            double[] gains = FaceUsefulness.Gains(request, dieIndex, resolvedSoFar, candidates[0]);
            int[] faces = request.RollingFaceValues[dieIndex];

            double best = 0;
            foreach (double g in gains)
                best = Math.Max(best, g);
            if (best <= 0)
                return NearMissOutcome.NotApplicable; // no face helps the candidate, so nothing is "almost" it

            // S and A by face value: faces sharing a value share their role.
            var useful = new HashSet<int>();
            var present = new HashSet<int>();
            for (int f = 0; f < faces.Length; f++)
            {
                present.Add(faces[f]);
                if (gains[f] >= best - TieTolerance * Math.Max(1.0, best))
                    useful.Add(faces[f]);
            }

            var almost = new HashSet<int>();
            foreach (int v in useful)
            {
                // Plain ±1 on values: the lowest and highest faces are not neighbours (no wrap).
                foreach (int n in new[] { v - 1, v + 1 })
                {
                    if (present.Contains(n) && !useful.Contains(n))
                        almost.Add(n);
                }
            }

            if (almost.Count == 0)
                return NearMissOutcome.NotApplicable;

            double k = K(DdaStrength.Of(request.State.PlayerTotal - request.State.OpponentTotal, _tuning), _tuning, _riseWhenAhead);
            var incoming = (double[])weights.Clone();

            double usefulBefore = 0, restBefore = 0;
            for (int f = 0; f < faces.Length; f++)
            {
                if (useful.Contains(faces[f]))
                    usefulBefore += incoming[f];
                else
                    restBefore += incoming[f];
            }

            double restAfter = 0;
            for (int f = 0; f < faces.Length; f++)
            {
                if (almost.Contains(faces[f]))
                    weights[f] = incoming[f] * k;
                if (!useful.Contains(faces[f]))
                    restAfter += weights[f];
            }

            // Keep P(S) = usefulBefore / (usefulBefore + restBefore): S's new total must stand to restAfter as
            // usefulBefore stood to restBefore.
            if (usefulBefore > 0 && restBefore > 0)
            {
                double scale = restAfter / restBefore;
                for (int f = 0; f < faces.Length; f++)
                {
                    if (useful.Contains(faces[f]))
                        weights[f] = incoming[f] * scale;
                }
            }

            bool changed = false;
            for (int f = 0; f < weights.Length; f++)
                changed |= weights[f] != incoming[f];

            if (!changed)
                return NearMissOutcome.NotApplicable; // A had no weight to raise

            if (PlayerSafety.IsSafe(incoming, weights, new[] { gains }))
                return NearMissOutcome.Applied;

            Array.Copy(incoming, weights, weights.Length);
            return NearMissOutcome.RefusedUnsafe;
        }
    }
}
