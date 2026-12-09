using System;

namespace DieDiceDie.Score
{
    /// <summary>
    /// One participant's recorded scores. Slot identity is independent of category,
    /// so changing a category or using duplicate categories does not merge entries.
    /// Rules and UI remain responsible for category selection and score evaluation.
    /// </summary>
    public sealed class ScorecardState
    {
        readonly int?[] scores;

        public int SlotCount => scores.Length;
        public int RecordedCount { get; private set; }
        public int Total { get; private set; }
        public bool IsComplete => RecordedCount == SlotCount;

        public ScorecardState(int slotCount = 6)
        {
            if (slotCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(slotCount));

            scores = new int?[slotCount];
        }

        /// <summary>An independent copy (same slots and recorded scores).</summary>
        public ScorecardState Copy()
        {
            var copy = new ScorecardState(scores.Length);
            Array.Copy(scores, copy.scores, scores.Length);
            copy.RecordedCount = RecordedCount;
            copy.Total = Total;
            return copy;
        }

        public int? GetScore(int slotIndex)
        {
            ValidateSlot(slotIndex);
            return scores[slotIndex];
        }

        public bool TryRecord(int slotIndex, int score)
        {
            ValidateSlot(slotIndex);
            if (scores[slotIndex].HasValue)
                return false;

            // Calculate before mutation so overflow cannot partially record a score.
            int total = checked(Total + score);
            scores[slotIndex] = score;
            Total = total;
            RecordedCount++;
            return true;
        }

        public void Reset()
        {
            Array.Clear(scores, 0, scores.Length);
            RecordedCount = 0;
            Total = 0;
        }

        void ValidateSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount)
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
        }
    }
}
