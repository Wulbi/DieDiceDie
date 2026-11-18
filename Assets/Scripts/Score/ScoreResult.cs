namespace DieDiceDie.Score
{
    public readonly struct ScoreResult
    {
        public bool IsValid { get; }
        public int BaseScore { get; }
        public int CategoryScore { get; }

        public int DisplayScore => CategoryScore;

        public ScoreResult(bool isValid, int baseScore, int categoryScore)
        {
            IsValid = isValid;
            BaseScore = baseScore;
            CategoryScore = categoryScore;
        }

        public static ScoreResult Invalid => new(false, 0, 0);

        public static ScoreResult FromEvaluation(in ScoreEvaluation evaluation)
        {
            return new ScoreResult(
                evaluation.IsValid,
                evaluation.BaseScore,
                evaluation.CategoryScore);
        }
    }
}
