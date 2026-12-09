namespace DieDiceDie.Score
{
    /// <summary>What a scorecard shows about its subtotal bonus: dice subtotal against the threshold.</summary>
    public readonly struct BonusProgress
    {
        public BonusProgress(int subtotal, int threshold, int value, bool earned)
        {
            Subtotal = subtotal;
            Threshold = threshold;
            Value = value;
            Earned = earned;
        }

        public int Subtotal { get; }

        /// <summary>0 when the card has no bonus.</summary>
        public int Threshold { get; }

        public int Value { get; }
        public bool Earned { get; }

        /// <summary>Progress toward the threshold, 0..1; 0 when the card has no bonus.</summary>
        public float Fill
        {
            get
            {
                if (Threshold <= 0 || Subtotal <= 0)
                    return 0f;
                return Subtotal >= Threshold ? 1f : (float)Subtotal / Threshold;
            }
        }

        public static BonusProgress From(ScorecardState card)
        {
            return card == null
                ? default
                : new BonusProgress(card.DiceSubtotal, card.BonusThreshold, card.BonusValue, card.BonusEarned);
        }
    }
}
