using DieDiceDie;
using DieDiceDie.PlayLoop;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RunPipsTests
{
    GameObject _root;
    string _language;

    [SetUp]
    public void SetUp()
    {
        _language = Localization.Language;
        Localization.Unload();
        Localization.Language = Localization.Korean;
        _root = new GameObject("Canvas", typeof(Canvas));
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
        Localization.Language = _language;
        Localization.Unload();
    }

    const PipState W = PipState.Won, L = PipState.Lost, A = PipState.Ahead;

    [Test]
    public void LostOnTheThirdDuel() => Assert.AreEqual(new[] { W, W, L, A, A }, RunPips.For(3, 5, false));

    [Test]
    public void ClearedRun_IsAllWon() => Assert.AreEqual(new[] { W, W, W, W, W }, RunPips.For(5, 5, true));

    [Test]
    public void LostOnTheFirstDuel() => Assert.AreEqual(new[] { L, A, A, A, A }, RunPips.For(1, 5, false));

    // Odd inputs still give one pip per duel and never throw.
    [TestCase(0, 5, false)]
    [TestCase(9, 5, false)]
    [TestCase(2, 0, false)]
    [TestCase(-1, 3, true)]
    public void OddInputs_GiveOnePipPerDuel(int reached, int total, bool cleared)
    {
        PipState[] pips = RunPips.For(reached, total, cleared);
        Assert.AreEqual(Mathf.Max(total, 0), pips.Length);
        int lost = 0;
        foreach (PipState pip in pips)
            if (pip == L)
                lost++;
        Assert.LessOrEqual(lost, 1);
    }

    [TestCase(107, 127, true)]
    [TestCase(230, 190, false)]
    [TestCase(50, 50, false)]
    public void PlayerLost_OnlyWithFewerPoints(int mine, int nulls, bool expected)
        => Assert.AreEqual(expected, RunResultText.PlayerLost(mine, nulls));

    [Test]
    public void ShortCaptions_AndTheQuote()
    {
        Assert.AreEqual("이번 판", Localization.Get("ui.run_result.this_duel_short"));
        Assert.AreEqual("총 점수", Localization.Get("ui.run_result.total_short"));
        Localization.Language = Localization.English;
        Assert.AreEqual("This duel", Localization.Get("ui.run_result.this_duel_short"));
        Assert.AreEqual("Total", Localization.Get("ui.run_result.total_short"));
    }

    // ---- the sheet ----

    RunResultPanel Spawn()
    {
        var panel = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/RunResultPanel"), _root.transform)
            .GetComponent<RunResultPanel>();
        // The prefab keeps its view off until the panel shows; the fit checks need the labels live.
        foreach (var t in panel.GetComponentsInChildren<Transform>(true))
            if (t.name == "View")
                t.gameObject.SetActive(true);
        return panel;
    }

    static RunResultSummary Loss() => new RunResultSummary(false, 3, 5, 107, 127, 182, null);
    static RunResultSummary Clear() => new RunResultSummary(true, 5, 5, 230, 190, 630, null);

    [Test]
    public void Sheet_IsPaper_WithOneButton()
    {
        RunResultPanel panel = Spawn();
        var card = (RectTransform)Find(panel.transform, "Run Result Card");
        Assert.AreEqual(new Vector2(880f, 860f), card.sizeDelta);
        Assert.AreEqual("frame", card.GetComponent<Image>().sprite.name);
        Button[] buttons = card.GetComponentsInChildren<Button>(true);
        Assert.AreEqual(1, buttons.Length, "start a new run is the only action");
        Assert.AreEqual("pill", buttons[0].GetComponent<Image>().sprite.name);
        Assert.GreaterOrEqual(((RectTransform)buttons[0].transform).sizeDelta.y, 56f);
        Assert.AreEqual(110f, Label(panel.transform, "Run Result Title").fontSize);
    }

    [Test]
    public void Loss_ShowsCrimsonVerdict_PipsAndTheLosersNumberSoft()
    {
        RunResultPanel panel = Spawn();
        panel.Draw(Loss());

        Assert.AreEqual("패배", Label(panel.transform, "Run Result Title").text);
        Assert.AreEqual(CasinoTheme.Crimson, Label(panel.transform, "Run Result Title").color);
        Assert.AreEqual(CasinoTheme.Ink, Find(panel.transform, "Pip 1").GetComponent<Image>().color);
        Assert.AreEqual("step-dot", Find(panel.transform, "Pip 1").GetComponent<Image>().sprite.name);
        Assert.AreEqual(CasinoTheme.Crimson, Find(panel.transform, "Pip 3").GetComponent<Image>().color);
        Assert.AreEqual("step-ring", Find(panel.transform, "Pip 4").GetComponent<Image>().sprite.name);
        Assert.AreEqual(new Vector2(46f, 46f), ((RectTransform)Find(panel.transform, "Pip 1")).sizeDelta);
        Assert.AreEqual("107", Label(panel.transform, "My Score").text);
        Assert.AreEqual("127", Label(panel.transform, "Null Score").text);
        Assert.AreEqual(CasinoTheme.InkSoft, Label(panel.transform, "My Score").color, "the loser's number is soft");
        Assert.AreEqual(CasinoTheme.Ink, Label(panel.transform, "Null Score").color);
        Assert.AreEqual("나", Label(panel.transform, "My Name").text);
        Assert.AreEqual("Null", Label(panel.transform, "Their Name").text);
        Assert.AreEqual("182", Label(panel.transform, "Total").text);
        Assert.AreEqual(56f, Label(panel.transform, "My Score").fontSize);
    }

    [Test]
    public void Clear_ShowsDarkGoldVerdict_AllPipsWon_AndNullsNumberSoft()
    {
        RunResultPanel panel = Spawn();
        panel.Draw(Clear());

        Assert.AreEqual("승리", Label(panel.transform, "Run Result Title").text);
        Assert.AreEqual(CasinoTheme.GoldDark, Label(panel.transform, "Run Result Title").color);
        for (int i = 1; i <= 5; i++)
            Assert.AreEqual(CasinoTheme.Ink, Find(panel.transform, "Pip " + i).GetComponent<Image>().color, "pip " + i);
        Assert.AreEqual(CasinoTheme.Ink, Label(panel.transform, "My Score").color);
        Assert.AreEqual(CasinoTheme.InkSoft, Label(panel.transform, "Null Score").color);
    }

    [Test]
    public void ATie_LeavesBothNumbersInk()
    {
        RunResultPanel panel = Spawn();
        panel.Draw(new RunResultSummary(false, 2, 5, 50, 50, 90, null));
        Assert.AreEqual(CasinoTheme.Ink, Label(panel.transform, "My Score").color);
        Assert.AreEqual(CasinoTheme.Ink, Label(panel.transform, "Null Score").color);
    }

    // A run of three duels shows three pips, not five.
    [Test]
    public void FewerDuels_ShowFewerPips()
    {
        RunResultPanel panel = Spawn();
        panel.Draw(new RunResultSummary(false, 2, 3, 10, 20, 30, null));
        Assert.IsTrue(Find(panel.transform, "Pip 3").gameObject.activeSelf);
        Assert.IsFalse(Find(panel.transform, "Pip 4").gameObject.activeSelf);
        Assert.IsFalse(Find(panel.transform, "Pip 5").gameObject.activeSelf);
    }

    [TestCase("ko")]
    [TestCase("en")]
    public void FourDigitScores_FitOnOneLine(string language)
    {
        Localization.Language = language;
        RunResultPanel panel = Spawn();
        panel.Draw(new RunResultSummary(false, 3, 5, 1234, 1234, 12345, null));
        Canvas.ForceUpdateCanvases();
        var row = (RectTransform)Find(panel.transform, "Duel Scores");
        LayoutRebuilder.ForceRebuildLayoutImmediate(row);
        Assert.LessOrEqual(LayoutUtility.GetPreferredWidth(row), ((RectTransform)row.parent).rect.width, "나 1234 / Null 1234");
        int checkedLabels = 0;
        foreach (var label in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            // The score row sizes its labels itself; its own width check above covers them.
            if (!label.gameObject.activeInHierarchy || label.transform.parent.GetComponent<HorizontalLayoutGroup>() != null)
                continue;
            checkedLabels++;
            label.ForceMeshUpdate();
            Assert.LessOrEqual(label.textBounds.size.x, label.rectTransform.rect.width + 3f, label.name + ": " + label.text);
        }
        Assert.GreaterOrEqual(checkedLabels, 10, "the sheet's labels were live for the check");
    }

    static Transform Find(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name)
                return t;
        Assert.Fail("nothing named " + name);
        return null;
    }

    static TMP_Text Label(Transform root, string name) => Find(root, name).GetComponent<TMP_Text>();
}
