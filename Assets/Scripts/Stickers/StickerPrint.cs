using System.Collections.Generic;

namespace DieDiceDie.Stickers
{
    /// <summary>One printed strip of three sticker cards plus the odds it was drawn with (for logs and analysis).</summary>
    public sealed class StickerPrint
    {
        public IReadOnlyList<StickerId> Shown { get; }

        /// <summary>Per shown card: probability it would be the first card drawn from the full pool under base weights.</summary>
        public double[] BaseProbs { get; }

        /// <summary>Same, under the final (module-adjusted) weights.</summary>
        public double[] FinalProbs { get; }

        /// <summary>Summed first-draw probability of Top-tier stickers (base / final weights).</summary>
        public double TopProbBase { get; }
        public double TopProbFinal { get; }

        /// <summary>Summed first-draw probability of Top+Weaker-tier stickers (base / final weights).</summary>
        public double StrategyProbBase { get; }
        public double StrategyProbFinal { get; }

        /// <summary>Modules that actually changed at least one weight, in order strategy, pity, reject.</summary>
        public IReadOnlyList<string> Modules { get; }

        public StrategyProfile Profile { get; }
        public int PityAtPrint { get; }

        public StickerPrint(IReadOnlyList<StickerId> shown, double[] baseProbs, double[] finalProbs,
            double topProbBase, double topProbFinal, double strategyProbBase, double strategyProbFinal,
            IReadOnlyList<string> modules, StrategyProfile profile, int pityAtPrint)
        {
            Shown = shown;
            BaseProbs = baseProbs;
            FinalProbs = finalProbs;
            TopProbBase = topProbBase;
            TopProbFinal = topProbFinal;
            StrategyProbBase = strategyProbBase;
            StrategyProbFinal = strategyProbFinal;
            Modules = modules;
            Profile = profile;
            PityAtPrint = pityAtPrint;
        }
    }
}
