using DieDiceDie;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;

public class DieTooltipTests
{
    static readonly Vector2 Size = new(160f, 48f);
    static readonly Vector2 Screen = new(1920f, 1080f);

    [Test]
    public void Kind_IsDPlusTheFaceCount()
    {
        Assert.AreEqual("D4", DieTooltip.Kind(4));
        Assert.AreEqual("D12", DieTooltip.Kind(12));
    }

    // Review Focus 2: a die that is still rolling has no face yet, so the tooltip hides instead of showing 0.
    [Test]
    public void ShouldShow_OnlyForADieThatHasLanded()
    {
        Assert.IsTrue(DieTooltip.ShouldShow(true, false, 3));
        Assert.IsFalse(DieTooltip.ShouldShow(false, true, 0));
        Assert.IsFalse(DieTooltip.ShouldShow(true, false, 0));
        Assert.IsFalse(DieTooltip.ShouldShow(true, true, 3));
    }

    [Test]
    public void Place_SitsAboveTheDie_Centred()
    {
        Vector2 at = DieTooltip.Place(new Vector2(960f, 500f), Size, Screen, 40f);
        Assert.AreEqual(540f, at.y);
        Assert.AreEqual(880f, at.x);
    }

    [Test]
    public void Place_FlipsBelow_WhenThereIsNoRoomAbove()
    {
        Assert.AreEqual(1060f - 40f - 48f, DieTooltip.Place(new Vector2(960f, 1060f), Size, Screen, 40f).y);
    }

    [Test]
    public void Place_StaysInsideTheScreenSideways()
    {
        Assert.AreEqual(0f, DieTooltip.Place(new Vector2(10f, 500f), Size, Screen, 40f).x);
        Assert.AreEqual(1920f - 160f, DieTooltip.Place(new Vector2(1915f, 500f), Size, Screen, 40f).x);
    }

    [Test]
    public void View_ShowsKindAndValue_AndHides()
    {
        Localization.Unload();
        Localization.Language = "ko";
        var root = new GameObject("Canvas", typeof(Canvas));
        try
        {
            var view = Object.Instantiate(Resources.Load<DieTooltipView>(DieTooltipView.PrefabPath), root.transform);
            view.Show("D4", 3, new Vector2(100f, 200f), false);

            Assert.IsTrue(view.gameObject.activeSelf);
            Assert.AreEqual("D4", Label(view, "Kind").text);
            Assert.AreEqual("3", Label(view, "Value").text);
            Assert.AreEqual("눈", Label(view, "Value Label").text);
            Assert.AreEqual(new Vector2(100f, 200f), ((RectTransform)view.transform).anchoredPosition);
            Assert.Greater(view.Size.x, 100f);

            view.Hide();
            Assert.IsFalse(view.gameObject.activeSelf);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static TMP_Text Label(Component view, string name)
    {
        foreach (var label in view.GetComponentsInChildren<TMP_Text>(true))
            if (label.name == name)
                return label;
        Assert.Fail("no label named " + name);
        return null;
    }
}
