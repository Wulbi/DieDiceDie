using System.Collections.Generic;
using DieDiceDie.Decision;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Sim
{
    /// <summary>Plays by expected value: the best keep of <see cref="ExpectedValueEngine.EvaluateKeeps"/>, then the best slot.</summary>
    public sealed class EvBot : IPlayerBot
    {
        // Options this close to the best count as ties; ties keep more dice (stop sooner).
        const double TieTolerance = 1e-12;

        public bool[] ChooseKeep(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, int rerollsLeft,
            IReadOnlyList<YachtPointEnum> open, ExpectedValueEngine engine)
        {
            IReadOnlyList<KeepOption> options = engine.EvaluateKeeps(faces, values, rerollsLeft, open);
            double best = double.NegativeInfinity;
            foreach (KeepOption o in options)
            {
                if (o.Expected > best)
                    best = o.Expected;
            }

            int chosen = -1;
            for (int i = 0; i < options.Count; i++)
            {
                if (best - options[i].Expected > TieTolerance)
                    continue;
                if (chosen < 0 || options[i].KeptCount > options[chosen].KeptCount)
                    chosen = i;
            }

            return (bool[])options[chosen].Keep.Clone();
        }

        public int ChooseSlot(IReadOnlyList<YachtPointEnum> cats, ScorecardState sheet, IReadOnlyList<int> values,
            int rerollsLeft, ExpectedValueEngine engine)
        {
            return engine.ChooseSlot(cats, sheet, values, rerollsLeft).Slot;
        }
    }
}
