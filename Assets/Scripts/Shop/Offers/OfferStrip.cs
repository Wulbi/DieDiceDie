using System.Collections.Generic;

namespace DieDiceDie.Shop.Offers
{
    /// <summary>One drawn strip of offers plus what the log needs about how it was drawn.</summary>
    public sealed class OfferStrip<T>
    {
        public IReadOnlyList<T> Shown;
        /// <summary>First-draw probability of each shown item under base weights (base / pool total).</summary>
        public double[] BaseProbs;
        /// <summary>First-draw probability of each shown item under final weights (final / pool total).</summary>
        public double[] FinalProbs;
        /// <summary>Probability that the first item is top, under base and final weights (0 without a strategy).</summary>
        public double TopProbBase, TopProbFinal;
        /// <summary>Modules that changed at least one pool weight ("strategy", "pity", "reject").</summary>
        public IReadOnlyList<string> Modules;
        public int PityAtDraw;
        /// <summary>The strip held a top item (always false when the machine has no strategy).</summary>
        public bool HadTop;
    }
}
