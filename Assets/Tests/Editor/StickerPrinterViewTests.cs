using DieDiceDie.Shop;
using NUnit.Framework;

public class StickerPrinterViewTests
{
    [SetUp]
    public void SetUp() => DieDiceDie.Localization.Unload();

    [TearDown]
    public void TearDown()
    {
        DieDiceDie.Localization.Unload();
        DieDiceDie.Localization.Language = "ko";
    }

    [Test]
    public void AFreeReprintSaysFree()
    {
        DieDiceDie.Localization.Language = "ko";
        Assert.AreEqual("무료", StickerPrinterView.ReprintLabel(0));
        DieDiceDie.Localization.Language = "en";
        Assert.AreEqual("Free", StickerPrinterView.ReprintLabel(0));
    }

    [Test]
    public void APaidReprintShowsOnlyTheCreditCost()
    {
        DieDiceDie.Localization.Language = "ko";
        Assert.AreEqual("크레딧 4", StickerPrinterView.ReprintLabel(4));
        Assert.AreEqual("크레딧 10", StickerPrinterView.ReprintLabel(10));
        DieDiceDie.Localization.Language = "en";
        Assert.AreEqual("Credits 4", StickerPrinterView.ReprintLabel(4));
        Assert.AreEqual("Credits 10", StickerPrinterView.ReprintLabel(10));
    }
}
