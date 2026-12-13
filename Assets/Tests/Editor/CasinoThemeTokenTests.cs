using DieDiceDie.UI;
using NUnit.Framework;
using UnityEngine;

public class CasinoThemeTokenTests
{
    static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

    [Test]
    public void Tokens_MatchDesignHex()
    {
        Assert.AreEqual("5C4C3E", Hex(CasinoTheme.InkSoft));
        Assert.AreEqual("DDD2B6", Hex(CasinoTheme.PaperShade));
        Assert.AreEqual("B9A987", Hex(CasinoTheme.PaperLine));
        Assert.AreEqual("E9D6A4", Hex(CasinoTheme.PaperHover));
        Assert.AreEqual("F6D27A", Hex(CasinoTheme.GoldLight));
        Assert.AreEqual("8A5A14", Hex(CasinoTheme.GoldDark));
        Assert.AreEqual("45040A", Hex(CasinoTheme.CrimsonDeep));
        Assert.AreEqual("1C110B", Hex(CasinoTheme.Ink));
        Assert.AreEqual("EBE3CC", Hex(CasinoTheme.Paper));
        Assert.AreEqual("73050D", Hex(CasinoTheme.Crimson));
        Assert.AreEqual("D99938", Hex(CasinoTheme.Gold));
        Assert.AreEqual("FCF2D6", Hex(CasinoTheme.Text));
    }

    [Test]
    public void NoteTokens_MatchDesignHex()
    {
        Assert.AreEqual("F4F0E6", Hex(CasinoTheme.Note));
        Assert.AreEqual("A9A294", Hex(CasinoTheme.NoteLine));
        Assert.AreEqual("1A1816", Hex(CasinoTheme.NoteInk));
        Assert.AreEqual("5D574F", Hex(CasinoTheme.NoteInkSoft));
        Assert.AreEqual("1D2F5C", Hex(CasinoTheme.InkBlue));
        Assert.AreEqual("8D877D", Hex(CasinoTheme.Pencil));
        Assert.AreEqual("B0171F", Hex(CasinoTheme.Stamp));
    }

    [Test]
    public void BodyPairs_MeetContrast()
    {
        Assert.GreaterOrEqual(CasinoTheme.Contrast(CasinoTheme.Ink, CasinoTheme.Paper), 4.5f);
        Assert.GreaterOrEqual(CasinoTheme.Contrast(CasinoTheme.InkSoft, CasinoTheme.PaperShade), 4.5f);
        Assert.GreaterOrEqual(CasinoTheme.Contrast(CasinoTheme.Crimson, CasinoTheme.Paper), 4.5f);
        Assert.GreaterOrEqual(CasinoTheme.Contrast(CasinoTheme.Text, CasinoTheme.Crimson), 4.5f);
        Assert.GreaterOrEqual(CasinoTheme.Contrast(CasinoTheme.NoteInkSoft, CasinoTheme.Note), 4.5f);
        Assert.GreaterOrEqual(CasinoTheme.Contrast(CasinoTheme.InkBlue, CasinoTheme.Note), 4.5f);
        Assert.GreaterOrEqual(CasinoTheme.Contrast(CasinoTheme.Stamp, CasinoTheme.Note), 4.5f);
        Assert.GreaterOrEqual(CasinoTheme.Contrast(CasinoTheme.Pencil, CasinoTheme.Note), 3f); // large numerals only
    }

    [Test]
    public void Contrast_OfBlackOnWhite_Is21()
    {
        Assert.AreEqual(21f, CasinoTheme.Contrast(Color.black, Color.white), 0.01f);
    }
}
