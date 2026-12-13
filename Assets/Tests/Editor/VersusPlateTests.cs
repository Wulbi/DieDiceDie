using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using Phase = GameManager.ProgressPhase;
using Outcome = GameManager.DuelOutcome;

public class VersusPlateTests
{
    [Test]
    public void Lead_GoesToTheHigherScore()
    {
        Assert.AreEqual(VersusLead.Null, VersusPlate.Lead(26, 29));
        Assert.AreEqual(VersusLead.Mine, VersusPlate.Lead(30, 29));
        Assert.AreEqual(VersusLead.None, VersusPlate.Lead(5, 5));
    }

    [Test]
    public void StatusKey_NamesWhoseTurnItIs()
    {
        Assert.AreEqual("ui.duel.turn.mine", VersusPlate.StatusKey(Phase.Playing, Outcome.None, false));
        Assert.AreEqual("ui.duel.turn.null", VersusPlate.StatusKey(Phase.OpponentTurn, Outcome.None, false));
    }

    [Test]
    public void StatusKey_ShowsTheResultOnceTheDuelIsDecided()
    {
        Assert.AreEqual("ui.duel.status.you_win_round", VersusPlate.StatusKey(Phase.RoundResult, Outcome.Win, false));
        Assert.AreEqual("ui.duel.status.run_cleared", VersusPlate.StatusKey(Phase.RoundResult, Outcome.Win, true));
        Assert.AreEqual("ui.duel.status.draw", VersusPlate.StatusKey(Phase.RoundResult, Outcome.Tie, false));
        Assert.AreEqual("ui.duel.status.run_ended", VersusPlate.StatusKey(Phase.RoundResult, Outcome.Loss, false));
        Assert.AreEqual("ui.duel.status.interrupted", VersusPlate.StatusKey(Phase.RoundResult, Outcome.Interrupted, false));
    }

    // A dialogue beat after a duel keeps the result line; one before the first duel says whose turn comes next.
    [Test]
    public void StatusKey_DuringDialogue_KeepsTheLastResult()
    {
        Assert.AreEqual("ui.duel.status.run_ended", VersusPlate.StatusKey(Phase.Dialogue, Outcome.Loss, false));
        Assert.AreEqual("ui.duel.turn.mine", VersusPlate.StatusKey(Phase.Dialogue, Outcome.None, false));
    }

    [Test]
    public void StatusKey_InTheShop_SaysTheRoundWasWon()
    {
        Assert.AreEqual("ui.duel.status.round_won", VersusPlate.StatusKey(Phase.Shop, Outcome.Win, false));
    }

    [TestCase("ui.duel.turn.mine")]
    [TestCase("ui.duel.turn.null")]
    [TestCase("ui.duel.you")]
    public void NewKeys_AreInTheStringTable(string key)
    {
        DieDiceDie.Localization.Unload(); // read the real table, not one a previous test loaded
        Assert.IsTrue(DieDiceDie.Localization.Has(key), key);
    }

    // The panel theme recolours every label on the panel; the plate's scores must keep their meaning.
    [Test]
    public void View_KeepsTheLeaderCrimson_AfterTheThemeIsApplied()
    {
        var root = new GameObject("Panel", typeof(RectTransform));
        try
        {
            var view = Object.Instantiate(Resources.Load<VersusPlateView>(VersusPlateView.PrefabPath), root.transform);
            view.Show(26, 29, "status");
            CasinoTheme.Apply(root.transform);

            Assert.AreEqual(CasinoTheme.Crimson, Label(view, "Null Score").color);
            Assert.AreEqual(CasinoTheme.Ink, Label(view, "Mine Score").color);
            Assert.AreEqual("26", Label(view, "Mine Score").text);
            Assert.AreEqual("29", Label(view, "Null Score").text);
            Assert.AreEqual("Null", Label(view, "Null Name").text);
            Assert.AreEqual(CasinoTheme.TitleFont, Label(view, "Null Name").font);
            Assert.AreEqual(CasinoTheme.Crimson, Label(view, "Status").color);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Name first, number second on both sides.
    [Test]
    public void View_PutsEachNameLeftOfItsScore()
    {
        var root = new GameObject("Canvas", typeof(Canvas));
        try
        {
            var view = Object.Instantiate(Resources.Load<VersusPlateView>(VersusPlateView.PrefabPath), root.transform);
            view.Show(1234, 1234, "status");
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.transform);
            Canvas.ForceUpdateCanvases();

            Assert.Less(Label(view, "Mine Name").transform.position.x, Label(view, "Mine Score").transform.position.x);
            Assert.Less(Label(view, "Null Name").transform.position.x, Label(view, "Null Score").transform.position.x);
            Assert.Less(Label(view, "Mine Score").transform.position.x, Label(view, "Status").transform.position.x);
            Assert.Less(Label(view, "Status").transform.position.x, Label(view, "Null Name").transform.position.x);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static TMP_Text Label(VersusPlateView view, string name)
    {
        foreach (var label in view.GetComponentsInChildren<TMP_Text>(true))
            if (label.name == name)
                return label;
        Assert.Fail("no label named " + name);
        return null;
    }
}
