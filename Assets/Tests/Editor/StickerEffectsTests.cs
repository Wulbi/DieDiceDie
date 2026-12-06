using DieDiceDie.Stickers;
using NUnit.Framework;

public class StickerEffectsTests
{
    [TestCase(40, 0, 40)]
    [TestCase(40, 25, 50)]
    [TestCase(41, 25, 51)]
    [TestCase(40, 50, 60)]
    public void ScaleCredits_AddsPercentWithIntegerDivision(int points, int percent, int expected)
    {
        Assert.AreEqual(expected, StickerEffects.ScaleCredits(points, percent));
    }

    [Test]
    public void ScaleCredits_ClampsOverflowToIntMax()
    {
        Assert.AreEqual(int.MaxValue, StickerEffects.ScaleCredits(int.MaxValue, 25));
    }
}
