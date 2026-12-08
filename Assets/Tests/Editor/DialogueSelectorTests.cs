using System.Linq;
using DieDiceDie.PlayLoop;
using NUnit.Framework;

public class DialogueSelectorTests
{
    private static DialogueContext Ctx(DialogueTransition t, DuelResult r) =>
        new DialogueContext(t, r, 1, 1, 10, 5, false);

    private static void Expect(DialogueContext c, params string[] ids) =>
        CollectionAssert.AreEqual(ids, DialogueSelector.Candidates(c).ToArray());

    [Test] public void Candidates_Intro() => Expect(Ctx(DialogueTransition.Intro, DuelResult.None), "intro");
    [Test] public void Candidates_AfterDuelWin() => Expect(Ctx(DialogueTransition.AfterDuel, DuelResult.Win), "after_duel.win", "after_duel");
    [Test] public void Candidates_AfterDuelTie() => Expect(Ctx(DialogueTransition.AfterDuel, DuelResult.Tie), "after_duel.tie", "after_duel");
    [Test] public void Candidates_AfterShop() => Expect(Ctx(DialogueTransition.AfterShop, DuelResult.None), "after_shop");
    [Test] public void Candidates_RunEndLoss() => Expect(Ctx(DialogueTransition.RunEnd, DuelResult.Loss), "run_end.loss", "run_end");
    [Test] public void Candidates_RunEndClear() => Expect(Ctx(DialogueTransition.RunEnd, DuelResult.Clear), "run_end.clear", "run_end");

    [Test] public void Candidates_None_IsEmpty() => Expect(Ctx(DialogueTransition.None, DuelResult.Win));

    [Test]
    public void Choose_SkipsMissingIds()
    {
        var c = Ctx(DialogueTransition.AfterDuel, DuelResult.Win);
        Assert.AreEqual("after_duel", DialogueSelector.Choose(c, id => id == "after_duel"));
    }

    [Test]
    public void Choose_NoneExist_ReturnsNull() =>
        Assert.IsNull(DialogueSelector.Choose(Ctx(DialogueTransition.Intro, DuelResult.None), id => false));
}
