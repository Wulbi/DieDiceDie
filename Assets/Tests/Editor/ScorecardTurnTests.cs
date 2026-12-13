using DieDiceDie;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScorecardTurnTests
{
    const GameManager.ProgressPhase Playing = GameManager.ProgressPhase.Playing;
    const GameManager.ProgressPhase NullTurn = GameManager.ProgressPhase.OpponentTurn;
    const string MinePath = "UI/Panel/YachtPaperPanel";
    const string NullPath = "UI/Panel/GameMasterScorePanel";

    [SetUp]
    public void SetUp()
    {
        Localization.Unload();
        Localization.Language = "ko";
    }

    [Test]
    public void IsActive_OnlyForTheCardWhoseTurnItIs()
    {
        Assert.IsTrue(ScorecardTurn.IsActive(true, Playing));
        Assert.IsFalse(ScorecardTurn.IsActive(true, NullTurn));
        Assert.IsTrue(ScorecardTurn.IsActive(false, NullTurn));
        Assert.IsFalse(ScorecardTurn.IsActive(false, GameManager.ProgressPhase.Shop));
    }

    // A card dims only while the other one is playing: between turns (result, dialogue) neither is dimmed.
    [Test]
    public void IsWaiting_OnlyWhileTheOtherCardPlays()
    {
        Assert.IsTrue(ScorecardTurn.IsWaiting(true, NullTurn));
        Assert.IsTrue(ScorecardTurn.IsWaiting(false, Playing));
        Assert.IsFalse(ScorecardTurn.IsWaiting(true, Playing));
        Assert.IsFalse(ScorecardTurn.IsWaiting(true, GameManager.ProgressPhase.RoundResult));
        Assert.IsFalse(ScorecardTurn.IsWaiting(false, GameManager.ProgressPhase.Dialogue));
    }

    // Unity turns counter-clockwise for a positive angle; the mock's CSS rotate(-.6deg) / rotate(.5deg) is the opposite.
    [TestCase(MinePath, 0.6f)]
    [TestCase(NullPath, -0.5f)]
    public void Card_IsALedgerSheet_400By964_SlightlyTurned(string path, float angle)
    {
        var card = Resources.Load<GameObject>(path);
        var rect = (RectTransform)card.transform;

        Assert.AreEqual(new Vector2(400f, 964f), rect.sizeDelta);
        Assert.AreEqual(angle, Mathf.DeltaAngle(0f, rect.localEulerAngles.z), 0.01f);
        var paper = card.GetComponent<Image>();
        Assert.AreSame(CasinoTheme.Sprite("note-paper"), paper.sprite);
        Assert.AreEqual(Image.Type.Simple, paper.type);
        Assert.IsNotNull(card.GetComponent<ScorecardTurnView>());
        Assert.IsNotNull(card.GetComponentInChildren<StickerStripView>(true));
    }

    [Test]
    public void Cards_SitInsideA1920By1080Screen_ClearOfTheTray()
    {
        var mine = (RectTransform)Resources.Load<GameObject>(MinePath).transform;
        var nulls = (RectTransform)Resources.Load<GameObject>(NullPath).transform;

        // Centre of a 400x964 sheet whose top-left is (24, 96) / whose top-right is 24 from the right edge.
        Assert.AreEqual(new Vector2(0f, 1f), mine.anchorMin);
        Assert.AreEqual(new Vector2(224f, -578f), mine.anchoredPosition);
        Assert.AreEqual(new Vector2(1f, 1f), nulls.anchorMin);
        Assert.AreEqual(new Vector2(-224f, -578f), nulls.anchoredPosition);
    }

    [Test]
    public void ThemePass_KeepsTheLedgerPaperAndItsInk()
    {
        var host = Object.Instantiate(Resources.Load<GameObject>(NullPath));
        try
        {
            CasinoTheme.Apply(host.transform, true);

            Assert.AreSame(CasinoTheme.Sprite("note-paper"), host.GetComponent<Image>().sprite);
            Assert.AreEqual(Image.Type.Simple, host.GetComponent<Image>().type);
            Assert.AreEqual(CasinoTheme.NoteInk, Label(host, "TotalLabel").color);
            TMP_Text total = Label(host, "TotalNumber");
            Assert.AreEqual(CasinoTheme.InkBlue, total.color);
            Assert.AreSame(CasinoTheme.HandFont, total.font);
            Assert.AreEqual(100f, total.fontSize); // the pen font draws small: 100 reads like 60 of the body font
            // The stamp keeps its own red at 88% through the theme pass.
            Color stamp = CasinoTheme.Stamp;
            Assert.AreEqual(new Color(stamp.r, stamp.g, stamp.b, 0.88f), Label(host, "Turn Label").color);
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
    }

    [Test]
    public void TurnView_StampsTheActiveCard_AndDimsTheWaitingOne()
    {
        var host = Object.Instantiate(Resources.Load<GameObject>(NullPath));
        try
        {
            var view = host.GetComponent<ScorecardTurnView>();
            var stamp = Label(host, "Turn Label").transform.parent.gameObject;

            view.Show(true, false);
            Assert.IsTrue(stamp.activeSelf);
            Assert.AreEqual("Null 차례", Label(host, "Turn Label").text);
            Assert.AreEqual(1f, host.GetComponent<CanvasGroup>().alpha);

            view.Show(false, true);
            Assert.IsFalse(stamp.activeSelf);
            Assert.AreEqual(0.84f, host.GetComponent<CanvasGroup>().alpha, 0.001f);

            view.Show(false, false);
            Assert.AreEqual(1f, host.GetComponent<CanvasGroup>().alpha);
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
    }

    [Test]
    public void HoldCountLabel_ShowsHeldOverCap()
    {
        var root = new GameObject("Canvas", typeof(Canvas));
        try
        {
            var label = Object.Instantiate(Resources.Load<HoldCountLabel>(HoldCountLabel.PrefabPath), root.transform);
            label.Show(2, 5);
            Assert.AreEqual("고정 칸", Label(label.gameObject, "Hold Title").text);
            Assert.AreEqual("2 / 5", Label(label.gameObject, "Hold Count").text);
            label.Show(0, 5);
            Assert.AreEqual("0 / 5", Label(label.gameObject, "Hold Count").text);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Settings and back: 64x64 crimson tiles with a 3px gold rim, corner 10 (drawn by MenuSurface, no sprite).
    [TestCase("UI/Hud/SettingsButton")]
    [TestCase("UI/Hud/BackToMenuButton")]
    public void HudButtons_AreCrimsonTilesWithAGoldRim(string path)
    {
        var button = Resources.Load<GameObject>(path).GetComponentInChildren<Button>(true);
        var surface = (MenuSurface)button.targetGraphic;
        var so = new UnityEditor.SerializedObject(surface);

        Assert.AreEqual(new Vector2(64f, 64f), ((RectTransform)button.transform).sizeDelta);
        Assert.AreEqual((Color32)CasinoTheme.Crimson, (Color32)surface.color);
        Assert.AreEqual((Color32)CasinoTheme.Gold, (Color32)so.FindProperty("borderColor").colorValue);
        Assert.AreEqual(3f, so.FindProperty("borderWidth").floatValue);
        Assert.AreEqual(10f, so.FindProperty("cornerRadius").floatValue);
    }

    // Handwritten scores are 64 and totals 100 on both cards (user decision, 2026-12-14: the mock's 50 / 76 looked small).
    [Test]
    public void HandwrittenNumbers_AreLargeEnoughToRead()
    {
        var row = Resources.Load<GameObject>("UI/Containers/YachtPointContainerOnes");
        Assert.AreEqual(64f, Label(row, "PointText").fontSize);
        var nullRow = Resources.Load<OpponentScoreRow>("UI/Elements/OpponentScoreRow");
        Assert.AreEqual(64f, nullRow.Score.fontSize);
        Assert.AreEqual(100f, Label(Resources.Load<GameObject>(MinePath), "TotalNumber").fontSize);
        Assert.AreEqual(100f, Label(Resources.Load<GameObject>(NullPath), "TotalNumber").fontSize);
        foreach (var text in new[] { Label(row, "PointText"), nullRow.Score })
            Assert.IsFalse(text.enableAutoSizing, text.name);
    }

    [TestCase("ui.duel.hold_slots")]
    [TestCase("ui.scorecard.category")]
    public void Keys_AreInTheStringTable(string key) => Assert.IsTrue(Localization.Has(key), key);

    static TMP_Text Label(GameObject root, string name)
    {
        foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            if (label.name == name)
                return label;
        Assert.Fail("no label named " + name);
        return null;
    }
}
