namespace DieDiceDie.Score
{
    public struct ScoreEvaluation
    {
        public bool IsValid;
        public int BaseScore;
        public int CategoryScore;

        public void InitFromBase(int baseScore, bool isValid)
        {
            IsValid = isValid;
            BaseScore = baseScore;
            CategoryScore = baseScore;
        }
    }
}
