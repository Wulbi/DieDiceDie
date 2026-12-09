using System;
using System.Collections.Generic;

namespace DieDiceDie.Rolls
{
    /// <summary>Single decision point for every die face; shared by the game and simulator.</summary>
    public sealed class RollResolver
    {
        readonly IReadOnlyList<IRollAdjuster> adjusters;

        public RollResolver(string condition, IReadOnlyList<IRollAdjuster> adjusters)
        {
            Condition = condition;
            this.adjusters = adjusters ?? Array.Empty<IRollAdjuster>();
        }

        public string Condition { get; }

        public static RollResolver Uniform() => new RollResolver("none", Array.Empty<IRollAdjuster>());

        public RollResolution Resolve(RollRequest request, Random random)
        {
            var dice = request.RollingFaceValues;
            var records = new List<DieRollRecord>(dice.Count);
            var indices = new int[dice.Count];
            var resolved = new List<int>(dice.Count);

            for (int d = 0; d < dice.Count; d++)
            {
                var faces = dice[d];
                var weights = new double[faces.Length];
                for (int f = 0; f < weights.Length; f++) weights[f] = 1.0;
                var baseProbs = Normalize(weights);

                var modules = new List<string>();
                List<string> noOps = null;
                foreach (var adjuster in adjusters)
                {
                    if (adjuster.Adjust(request, d, resolved.ToArray(), weights)) modules.Add(adjuster.Name);
                    else if (adjuster is IRollAdjusterNoOp reporter && reporter.LastCallWasNoOp)
                        (noOps ??= new List<string>()).Add(adjuster.Name);
                }

                var finalProbs = Normalize(weights);
                double total = Sum(weights);

                double target = random.NextDouble() * total;
                int pick = -1;
                double acc = 0;
                for (int f = 0; f < weights.Length; f++)
                {
                    if (weights[f] <= 0) continue;
                    acc += weights[f];
                    pick = f;
                    if (target < acc) break;
                }

                indices[d] = pick;
                resolved.Add(faces[pick]);
                records.Add(new DieRollRecord
                {
                    FaceValues = faces,
                    BaseProbabilities = baseProbs,
                    FinalProbabilities = finalProbs,
                    Modules = modules.ToArray(),
                    NoOpModules = noOps != null ? noOps.ToArray() : Array.Empty<string>(),
                    FaceIndex = pick,
                    Value = faces[pick],
                });
            }

            return new RollResolution { Request = request, Dice = records, FaceIndices = indices, Condition = Condition };
        }

        static double Sum(double[] weights)
        {
            double total = 0;
            foreach (var w in weights)
            {
                if (w < 0 || double.IsNaN(w) || double.IsInfinity(w))
                    throw new InvalidOperationException($"Invalid roll weight {w}: weights must be finite and non-negative.");
                total += w;
            }
            if (total <= 0) throw new InvalidOperationException("Roll weights sum to zero.");
            return total;
        }

        static double[] Normalize(double[] weights)
        {
            double total = Sum(weights);
            var probs = new double[weights.Length];
            for (int i = 0; i < probs.Length; i++) probs[i] = weights[i] / total;
            return probs;
        }
    }
}
