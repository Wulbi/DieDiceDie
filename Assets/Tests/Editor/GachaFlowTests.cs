using DieDiceDie.Shop;
using NUnit.Framework;

public class GachaFlowTests
{
    static GachaFlow Dispensed()
    {
        var flow = new GachaFlow();
        flow.Turn(GachaFlow.TurnDegrees);
        flow.Dispensed();
        return flow;
    }

    [Test]
    public void StartsAtCrankWithNothingSelected()
    {
        var flow = new GachaFlow();
        Assert.AreEqual(GachaStep.Crank, flow.Step);
        Assert.AreEqual(0f, flow.CrankDegrees);
        Assert.AreEqual(-1, flow.SelectedOffer);
    }

    [Test]
    public void NoMovementDoesNotTurn()
    {
        var flow = new GachaFlow();
        Assert.IsFalse(flow.Turn(0f));
        Assert.AreEqual(GachaStep.Crank, flow.Step);
    }

    [Test]
    public void FullTurnCompletesOnTheStepThatReaches360()
    {
        var flow = new GachaFlow();
        Assert.IsFalse(flow.Turn(90f));
        Assert.IsFalse(flow.Turn(90f));
        Assert.IsFalse(flow.Turn(90f));
        Assert.AreEqual(0.75f, flow.CrankProgress, 1e-4f);
        Assert.IsTrue(flow.Turn(90f));
        Assert.AreEqual(GachaStep.Dispensing, flow.Step);
        Assert.AreEqual(1f, flow.CrankProgress, 1e-4f);
    }

    [Test]
    public void CounterClockwiseFullTurnAlsoCounts()
    {
        var flow = new GachaFlow();
        Assert.IsFalse(flow.Turn(-200f));
        Assert.IsTrue(flow.Turn(-160f));
    }

    [Test]
    public void TurningBackUndoesProgress()
    {
        var flow = new GachaFlow();
        flow.Turn(300f);
        flow.Turn(-300f);
        Assert.AreEqual(0f, flow.CrankProgress, 1e-4f);
        Assert.IsFalse(flow.Turn(300f));
    }

    [Test]
    public void TurnIgnoredOutsideCrankStep()
    {
        var flow = new GachaFlow();
        flow.Turn(360f);
        Assert.IsFalse(flow.Turn(360f));
        flow.Dispensed();
        Assert.IsFalse(flow.Turn(360f));
        Assert.AreEqual(GachaStep.Choose, flow.Step);
    }

    [Test]
    public void RejectedRollResetsTheCrank()
    {
        var flow = new GachaFlow();
        flow.Turn(360f);
        flow.CrankRejected();
        Assert.AreEqual(GachaStep.Crank, flow.Step);
        Assert.AreEqual(0f, flow.CrankDegrees);
        Assert.IsTrue(flow.Turn(360f));
    }

    [Test]
    public void CannotSelectBeforeTheDiceAreOut()
    {
        var flow = new GachaFlow();
        Assert.IsFalse(flow.Select(0, 3));
        flow.Turn(360f);
        Assert.IsFalse(flow.Select(0, 3));
        Assert.AreEqual(-1, flow.SelectedOffer);
    }

    [Test]
    public void SelectingAnOfferShowsTheCard()
    {
        GachaFlow flow = Dispensed();
        Assert.IsTrue(flow.Select(2, 3));
        Assert.AreEqual(GachaStep.Card, flow.Step);
        Assert.AreEqual(2, flow.SelectedOffer);
    }

    [Test]
    public void SelectOutOfRangeIsRejected()
    {
        GachaFlow flow = Dispensed();
        Assert.IsFalse(flow.Select(3, 3));
        Assert.IsFalse(flow.Select(-1, 3));
        Assert.AreEqual(GachaStep.Choose, flow.Step);
    }

