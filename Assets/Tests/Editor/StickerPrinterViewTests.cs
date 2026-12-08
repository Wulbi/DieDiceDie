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
    public void NoStripHidesEverySlot()
    {
        for (int slot = 0; slot < 3; slot++)
            Assert.AreEqual(StickerSlotLook.Hidden, StickerPrinterView.SlotLook(slot, 0, false, -1));
    }

    [Test]
    public void BeforeAPickEveryPrintedSlotIsNormal()
    {
        for (int slot = 0; slot < 3; slot++)
            Assert.AreEqual(StickerSlotLook.Normal, StickerPrinterView.SlotLook(slot, 3, false, -1));
        Assert.AreEqual(StickerSlotLook.Hidden, StickerPrinterView.SlotLook(3, 3, false, -1));
    }

    [Test]
    public void AfterAPickThePickedSlotIsTakenAndTheOtherTwoDim()
    {
        Assert.AreEqual(StickerSlotLook.Dimmed, StickerPrinterView.SlotLook(0, 3, true, 1));
        Assert.AreEqual(StickerSlotLook.Taken, StickerPrinterView.SlotLook(1, 3, true, 1));
        Assert.AreEqual(StickerSlotLook.Dimmed, StickerPrinterView.SlotLook(2, 3, true, 1));
    }

    [Test]
    public void APickThisMachineDidNotSeeDimsEverySlot()
    {
        for (int slot = 0; slot < 3; slot++)
            Assert.AreEqual(StickerSlotLook.Dimmed, StickerPrinterView.SlotLook(slot, 3, true, -1));
    }

    [Test]
    public void OnlyAPrintedSlotBeforeAPickCanBeChosen()
    {
        Assert.IsTrue(StickerPrinterView.CanChoose(0, 3, false));
        Assert.IsTrue(StickerPrinterView.CanChoose(2, 3, false));
        Assert.IsFalse(StickerPrinterView.CanChoose(3, 3, false));
        Assert.IsFalse(StickerPrinterView.CanChoose(-1, 3, false));
        Assert.IsFalse(StickerPrinterView.CanChoose(0, 0, false));
        Assert.IsFalse(StickerPrinterView.CanChoose(1, 3, true));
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
