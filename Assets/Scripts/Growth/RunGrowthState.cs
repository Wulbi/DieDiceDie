using System;
using DieDiceDie.Score;

namespace DieDiceDie.Growth
{
    public sealed class RunGrowthState
    {
        public const int ScorePerkCost = 12;
        public const int ScorePerkBonus = 2;
        public const int RerollTokenCost = 6;

        public int Credits { get; private set; }
        public bool HasScorePerk { get; private set; }
        public int RerollTokenCount { get; private set; }
        public bool CanBuyScorePerk => !HasScorePerk && Credits >= ScorePerkCost;
        public bool CanBuyRerollToken => Credits >= RerollTokenCost && RerollTokenCount < int.MaxValue;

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

        public bool TryBuyScorePerk()
        {
            if (!CanBuyScorePerk)
                return false;

            Credits -= ScorePerkCost;
            HasScorePerk = true;
            Changed?.Invoke();
            return true;
        }

        public bool TryBuyRerollToken()
        {
            if (!CanBuyRerollToken)
                return false;

            Credits -= RerollTokenCost;
            RerollTokenCount++;
            Changed?.Invoke();
            return true;
        }

        public bool TryUseRerollToken()
        {
            if (RerollTokenCount == 0)
                return false;

            RerollTokenCount--;
            Changed?.Invoke();
            return true;
        }

        public ScoreResult ApplyScorePerk(ScoreResult result)
        {
            if (!result.IsValid || !HasScorePerk)
                return result;

            int score = (int)Math.Min(int.MaxValue, (long)result.CategoryScore + ScorePerkBonus);
            return new ScoreResult(true, result.BaseScore, score);
        }

        public void Reset()
        {
            Credits = 0;
            HasScorePerk = false;
            RerollTokenCount = 0;
            Changed?.Invoke();
        }
    }
}
