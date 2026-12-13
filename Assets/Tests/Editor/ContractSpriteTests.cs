using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ContractSpriteTests
{
    GameObject _root;

    [TearDown]
    public void TearDown()
    {
        if (_root != null)
            Object.DestroyImmediate(_root);
    }

    [TestCase("paper")]
    [TestCase("frame")]
    [TestCase("pill")]
    [TestCase("pill-quiet")]
    [TestCase("pill-ghost")]
    [TestCase("box-dashed")]
    [TestCase("tab")]
    [TestCase("stamp")]
    [TestCase("pill-paper")]
    [TestCase("key")]
    [TestCase("felt-tray")]
    [TestCase("slot")]
    [TestCase("memo")]
    [TestCase("printer-slot")]
    [TestCase("label-strip")]
    [TestCase("tile")]
    [TestCase("tile-line")]
    [TestCase("pencil-card")]
    [TestCase("pencil-bands")]
    [TestCase("pencil-body")]
    [TestCase("box-dashed-light")]
    public void SlicedSprites_ExistAndAreSliced(string name)
    {
        var sprite = CasinoTheme.Sprite(name);
        Assert.IsNotNull(sprite, name);
        Assert.Greater(sprite.border.sqrMagnitude, 0f, name);
    }

    // Dice gacha: the dotted backdrop tile, the white circle an offer sits in (196 wide, 8 more for its shadow)
    // and the ring around the chosen one.
    [TestCase("bg-dots", 56, 56)]
    [TestCase("circle-white", 196, 204)]
    [TestCase("circle-selected", 240, 240)]
    // Pencil shop: squared paper, the notebook's spiral (one hole and wire loop per 46px), step circles, a dash.
    [TestCase("bg-grid", 34, 34)]
    [TestCase("spiral", 56, 46)]
    [TestCase("step-dot", 44, 44)]
    [TestCase("step-ring", 44, 44)]
    [TestCase("dash-v", 2, 14)]
    // Sticker printer: glossy backing paper, the torn edge of the roll, kiss-cut label cards, the "one more" circle.
    [TestCase("shade-left", 240, 4)]
    [TestCase("bg-gloss", 37, 37)]
    [TestCase("tear-edge", 16, 10)]
    [TestCase("sticker-card", 432, 470)]
    [TestCase("sticker-card-selected", 432, 470)]
    [TestCase("circle-dashed", 52, 52)]
    public void ShopSprites_ExistAtTheirSize(string name, int width, int height)
    {
        var sprite = CasinoTheme.Sprite(name);
        Assert.IsNotNull(sprite, name);
        Assert.AreEqual(new Vector2(width, height), sprite.rect.size, name);
        Assert.AreEqual(0f, sprite.border.sqrMagnitude, name);
    }

    [Test]
    public void NotePaper_IsFullSizeAndUnsliced()
    {
        var sprite = CasinoTheme.Sprite("note-paper");
        Assert.IsNotNull(sprite);
        Assert.AreEqual(new Vector2(400f, 964f), sprite.rect.size);
        Assert.AreEqual(Vector4.zero, sprite.border);
    }

    [Test]
    public void NotePaper_CutsTheBottomRightCornerOnly()
    {
        var texture = ReadPng("note-paper");
        Assert.AreEqual(0f, texture.GetPixel(397, 2).a, 0.01f, "dog-ear corner");
        Assert.AreEqual(1f, texture.GetPixel(2, 2).a, 0.01f, "bottom-left");
        Assert.AreEqual(1f, texture.GetPixel(397, 961).a, 0.01f, "top-right");
        Object.DestroyImmediate(texture);
    }

    [Test]
    public void HandCircle_IsAnUnslicedRing()
    {
        var sprite = CasinoTheme.Sprite("hand-circle");
        Assert.IsNotNull(sprite);
        Assert.AreEqual(new Vector2(84f, 58f), sprite.rect.size);
        var texture = ReadPng("hand-circle");
        Assert.AreEqual(0f, texture.GetPixel(42, 29).a, 0.01f, "the middle stays clear for the number");
        Object.DestroyImmediate(texture);
    }

    [Test]
    public void ButtonKinds_UseDifferentSprites()
    {
        Assert.AreEqual("pill", SpriteNameFor(CasinoButtonKind.Primary));
        Assert.AreEqual("pill-quiet", SpriteNameFor(CasinoButtonKind.Quiet));
        Assert.AreEqual("pill-ghost", SpriteNameFor(CasinoButtonKind.Ghost));
    }

    // The handwriting must come from the pen font file itself, not from the body-font fallback.
    [Test]
    public void HandFont_IsThePenFontFile_WithItsLicenceBesideIt()
    {
        var file = Resources.Load<Font>("Fonts/NanumPenScript-Regular");
        Assert.IsNotNull(file, "Assets/Resources/Fonts/NanumPenScript-Regular.ttf");
        Assert.AreSame(file, CasinoTheme.HandFont.sourceFontFile);
        Assert.IsNotNull(Resources.Load<TextAsset>("Fonts/NanumPenScript-OFL"), "the OFL text ships with the font");
        Assert.IsTrue(CasinoTheme.HandFont.HasCharacters("0123456789", out _, searchFallbacks: false, tryAddCharacter: true),
            "digits come from the pen font itself");
    }

    [Test]
    public void HandFont_HasTheScoreCharacters()
    {
        Assert.IsNotNull(CasinoTheme.HandFont);
        bool all = CasinoTheme.HandFont.HasCharacters("0123456789×.+–", out var missing, searchFallbacks: true,
            tryAddCharacter: true);
        Assert.IsTrue(all, missing == null ? "" : string.Join(" ", missing));
    }

    // Review Focus 1: the longest English label on the narrowest button the design uses (260 wide).
    [Test]
    public void LongEnglishLabel_StaysInsideANarrowButton()
    {
        _root = new GameObject("Canvas", typeof(Canvas));
        var button = CasinoUI.Button("Back", _root.transform, Vector2.zero, Vector2.zero, "Back to main menu", null);
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(260f, 64f);

        var label = button.GetComponentInChildren<TMP_Text>(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        label.ForceMeshUpdate();

        // 2px slack: the ink of the first and last glyph overhangs the fitted advance width.
        Assert.LessOrEqual(label.textBounds.size.x, 260f - 72f + 2f, "36px clear on each side");
        Assert.GreaterOrEqual(label.fontSize, 18f);
        Assert.AreEqual(1, label.textInfo.lineCount);
    }

    // The imported textures are not readable, so the pixel checks decode the PNG files.
    static Texture2D ReadPng(string name)
    {
        var texture = new Texture2D(2, 2);
        texture.LoadImage(System.IO.File.ReadAllBytes($"Assets/Resources/UI/Art/Contract/{name}.png"));
        return texture;
    }

    string SpriteNameFor(CasinoButtonKind kind)
    {
        if (_root != null)
            Object.DestroyImmediate(_root);
        _root = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
        var button = _root.GetComponent<Button>();
        button.targetGraphic = _root.GetComponent<Image>();
        CasinoTheme.ApplyButton(button, kind);
        return _root.GetComponent<Image>().sprite.name;
    }
}
