using System.Collections.Generic;
using DieDiceDie;
using DieDiceDie.Stickers;
using DieDiceDie.UI;
using GameLogic.Enum;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScoreBoxStyleTests
{
    GameObject _root;

    [TearDown]
    public void TearDown()
    {
        if (_root != null)
            Object.DestroyImmediate(_root);
    }

    // DESIGN.md "점수의 세 상태": pencil -> red and circled -> ink blue; a boosted score is red.
    [Test]
    public void Empty_IsAFaintDash()
    {
        Assert.AreEqual(CasinoTheme.NoteLine, ScoreBoxStyle.For(ScoreBoxState.Empty, false).Text);
        Assert.AreEqual(CasinoTheme.NoteLine, ScoreBoxStyle.For(ScoreBoxState.Empty, true).Text);
        Assert.IsFalse(ScoreBoxStyle.For(ScoreBoxState.Empty, false).Circle);
        Assert.IsFalse(ScoreBoxStyle.For(ScoreBoxState.Empty, false).RowTint);
    }

    [Test]
    public void Preview_IsPencilGrey_AlsoWhenBoosted()
    {
        Assert.AreEqual(CasinoTheme.Pencil, ScoreBoxStyle.For(ScoreBoxState.Preview, false).Text);
        Assert.AreEqual(CasinoTheme.Pencil, ScoreBoxStyle.For(ScoreBoxState.Preview, true).Text, "not written yet: pencil grey even when stickers raise it");
        Assert.IsFalse(ScoreBoxStyle.For(ScoreBoxState.Preview, true).Circle);
        Assert.IsFalse(ScoreBoxStyle.For(ScoreBoxState.Preview, true).RowTint);
    }

    [Test]
    public void Hover_IsRedCircledAndTintsTheRow()
    {
        foreach (bool boosted in new[] { false, true })
        {
            var look = ScoreBoxStyle.For(ScoreBoxState.Hover, boosted);
            Assert.AreEqual(CasinoTheme.Stamp, look.Text);
            Assert.IsTrue(look.Circle);
            Assert.IsTrue(look.RowTint);
        }
    }

    [Test]
    public void Committed_IsInkBlue_OrRedWhenBoosted()
    {
        Assert.AreEqual(CasinoTheme.InkBlue, ScoreBoxStyle.For(ScoreBoxState.Committed, false).Text);
        Assert.AreEqual(CasinoTheme.Stamp, ScoreBoxStyle.For(ScoreBoxState.Committed, true).Text);
        Assert.IsFalse(ScoreBoxStyle.For(ScoreBoxState.Committed, true).Circle);
        Assert.IsFalse(ScoreBoxStyle.For(ScoreBoxState.Committed, true).RowTint);
    }

    static StickerSpec Flat(YachtPointEnum category, int amount) =>
        new StickerSpec("t.flat", new StickerCondition[] { new CategoryIsCondition(category) }, new SlotFlatReward(amount),
            null, null, null);

    static StickerSpec Mult(YachtPointEnum category, double factor) =>
        new StickerSpec("t.mult", new StickerCondition[] { new CategoryIsCondition(category) }, new SlotMultReward(factor),
            null, null, null);

    static StickerSpec AllFlat(int amount) =>
        new StickerSpec("t.all", new StickerCondition[0], new SlotFlatReward(amount), null, null, null);

    [Test]
    public void RowBadge_ShowsTheMultiplierOfThatRow()
    {
        var applied = new List<StickerSpec> { Mult(YachtPointEnum.FULLHOUSE, 2) };
        Assert.AreEqual("×2", StickerText.RowBadge(YachtPointEnum.FULLHOUSE, applied));
        Assert.AreEqual("", StickerText.RowBadge(YachtPointEnum.YACHT, applied));
    }

    // The stamp reads in the order the score is worked out: everything added first, then the multiplier.
    [Test]
    public void RowBadge_WritesTheSumThenTheMultiplier_WithASlashBetween()
    {
        var applied = new List<StickerSpec>
        {
            Flat(YachtPointEnum.CHOICE, 5), Mult(YachtPointEnum.CHOICE, 1.75), AllFlat(2)
        };
        Assert.AreEqual("+7 / ×1.75", StickerText.RowBadge(YachtPointEnum.CHOICE, applied));
        Assert.AreEqual("+5", StickerText.RowBadge(YachtPointEnum.CHOICE,
            new List<StickerId> { StickerId.Flat(YachtPointEnum.CHOICE) }));
        Assert.AreEqual("", StickerText.RowBadge(YachtPointEnum.CHOICE, (List<StickerId>)null));
    }

    // A sticker that adds to every row is part of every row's sum, so it is stamped on every row.
    [Test]
    public void RowBadge_CountsStickersThatAddToEveryRow()
    {
        var applied = new List<StickerSpec>
        {
            AllFlat(2), AllFlat(2), StickerId.FromKey(StickerKeys.DiceReroll).Spec, Mult(YachtPointEnum.YACHT, 1.75)
        };
        Assert.AreEqual("+4", StickerText.RowBadge(YachtPointEnum.CHOICE, applied), "a row with no sticker of its own");
        Assert.AreEqual("+4 / ×1.75", StickerText.RowBadge(YachtPointEnum.YACHT, applied));
    }

    [Test]
    public void RowBadge_LeavesOutStickersThatOnlyApplySometimes()
    {
        var sometimes = new StickerSpec("t.sometimes",
            new StickerCondition[] { new CategoryIsCondition(YachtPointEnum.SIXES), new RerollsRemainingAtLeastCondition(1) },
            new SlotMultReward(2), null, null, null);
        Assert.AreEqual("", StickerText.RowBadge(YachtPointEnum.SIXES, new List<StickerSpec> { sometimes }));
    }

    // The case from play: two x1.5 and two +5 on Sixes plus three +2 on every row; 30 points become 104.
    [Test]
    public void RowBadge_StackedStickers_MatchTheScore()
    {
        var applied = new List<StickerId>
        {
            StickerId.Mult(YachtPointEnum.SIXES), StickerId.Mult(YachtPointEnum.SIXES),
            StickerId.Flat(YachtPointEnum.SIXES), StickerId.Flat(YachtPointEnum.SIXES),
            StickerId.FromKey(StickerKeys.AllFlat), StickerId.FromKey(StickerKeys.AllFlat),
            StickerId.FromKey(StickerKeys.AllFlat)
        };
        Assert.AreEqual("+16 / ×2.25", StickerText.RowBadge(YachtPointEnum.SIXES, applied));
        Assert.AreEqual(104, (int)System.Math.Round((30 + 16) * 2.25, System.MidpointRounding.AwayFromZero));
    }

    [Test]
    public void EveryCategoryWithARow_HasAnIcon()
    {
        foreach (YachtPointEnum category in System.Enum.GetValues(typeof(YachtPointEnum)))
            if (category != YachtPointEnum.NONE)
                Assert.IsNotNull(CasinoArt.ScoreIcon(category), category.ToString());
        Assert.IsNull(CasinoArt.ScoreIcon(YachtPointEnum.NONE));
    }

    [Test]
    public void Row_ShowsTheHoverLook()
    {
        var row = SpawnRow();
        row.ShowLook(ScoreBoxState.Hover, false);

        Assert.AreEqual(CasinoTheme.Stamp, Find<TMP_Text>(row, "PointText").color);
        Assert.IsTrue(Find<Image>(row, "Circle").enabled);
        Assert.Greater(row.GetComponent<Image>().color.a, 0f);

        row.ShowLook(ScoreBoxState.Committed, false);
        Assert.AreEqual(CasinoTheme.InkBlue, Find<TMP_Text>(row, "PointText").color);
        Assert.IsFalse(Find<Image>(row, "Circle").enabled);
        Assert.AreEqual(0f, row.GetComponent<Image>().color.a);
    }

    // The panel theme pass gives every label the body font; the score stays handwritten.
    [Test]
    public void Row_KeepsTheHandFontAndBadgeColour_AfterTheThemeIsApplied()
    {
        var row = SpawnRow();
        row.ShowBadge("×2");
        CasinoTheme.Apply(_root.transform, true);

        Assert.AreEqual(CasinoTheme.HandFont, Find<TMP_Text>(row, "PointText").font);
        Assert.AreEqual(CasinoTheme.Stamp, Find<TMP_Text>(row, "BadgeText").color);
        Assert.AreEqual(0f, Find<Image>(row, "Point").color.a, "no box behind the score");
    }

    // Review Focus 1: the longest English name next to the widest badge.
    [TestCase("×1.75")]
    [TestCase("+16 / ×2.25")]
    public void Row_LongEnglishName_DoesNotRunIntoTheBadge(string stamp)
    {
        var row = SpawnRow();
        var name = Find<TMP_Text>(row, "NameLabel");
        name.text = "Small Straight";
        row.ShowBadge(stamp);
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)row.transform);
        Canvas.ForceUpdateCanvases();
        name.ForceMeshUpdate();

        var badge = (RectTransform)Find<Image>(row, "Badge").transform;
        var corners = new Vector3[4];
        badge.GetWorldCorners(corners);
        float badgeLeft = Mathf.Min(corners[0].x, corners[1].x);
        float nameRight = name.transform.TransformPoint(name.textBounds.max).x;

        Assert.LessOrEqual(nameRight, badgeLeft + 1f);
        Assert.GreaterOrEqual(name.fontSize, 18f);
        Assert.IsFalse(name.isTextTruncated);
    }

    YachtPointContainer SpawnRow()
    {
        _root = new GameObject("Canvas", typeof(Canvas));
        var holder = new GameObject("Card", typeof(RectTransform));
        holder.transform.SetParent(_root.transform, false);
        ((RectTransform)holder.transform).sizeDelta = new Vector2(336f, 90f); // 400 card - 40 margin - 24
        var prefab = Resources.Load<GameObject>("UI/Containers/YachtPointContainerOnes");
        var row = Object.Instantiate(prefab, holder.transform, false).GetComponent<YachtPointContainer>();
        return row;
    }

    static T Find<T>(Component root, string name) where T : Component
    {
        foreach (var found in root.GetComponentsInChildren<T>(true))
            if (found.name == name)
                return found;
        Assert.Fail($"no {typeof(T).Name} named {name}");
        return null;
    }
}
