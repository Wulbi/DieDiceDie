using DieDiceDie.UI;
using NUnit.Framework;

public class StickerStripLayoutTests
{
    [Test]
    public void NoStickers_NoPositions() => Assert.AreEqual(0, StickerStripLayout.Xs(0, 200f, 44f, 8f).Length);

    [Test]
    public void StickersThatFit_SitSideBySide()
    {
        CollectionAssert.AreEqual(new[] { 0f, 52f, 104f }, StickerStripLayout.Xs(3, 200f, 44f, 8f));
        CollectionAssert.AreEqual(new[] { 0f }, StickerStripLayout.Xs(1, 200f, 44f, 8f));
    }

    // Review Focus 3: more stickers than the strip is wide.
    [Test]
    public void TooManyStickers_OverlapEvenlyAndStayInside()
    {
        float[] xs = StickerStripLayout.Xs(8, 200f, 44f, 8f);
        Assert.AreEqual(8, xs.Length);
        Assert.AreEqual(0f, xs[0], 0.001f);
        Assert.AreEqual(156f, xs[7], 0.001f);
        float step = xs[1] - xs[0];
        for (int i = 1; i < xs.Length; i++)
        {
            Assert.AreEqual(step, xs[i] - xs[i - 1], 0.001f);
            Assert.LessOrEqual(xs[i], 156.001f);
        }
    }

    [Test]
    public void AnAreaNarrowerThanOneSticker_StacksThemAtZero()
    {
        CollectionAssert.AreEqual(new[] { 0f, 0f }, StickerStripLayout.Xs(2, 30f, 44f, 8f));
    }
}
