using System.Collections.Generic;
using DieDiceDie;
using DieDiceDie.Stickers;
using DieDiceDie.UI;
using GameLogic.Enum;
using NUnit.Framework;
using TMPro;
using UnityEngine;

public class StickerStripViewTests
{
    GameObject _root;

    [SetUp]
    public void SetUp()
    {
        Localization.Unload();
        Localization.Language = "ko";
        _root = new GameObject("Canvas", typeof(Canvas));
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_root);

    static List<StickerId> Stickers(int count)
    {
        var categories = new[]
        {
            YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES, YachtPointEnum.FOURS,
            YachtPointEnum.FIVES, YachtPointEnum.SIXES
        };
        var list = new List<StickerId>();
        for (int i = 0; i < count; i++)
            list.Add(i % 2 == 0 ? StickerId.Flat(categories[i % 6]) : StickerId.Mult(categories[i % 6]));
        return list;
    }

    StickerStripView SpawnStrip()
    {
        var strip = Object.Instantiate(Resources.Load<StickerStripView>(StickerStripView.PrefabPath), _root.transform);
        ((RectTransform)strip.transform).sizeDelta = new Vector2(336f, 72f);
        Canvas.ForceUpdateCanvases();
        return strip;
    }

    // Review Focus 3: with no stickers the strip says so and shows nothing to open.
    [Test]
    public void NoStickers_ShowsTheCountAndNoIcons()
    {
        var strip = SpawnStrip();
        strip.Show(new List<StickerId>());

        Assert.AreEqual("스티커 0", strip.GetComponentInChildren<TMP_Text>().text);
        Assert.AreEqual(0, strip.IconCount);
        Assert.IsFalse(YachtPaperPanel.CanOpenStickerSheet(0));
        Assert.IsTrue(YachtPaperPanel.CanOpenStickerSheet(1));
    }

    [Test]
    public void ManyStickers_AllStayInsideTheStrip()
    {
        var strip = SpawnStrip();
        strip.Show(Stickers(12));

        Assert.AreEqual("스티커 12", strip.GetComponentInChildren<TMP_Text>().text);
        Assert.AreEqual(12, strip.IconCount);
        var stripRect = (RectTransform)strip.transform;
        var stripCorners = new Vector3[4];
        stripRect.GetWorldCorners(stripCorners);
        foreach (RectTransform icon in strip.IconRects)
        {
            // Compare unrotated boxes: the icons are tilted a few degrees for looks.
            float left = icon.position.x - icon.rect.width * icon.pivot.x;
            float right = left + icon.rect.width;
            Assert.GreaterOrEqual(left, stripCorners[0].x - 0.5f);
            Assert.LessOrEqual(right, stripCorners[2].x + 0.5f);
        }
    }

    [Test]
    public void ShowingFewerStickers_HidesTheSpareIcons()
    {
        var strip = SpawnStrip();
        strip.Show(Stickers(5));
        strip.Show(Stickers(2));
        Assert.AreEqual(2, strip.IconCount);
    }

    [Test]
    public void Sheet_GroupsCopiesOfTheSameSticker()
    {
        var a = StickerId.Flat(YachtPointEnum.ONES);
        var b = StickerId.Mult(YachtPointEnum.SIXES);
        var groups = StickerSheetView.Group(new List<StickerId> { a, b, a });

        Assert.AreEqual(2, groups.Count);
        Assert.AreEqual(a, groups[0].Key);
        Assert.AreEqual(2, groups[0].Value);
        Assert.AreEqual(b, groups[1].Key);
        Assert.AreEqual(1, groups[1].Value);
    }

    [Test]
    public void Sheet_OpensWithOneRowPerDistinctSticker_AndCloses()
    {
        var sheet = Object.Instantiate(Resources.Load<StickerSheetView>(StickerSheetView.PrefabPath), _root.transform);
        Assert.IsFalse(sheet.IsOpen);

        var a = StickerId.Flat(YachtPointEnum.ONES);
        sheet.Open(new List<StickerId> { a, StickerId.Mult(YachtPointEnum.SIXES), a }, new StickerTuning(), "내 스티커", true);
        Assert.IsTrue(sheet.IsOpen);
        Assert.AreEqual(2, sheet.RowCount);

        sheet.Close();
        Assert.IsFalse(sheet.IsOpen);
        Assert.IsFalse(StickerSheetView.CloseOpenSheet(), "nothing is open any more");
    }

    [Test]
    public void OpenSheet_ClosesOnRequest_SoEscDoesNotAlsoOpenSettings()
    {
        var sheet = Object.Instantiate(Resources.Load<StickerSheetView>(StickerSheetView.PrefabPath), _root.transform);
        sheet.Open(Stickers(1), new StickerTuning(), "내 스티커", false);
        Assert.IsTrue(StickerSheetView.CloseOpenSheet());
        Assert.IsFalse(sheet.IsOpen);
    }

    // The panel theme styles every Button it finds as a crimson pill; the sheet's click-catcher must stay invisible.
    [Test]
    public void Sheet_KeepsItsOwnButtons_AfterTheThemeIsApplied()
    {
        var sheet = Object.Instantiate(Resources.Load<StickerSheetView>(StickerSheetView.PrefabPath), _root.transform);
        sheet.Open(Stickers(1), new StickerTuning(), "내 스티커", true);
        CasinoTheme.Apply(_root.transform);

        foreach (var button in sheet.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            var image = (UnityEngine.UI.Image)button.targetGraphic;
            Assert.AreEqual(0f, image.color.a, button.name);
            Assert.IsNull(image.sprite, button.name);
        }
    }

    [TestCase("ui.stickers.count")]
    [TestCase("ui.stickers.mine")]
    [TestCase("ui.stickers.null")]
    [TestCase("ui.stickers.sheets")]
    public void Keys_AreInTheStringTable(string key) => Assert.IsTrue(Localization.Has(key), key);
}
