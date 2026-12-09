using System.Collections.Generic;
using DieDiceDie.Shop;
using GameLogic.Enum;
using NUnit.Framework;

public class PencilFlowTests
{
    static readonly YachtPointEnum[] OnesToSixes =
    {
        YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
        YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES,
    };

    static PencilFlow Picked(PencilKind kind = PencilKind.Number)
    {
        var flow = new PencilFlow();
        flow.Pick(kind, true);
        return flow;
    }

    static PencilFlow Choosing(int target = 2)
    {
        PencilFlow flow = Picked();
        flow.Select(target);
        return flow;
    }

    [Test]
    public void StartsIdleWithNoPencil()
    {
        var flow = new PencilFlow();
        Assert.AreEqual(PencilStep.Idle, flow.Step);
        Assert.IsFalse(flow.HasPencil);
        Assert.AreEqual(-1, flow.Target);
    }

    [Test]
    public void ClickingAPencilPicksIt()
    {
        var flow = new PencilFlow();
        Assert.IsTrue(flow.Pick(PencilKind.Special, true));
        Assert.AreEqual(PencilStep.Picked, flow.Step);
        Assert.AreEqual(PencilKind.Special, flow.Pencil);
        Assert.IsTrue(flow.HasPencil);
    }

    [Test]
    public void AnUnusablePencilCannotBePicked()
    {
        var flow = new PencilFlow();
        Assert.IsFalse(flow.Pick(PencilKind.Number, false));
        Assert.AreEqual(PencilStep.Idle, flow.Step);
    }

    [Test]
    public void OnlyOnePencilAtATime()
    {
        PencilFlow flow = Picked(PencilKind.Number);
        Assert.IsFalse(flow.Pick(PencilKind.Face, true));
        Assert.AreEqual(PencilKind.Number, flow.Pencil);
    }

    [Test]
    public void ClickingATargetOpensTheChoice()
    {
        PencilFlow flow = Picked();
        Assert.IsTrue(flow.Select(3));
        Assert.AreEqual(PencilStep.Choose, flow.Step);
        Assert.AreEqual(3, flow.Target);
    }

    [Test]
    public void ATargetNeedsAPickedPencil()
    {
        var flow = new PencilFlow();
        Assert.IsFalse(flow.Select(1));
        Assert.AreEqual(PencilStep.Idle, flow.Step);
        Assert.IsFalse(Picked().Select(-1));
    }

    [Test]
    public void ClickingAnotherTargetWhileChoosingMovesTheChoice()
    {
        PencilFlow flow = Choosing(2);
        Assert.IsTrue(flow.Select(4));
        Assert.AreEqual(PencilStep.Choose, flow.Step);
        Assert.AreEqual(4, flow.Target);
    }

    [Test]
    public void CancellingTheChoiceKeepsThePencilPicked()
    {
        PencilFlow flow = Choosing();
        flow.CancelChoice();
        Assert.AreEqual(PencilStep.Picked, flow.Step);
        Assert.AreEqual(-1, flow.Target);
    }

    [Test]
    public void RefusedWriteKeepsThePencilPicked()
    {
        PencilFlow flow = Choosing();
        Assert.IsFalse(flow.Commit(false));
        Assert.AreEqual(PencilStep.Picked, flow.Step);
        Assert.AreEqual(-1, flow.Target);
    }

    [Test]
    public void AcceptedWriteSendsThePencilHomeThenIdle()
    {
        PencilFlow flow = Choosing();
        Assert.IsTrue(flow.Commit(true));
        Assert.AreEqual(PencilStep.Returning, flow.Step);
        Assert.IsFalse(flow.Cancel(), "a written pencil cannot be backed out");
        flow.Returned();
        Assert.AreEqual(PencilStep.Idle, flow.Step);
        Assert.IsFalse(flow.HasPencil);
    }

    [Test]
    public void CommitNeedsTheChoice()
    {
        PencilFlow flow = Picked();
        Assert.IsFalse(flow.Commit(true));
        Assert.AreEqual(PencilStep.Picked, flow.Step);
    }