    [Test]
    public void SelectingAnotherOfferWhilePickingReplaceReturnsToCard()
    {
        GachaFlow flow = Dispensed();
        flow.Select(0, 3);
        Assert.IsTrue(flow.BeginReplace());
        Assert.AreEqual(GachaStep.PickReplace, flow.Step);
        Assert.IsTrue(flow.Select(1, 3));
        Assert.AreEqual(GachaStep.Card, flow.Step);
        Assert.AreEqual(1, flow.SelectedOffer);
    }

    [Test]
    public void ReplaceNeedsTheCard()
    {
        GachaFlow flow = Dispensed();
        Assert.IsFalse(flow.BeginReplace());
        Assert.AreEqual(GachaStep.Choose, flow.Step);
    }

    [Test]
    public void DeselectGoesBackToChoosing()
    {
        GachaFlow flow = Dispensed();
        flow.Select(1, 3);
        flow.BeginReplace();
        flow.Deselect();
        Assert.AreEqual(GachaStep.Choose, flow.Step);
        Assert.AreEqual(-1, flow.SelectedOffer);
    }

    [Test]
    public void FailedTakeLeavesTheOffersSelectable()
    {
        GachaFlow flow = Dispensed();
        flow.Select(1, 3);
        flow.BeginReplace();
        flow.TakeFailed();
        Assert.AreEqual(GachaStep.Choose, flow.Step);
        Assert.AreEqual(-1, flow.SelectedOffer);
        Assert.IsTrue(flow.Select(0, 3));
    }

    [Test]
    public void TakenIsFinal()
    {
        GachaFlow flow = Dispensed();
        flow.Select(0, 3);
        flow.Taken();
        Assert.AreEqual(GachaStep.Done, flow.Step);
        Assert.IsFalse(flow.Select(1, 3));
        Assert.IsFalse(flow.Turn(360f));
    }

    [Test]
    public void TakenNeedsASelection()
    {
        GachaFlow flow = Dispensed();
        flow.Taken();
        Assert.AreEqual(GachaStep.Choose, flow.Step);
    }

    [Test]
    public void RestoreFollowsTheVisit()
    {
        var flow = new GachaFlow();
        flow.Turn(200f);
        flow.Restore(used: false, offerCount: 0);
        Assert.AreEqual(GachaStep.Crank, flow.Step);
        Assert.AreEqual(0f, flow.CrankDegrees);

        flow.Restore(used: false, offerCount: 3);
        Assert.AreEqual(GachaStep.Choose, flow.Step);

        flow.Select(0, 3);
        flow.Restore(used: true, offerCount: 3);
        Assert.AreEqual(GachaStep.Done, flow.Step);
        Assert.AreEqual(-1, flow.SelectedOffer);
    }

    [Test]
    public void AddIsDisabledAtSevenDice()
    {
        Assert.IsTrue(GachaFlow.AddEnabled(6));
        Assert.IsFalse(GachaFlow.AddEnabled(ShopTuning.MaxPlayerDice));
    }

    [Test]
    public void ReplaceNeedsAtLeastOneDie()
    {
        Assert.IsTrue(GachaFlow.ReplaceEnabled(1));
        Assert.IsTrue(GachaFlow.ReplaceEnabled(ShopTuning.MaxPlayerDice));
        Assert.IsFalse(GachaFlow.ReplaceEnabled(0));
    }

    [Test]
    public void RowOffsetsAreCenteredAndEvenlySpaced()
    {
        Assert.AreEqual(0f, GachaFlow.RowOffset(0, 1, 2f), 1e-5f);
        Assert.AreEqual(-2f, GachaFlow.RowOffset(0, 3, 2f), 1e-5f);
        Assert.AreEqual(0f, GachaFlow.RowOffset(1, 3, 2f), 1e-5f);
        Assert.AreEqual(2f, GachaFlow.RowOffset(2, 3, 2f), 1e-5f);
        Assert.AreEqual(-1f, GachaFlow.RowOffset(0, 2, 2f), 1e-5f);
        Assert.AreEqual(1f, GachaFlow.RowOffset(1, 2, 2f), 1e-5f);
    }
}
