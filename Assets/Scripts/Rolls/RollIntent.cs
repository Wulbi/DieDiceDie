using System.Collections.Generic;
using DieDiceDie.Decision;
using GameLogic.Enum;

namespace DieDiceDie.Rolls
{
    /// <summary>What the rolling player can still score and how to value it (input for adjusters).</summary>
    public sealed class RollIntent
    {
        public RollIntent(IReadOnlyList<YachtPointEnum> openCategories, ExpectedValueEngine engine)
        {
            OpenCategories = openCategories;
            Engine = engine;
        }

        public IReadOnlyList<YachtPointEnum> OpenCategories { get; }
        public ExpectedValueEngine Engine { get; }
    }
}
