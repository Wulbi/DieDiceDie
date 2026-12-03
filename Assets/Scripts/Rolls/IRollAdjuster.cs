namespace DieDiceDie.Rolls
{
    /// <summary>Edits a die's face weights in place; returns true if it changed anything.</summary>
    public interface IRollAdjuster
    {
        string Name { get; }
        bool Adjust(RollRequest request, int dieIndex, double[] weights);
    }
}
