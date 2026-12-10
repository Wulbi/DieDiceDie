using System;
using System.Collections.Generic;
using DieDiceDie.Rolls;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Decision
{
    public sealed class NullTurnInput
    {
        public IReadOnlyList<int[]> Faces;
        public IReadOnlyList<YachtPointEnum> Categories;
        public ScorecardState Sheet;
        public int RerollLimit;
        public RollState State;
        public double Tolerance;
    }

    public sealed class NullTurnResult
    {
        public int[] Faces;
        public int RerollsUsed;
        public int Slot;
        public int Score;
        public int Decisions;
        public int SubOptimalDecisions;
        public double EvLoss;
        public List<double> DecisionLosses = new List<double>();
    }

    /// <summary>
    /// Plans Null's turn by expected value, allowing "plausible slack": at each keep decision any option
    /// within the tolerance of the best is acceptable, and the one keeping the most dice is taken. The options
    /// are <see cref="ExpectedValueEngine.EvaluateKeeps"/>'s, so Null holds at most five dice like the player.
    /// </summary>
    public static class NullTurnPlanner
    {
        /// <summary>A keep decision counts as sub-optimal only when its expected-score loss exceeds this (float noise).</summary>
        public const double LossEpsilon = 1e-9;

        /// <summary>
        /// Null's keep tolerance (spec 5.2, 5.3.2). Knob off: always ε_band. Knob on: 0 while the player is ahead
        /// (always the best keep), ε_band + ε_dda·s while the player is behind, ε_band inside the dead zone.
        /// </summary>
        public static double Tolerance(DdaReading r, double bandEpsilon, DdaTuning t, bool behaviorKnob)
        {
            if (!behaviorKnob)
                return bandEpsilon;
            if (r.Direction > 0)
                return 0;
            return bandEpsilon + (r.Direction < 0 ? t.nullEpsilonDda * r.S : 0);
        }

        public static NullTurnResult Plan(NullTurnInput input, ExpectedValueEngine engine, RollResolver resolver,
            Random random, List<RollResolution> rolls)
        {
            int count = input.Faces.Count;
            var result = new NullTurnResult { Faces = new int[count] };
            var values = new int[count];
            var open = new List<YachtPointEnum>();
            for (int i = 0; i < input.Sheet.SlotCount; i++)
            {
                if (!input.Sheet.GetScore(i).HasValue)
                    open.Add(input.Categories[i]);
            }

            var all = new List<int>(count);
            for (int i = 0; i < count; i++)
                all.Add(i);
            Resolve(input, all, resolver, input.RerollLimit + 1, random, rolls, result.Faces, values);

            while (result.RerollsUsed < input.RerollLimit)
            {
                int rerollsLeft = input.RerollLimit - result.RerollsUsed;
                IReadOnlyList<KeepOption> options = engine.EvaluateKeeps(input.Faces, values, rerollsLeft, open);
                double best = double.NegativeInfinity;
                foreach (KeepOption o in options)
                    best = Math.Max(best, o.Expected);

                int chosen = -1;
                for (int i = 0; i < options.Count; i++)
                {
                    KeepOption o = options[i];
                    if (best - o.Expected > Math.Max(0, input.Tolerance) + 1e-12)
                        continue;
                    if (chosen < 0 || o.KeptCount > options[chosen].KeptCount
                        || (o.KeptCount == options[chosen].KeptCount && o.Expected > options[chosen].Expected))
                        chosen = i;
                }

                double loss = Math.Max(0, best - options[chosen].Expected);
                result.Decisions++;
                result.DecisionLosses.Add(loss);
                if (loss > LossEpsilon)
                {
                    result.SubOptimalDecisions++;
                    result.EvLoss += loss;
                }

                bool[] keep = options[chosen].Keep;
                var rolling = new List<int>(count);
                for (int i = 0; i < count; i++)
                {
                    if (!keep[i])
                        rolling.Add(i);
                }

                if (rolling.Count == 0)
                    break;
                Resolve(input, rolling, resolver, rerollsLeft, random, rolls, result.Faces, values);
                result.RerollsUsed++;
            }

            SlotChoice slot = engine.ChooseSlot(input.Categories, input.Sheet, values);
            result.Slot = slot.Slot;
            result.Score = slot.Score;
            return result;
        }

        static void Resolve(NullTurnInput input, List<int> rolling, RollResolver resolver, int rerollsRemaining,
            Random random, List<RollResolution> rolls, int[] faces, int[] values)
        {
            var rollingFaceValues = new List<int[]>(rolling.Count);
            foreach (int i in rolling)
                rollingFaceValues.Add(input.Faces[i]);

            var fixedValues = new List<int>(input.Faces.Count - rolling.Count);
            for (int i = 0, r = 0; i < input.Faces.Count; i++)
            {
                if (r < rolling.Count && rolling[r] == i)
                    r++;
                else
                    fixedValues.Add(values[i]);
            }

            RollState s = input.State;
            var request = new RollRequest(RollActor.Opponent, rollingFaceValues, fixedValues,
                new RollState(s.Duel, s.Turn, rerollsRemaining, s.PlayerTotal, s.OpponentTotal));
            RollResolution resolution = resolver.Resolve(request, random);
            rolls?.Add(resolution);

            for (int r = 0; r < rolling.Count; r++)
            {
                int i = rolling[r];
                faces[i] = resolution.FaceIndices[r];
                values[i] = input.Faces[i][faces[i]];
            }
        }
    }
}
