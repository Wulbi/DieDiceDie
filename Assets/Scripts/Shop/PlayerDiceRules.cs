using System.Collections.Generic;

namespace DieDiceDie.Shop
{
    /// <summary>Limits on the player's dice list (add up to the max, replace keeps the count).</summary>
    public static class PlayerDiceRules
    {
        public static bool CanAdd(int count) => count < ShopTuning.MaxPlayerDice;

        /// <summary>Replacing keeps the count, so it never drops below <see cref="ShopTuning.MinPlayerDice"/>.</summary>
        public static bool CanReplace(int count, int index) =>
            count >= ShopTuning.MinPlayerDice && index >= 0 && index < count;

        public static int MaxFace(IEnumerable<int> faceCounts)
        {
            int max = 0;
            if (faceCounts == null)
                return max;
            foreach (int faces in faceCounts)
            {
                if (faces > max)
                    max = faces;
            }

            return max;
        }
    }
}
