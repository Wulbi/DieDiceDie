using DieDiceDie.Shop;
using NUnit.Framework;
using UnityEngine;

public class CrankMathTests
{
    [Test]
    public void QuarterTurnClockwiseIs90()
    {
        // Screen space is y-up: from straight above the pivot to its right is a clockwise quarter turn.
        float delta = CrankMath.DeltaDegrees(Vector2.zero, new Vector2(0f, 10f), new Vector2(10f, 0f));
        Assert.AreEqual(90f, delta, 0.01f);
    }

    [Test]
    public void QuarterTurnCounterClockwiseIsMinus90() =>
        Assert.AreEqual(-90f, CrankMath.DeltaDegrees(Vector2.zero, new Vector2(10f, 0f), new Vector2(0f, 10f)), 0.01f);

    [Test]
    public void WrapsAcross180()
    {
        // Crossing the left side (atan2 jumps from +174° to -174°) is a small step, not a near full turn.
        float delta = CrankMath.DeltaDegrees(Vector2.zero, new Vector2(-10f, 1f), new Vector2(-10f, -1f));
        Assert.Less(Mathf.Abs(delta), 20f);
        // Moving down along the left side is counter-clockwise.
        Assert.AreEqual(-2f * Mathf.Atan(0.1f) * Mathf.Rad2Deg, delta, 0.01f);
    }

    [Test]
    public void NearPivotIgnored()
    {
        Vector2 pivot = new Vector2(100f, 100f);
        Assert.IsTrue(CrankMath.IsTooCloseToPivot(pivot, new Vector2(105f, 105f)));
        Assert.IsFalse(CrankMath.IsTooCloseToPivot(pivot, new Vector2(100f, 130f)));
        Assert.IsTrue(CrankMath.IsTooCloseToPivot(pivot, new Vector2(100f, 130f), 40f));
    }
}