    [Test]
    public void BackingOutSendsThePencilHome()
    {
        foreach (PencilFlow flow in new[] { Picked(), Choosing() })
        {
            Assert.IsTrue(flow.Cancel());
            Assert.AreEqual(PencilStep.Returning, flow.Step);
            Assert.AreEqual(-1, flow.Target);
            Assert.IsFalse(flow.Select(1), "no targets while it goes home");
            flow.Returned();
            Assert.AreEqual(PencilStep.Idle, flow.Step);
        }

        Assert.IsFalse(new PencilFlow().Cancel(), "nothing to send back");
    }

    [Test]
    public void RestoreDropsEverything()
    {
        PencilFlow flow = Choosing();
        flow.Restore();
        Assert.AreEqual(PencilStep.Idle, flow.Step);
        Assert.AreEqual(-1, flow.Target);
    }

    [Test]
    public void EachPencilHasItsOwnShopAction()
    {
        Assert.AreEqual(ShopAction.NumberPencil, PencilFlow.ActionOf(PencilKind.Number));
        Assert.AreEqual(ShopAction.SpecialPencil, PencilFlow.ActionOf(PencilKind.Special));
        Assert.AreEqual(ShopAction.FacePencil, PencilFlow.ActionOf(PencilKind.Face));
    }

    [Test]
    public void NumberChoicesGoUpToTheLargestFaceAndSkipOnlyTheTargetSlotsNumber()
    {
        var card = new List<YachtPointEnum>(OnesToSixes) { [0] = YachtPointEnum.CHOICE };
        List<PencilFlow.Choice<int>> choices = PencilFlow.NumberChoices(8, card, 1);
        Assert.AreEqual(8, choices.Count);
        Assert.AreEqual(1, choices[0].Value);
        Assert.IsTrue(choices[0].Enabled);
        Assert.IsFalse(choices[1].Enabled, "2 is the target slot's own number");
        Assert.IsTrue(choices[2].Enabled, "3 is in another slot only");
        Assert.IsTrue(choices[6].Enabled);
        Assert.IsTrue(choices[7].Enabled);
    }

    [Test]
    public void NumberChoicesForASpecialSlotAreAllEnabled()
    {
        var card = new List<YachtPointEnum>(OnesToSixes) { [0] = YachtPointEnum.CHOICE };
        foreach (PencilFlow.Choice<int> c in PencilFlow.NumberChoices(6, card, 0))
            Assert.IsTrue(c.Enabled, c.Value.ToString());
    }

    [Test]
    public void NumberChoicesStopAtTheNumberLimit()
    {
        Assert.AreEqual(ShopTuning.MaxNumberFace, PencilFlow.NumberChoices(100, OnesToSixes, 0).Count);
    }

    [Test]
    public void NumberPencilIsUsableWhenEveryNumberIsOnTheCard()
    {
        // Any slot can take another slot's number: 1..6 on a 1..6 card still leaves choices.
        Assert.IsTrue(PencilFlow.HasNumberChoice(6, OnesToSixes));
        Assert.IsTrue(PencilFlow.HasNumberChoice(8, OnesToSixes));
    }

    [Test]
    public void NumberPencilIsUselessOnlyWhenNothingIsWritable()
    {
        Assert.IsFalse(PencilFlow.HasNumberChoice(1, new[] { YachtPointEnum.ONES, YachtPointEnum.ONES }),
            "only 1s exists and every slot already holds it");
        Assert.IsTrue(PencilFlow.HasNumberChoice(1, new[] { YachtPointEnum.ONES, YachtPointEnum.CHOICE }));
        Assert.IsFalse(PencilFlow.HasNumberChoice(6, new YachtPointEnum[0]));
    }

