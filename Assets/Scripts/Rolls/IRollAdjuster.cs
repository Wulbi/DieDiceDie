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
}
