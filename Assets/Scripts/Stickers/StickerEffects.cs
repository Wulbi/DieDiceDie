using System;

namespace DieDiceDie.Stickers
{
    /// <summary>Sticker effects that act outside the score pipeline.</summary>
    public static class StickerEffects
    {
        /// <summary>Credits for a duel win scaled by +percent (integer division, clamped to int.MaxValue).</summary>
        public static int ScaleCredits(int points, int percent)
        {
            long scaled = (long)points * (100L + percent) / 100L;
            return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, scaled));
        }
    }
}
