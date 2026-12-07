using System;

namespace DieDiceDie.Growth
{
    /// <summary>
    /// Run credits. (The Score Sticker and Reroll Token purchases were removed on 2026-12-07 at the user's request;
    /// they are to come back later as stickers from the sticker printer.)
    /// </summary>
    public sealed class RunGrowthState
    {
        public int Credits { get; private set; }

        public event Action Changed;

        public void AwardCredits(int points)
        {
            if (points <= 0)
                return;

            Credits = (int)Math.Min(int.MaxValue, (long)Credits + points);
            Changed?.Invoke();
        }

        public bool TrySpendCredits(int amount)
        {
            if (amount < 0 || amount > Credits)
                return false;

            Credits -= amount;
            Changed?.Invoke();
            return true;
        }

        public void Reset()
        {
            Credits = 0;
            Changed?.Invoke();
        }
    }
}
