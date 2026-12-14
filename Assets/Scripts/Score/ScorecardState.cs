using System;

namespace DieDiceDie.Score
{
    /// <summary>
    /// One participant's recorded scores. Slot identity is independent of category,
    /// so changing a category or using duplicate categories does not merge entries.
    /// Rules and UI remain responsible for category selection and score evaluation.
    /// Each slot keeps its dice score (what the dice alone gave) next to its score (after stickers);
    /// the subtotal bonus is judged on dice scores only and, once earned, is part of <see cref="Total"/>.
    /// </summary>
    public sealed class ScorecardState
    {
        readonly int?[] scores;
        readonly int?[] diceScores;
        int scoreSum;

        public int SlotCount => scores.Length;
        public int RecordedCount { get; private set; }
        public bool IsComplete => RecordedCount == SlotCount;

        /// <summary>Sum of the recorded dice scores.</summary>
        public int DiceSubtotal { get; private set; }

        /// <summary>Dice subtotal that earns the bonus; 0 when the card has no bonus.</summary>
        public int BonusThreshold { get; private set; }

        /// <summary>Points the bonus is worth once earned; 0 when the card has no bonus.</summary>
        public int BonusValue { get; private set; }

        public bool BonusEarned => IsEarned(DiceSubtotal);
        public int Bonus => BonusEarned ? BonusValue : 0;

        /// <summary>Recorded scores plus the bonus, if earned; before the total multiplier.</summary>
        public int TotalBeforeMultiplier => scoreSum + Bonus;

        /// <summary>Multiplier on the whole total (stickers); 1 unless set. Survives <see cref="Reset"/>.</summary>
        public double TotalMultiplier { get; private set; } = 1.0;

        /// <summary>Recorded scores plus the bonus, times the total multiplier, rounded once.</summary>
        public int Total => ApplyMultiplier(TotalBeforeMultiplier);

        public ScorecardState(int slotCount = 6)
        {
            if (slotCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(slotCount));

            scores = new int?[slotCount];
            diceScores = new int?[slotCount];
        }

        /// <summary>
        /// Sets the subtotal bonus for this card (see <see cref="SubtotalBonusRules"/>). It survives
        /// <see cref="Reset"/>. A threshold of 0 or less means the card has no bonus.
        /// </summary>
        public void SetBonus(int threshold, int value)
        {
            bool enabled = threshold > 0;
            BonusThreshold = enabled ? threshold : 0;
            BonusValue = enabled ? value : 0;
        }

        /// <summary>Sets the multiplier on the whole total. It survives <see cref="Reset"/>.</summary>
        public void SetTotalMultiplier(double factor)
        {
            if (!(factor > 0) || double.IsInfinity(factor))
                throw new ArgumentOutOfRangeException(nameof(factor));
            TotalMultiplier = factor;
        }

        /// <summary>An independent copy (same slots, recorded scores, dice scores and bonus setting).</summary>
        public ScorecardState Copy()
        {
            var copy = new ScorecardState(scores.Length);
            Array.Copy(scores, copy.scores, scores.Length);
            Array.Copy(diceScores, copy.diceScores, diceScores.Length);
            copy.RecordedCount = RecordedCount;
            copy.scoreSum = scoreSum;
            copy.DiceSubtotal = DiceSubtotal;
            copy.BonusThreshold = BonusThreshold;
            copy.BonusValue = BonusValue;
            copy.TotalMultiplier = TotalMultiplier;
            return copy;
        }

        public int? GetScore(int slotIndex)
        {
            ValidateSlot(slotIndex);
            return scores[slotIndex];
        }

        public int? GetDiceScore(int slotIndex)
        {
            ValidateSlot(slotIndex);
            return diceScores[slotIndex];
        }

        public bool TryRecord(int slotIndex, int score) => TryRecord(slotIndex, score, score);

        public bool TryRecord(int slotIndex, int score, int diceScore)
        {
            ValidateSlot(slotIndex);
            if (scores[slotIndex].HasValue)
                return false;

            // Calculate before mutation so overflow cannot partially record a score.
            int newScoreSum = checked(scoreSum + score);
            int newDiceSubtotal = checked(DiceSubtotal + diceScore);
            _ = checked(newScoreSum + (IsEarned(newDiceSubtotal) ? BonusValue : 0));

            scores[slotIndex] = score;
            diceScores[slotIndex] = diceScore;
            scoreSum = newScoreSum;
            DiceSubtotal = newDiceSubtotal;
            RecordedCount++;
            return true;
        }

        /// <summary>True only when this slot is unrecorded and it is the only unrecorded slot.</summary>
        public bool IsLastEmptySlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount)
                return false;
            return !scores[slotIndex].HasValue && RecordedCount == SlotCount - 1;
        }

        /// <summary>What <see cref="Total"/> would be after recording this score; records nothing.</summary>
        public int TotalIfRecorded(int score, int diceScore)
        {
            int bonus = IsEarned(checked(DiceSubtotal + diceScore)) ? BonusValue : 0;
            return ApplyMultiplier(checked(scoreSum + score + bonus));
        }

        int ApplyMultiplier(int raw) =>
            TotalMultiplier == 1.0 ? raw : checked((int)Math.Round(raw * TotalMultiplier, MidpointRounding.AwayFromZero));

        public void Reset()
        {
            Array.Clear(scores, 0, scores.Length);
            Array.Clear(diceScores, 0, diceScores.Length);
            RecordedCount = 0;
            scoreSum = 0;
            DiceSubtotal = 0;
        }

        bool IsEarned(int diceSubtotal) => BonusThreshold > 0 && diceSubtotal >= BonusThreshold;

        void ValidateSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount)
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
        }
    }
}