    [Test]
    public void SpecialChoicesAreTheOffersExceptTheSlotsOwnCategory()
    {
        var offers = new[] { YachtPointEnum.CHOICE, YachtPointEnum.YACHT };
        List<PencilFlow.Choice<YachtPointEnum>> choices = PencilFlow.SpecialChoices(offers, YachtPointEnum.YACHT);
        Assert.AreEqual(2, choices.Count);
        Assert.IsTrue(choices[0].Enabled);
        Assert.IsFalse(choices[1].Enabled);
        Assert.IsTrue(PencilFlow.HasSpecialChoice(offers, OnesToSixes));
        Assert.IsFalse(PencilFlow.HasSpecialChoice(new YachtPointEnum[0], OnesToSixes));
        Assert.IsFalse(PencilFlow.HasSpecialChoice(new[] { YachtPointEnum.YACHT }, new[] { YachtPointEnum.YACHT }));
    }

    // Task 16 review: the special strip is drawn (paid) inside the panel, so with no strip yet the special pencil must
    // still count as usable; otherwise the machine reads as spent once the other pencils are unaffordable and the
    // shop never opens it, even when the draw itself is affordable.
    [Test]
    public void SpecialPencilWithoutAStripIsUsableForAPaidDraw()
    {
        Assert.IsTrue(PencilFlow.IsUsable(PencilKind.Special, 6, OnesToSixes, new YachtPointEnum[0], 5));
        Assert.IsTrue(PencilFlow.IsUsable(PencilKind.Special, 6, OnesToSixes, null, 5));
        // A waiting strip is usable only if some offer differs from some slot.
        Assert.IsTrue(PencilFlow.IsUsable(PencilKind.Special, 6, OnesToSixes, new[] { YachtPointEnum.YACHT }, 5));
        Assert.IsFalse(PencilFlow.IsUsable(PencilKind.Special, 6, new[] { YachtPointEnum.YACHT },
            new[] { YachtPointEnum.YACHT }, 5));
        // Nothing to write into.
        Assert.IsFalse(PencilFlow.IsUsable(PencilKind.Special, 6, new YachtPointEnum[0], new YachtPointEnum[0], 5));
    }

    [Test]
    public void NumberAndFacePencilUsabilityIsUnchanged()
    {
        Assert.IsTrue(PencilFlow.IsUsable(PencilKind.Number, 6, OnesToSixes, null, 5));
        Assert.IsFalse(PencilFlow.IsUsable(PencilKind.Number, 6, new YachtPointEnum[0], null, 5));
        Assert.IsTrue(PencilFlow.IsUsable(PencilKind.Face, 6, OnesToSixes, null, 1));
        Assert.IsFalse(PencilFlow.IsUsable(PencilKind.Face, 6, OnesToSixes, null, 0));
    }

    [Test]
    public void FaceChoicesAreOneToTheFaceCountExceptTheCurrentValue()
    {
        List<PencilFlow.Choice<int>> choices = PencilFlow.FaceChoices(8, 3);
        Assert.AreEqual(8, choices.Count);
        Assert.AreEqual(8, choices[7].Value);
        Assert.IsFalse(choices[2].Enabled);
        Assert.IsTrue(choices[0].Enabled);
    }

    [Test]
    public void ChoiceColumnsKeepLongListsShort()
    {
        Assert.AreEqual(1, PencilFlow.ChoiceColumns(4));
        Assert.LessOrEqual((21 + PencilFlow.ChoiceColumns(21) - 1) / PencilFlow.ChoiceColumns(21), 5);
        Assert.LessOrEqual((9 + PencilFlow.ChoiceColumns(9) - 1) / PencilFlow.ChoiceColumns(9), 4);
    }

    [Test]
    public void NetGridFitsEveryDieKind()
    {
        foreach (int faces in new[] { 4, 6, 8, 10, 12, 20 })
        {
            (int columns, int rows) = DieNetCard.GridFor(faces);
            Assert.GreaterOrEqual(columns * rows, faces, "D" + faces);
            Assert.Less(columns * rows - faces, columns, "no empty row for D" + faces);
            Assert.LessOrEqual(rows, 4, "D" + faces);
        }
    }
}
