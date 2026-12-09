using System.Collections.Generic;

namespace DieDiceDie.Rolls
{
    /// <summary>Edits a die's face weights in place; returns true if it changed anything.</summary>
    public interface IRollAdjuster
    {
        string Name { get; }
        /// <param name="resolvedSoFar">Faces already decided for earlier dice of this roll, in order.</param>
        bool Adjust(RollRequest request, int dieIndex, IReadOnlyList<int> resolvedSoFar, double[] weights);
    }

    /// <summary>
    /// An adjuster that can compute a change and then decline it (e.g. near-miss refused by its safety check).
    /// <see cref="RollResolver"/> records such a call in <see cref="DieRollRecord.NoOpModules"/> for the logs (spec §5.5).
    /// </summary>
    public interface IRollAdjusterNoOp
    {
        /// <summary>The last <see cref="IRollAdjuster.Adjust"/> call declined a change it had computed.</summary>
        bool LastCallWasNoOp { get; }
    }
}
