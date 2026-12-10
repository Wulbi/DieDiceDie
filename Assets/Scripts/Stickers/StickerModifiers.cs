using System.Collections.Generic;
using DieDiceDie.Score;

namespace DieDiceDie.Stickers
{
    /// <summary>
    /// The score modifiers of a sticker list, through the same <see cref="StickerRules"/> as <see cref="StickerBoard"/>,
    /// so the simulator and the game score stickers identically.
    /// </summary>
    public static class StickerModifiers
    {
        public static List<ICategoryScoreModifier> Build(IReadOnlyList<StickerId> applied, StickerTuning tuning)
        {
            var modifiers = new List<ICategoryScoreModifier>();
            StickerTotals.Of(applied, tuning).CopyModifiersTo(modifiers);
            return modifiers;
        }
    }
}
