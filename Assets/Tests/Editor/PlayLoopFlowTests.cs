using System;
using DieDiceDie.PlayLoop;
using NUnit.Framework;

public class PlayLoopFlowTests
{
    private static void Check(LoopStep s, DialogueTransition beat, bool effect, LoopDestination next)
    {
        Assert.AreEqual(beat, s.Beat);
        Assert.AreEqual(effect, s.RunEndEffect);
        Assert.AreEqual(next, s.Next);
    }

    [Test] public void Next_GameStart_PlaysIntroThenDuel() =>
        Check(PlayLoopFlow.Next(LoopEvent.GameStart, 0), DialogueTransition.Intro, false, LoopDestination.Duel);

    [Test] public void Next_TutorialStart_PlaysIntroThenPractice() =>
        Check(PlayLoopFlow.Next(LoopEvent.TutorialStart, 0), DialogueTransition.Intro, false, LoopDestination.Practice);

    [Test] public void Next_DuelWon_PlaysAfterDuelThenShop() =>
        Check(PlayLoopFlow.Next(LoopEvent.DuelWon, 0), DialogueTransition.AfterDuel, false, LoopDestination.Shop);

    [Test] public void Next_DuelTied_PlaysAfterDuelThenRematch() =>
        Check(PlayLoopFlow.Next(LoopEvent.DuelTied, 0), DialogueTransition.AfterDuel, false, LoopDestination.Rematch);

    [Test] public void Next_DuelLost_RunEndEffectThenResult() =>
        Check(PlayLoopFlow.Next(LoopEvent.DuelLost, 0), DialogueTransition.None, true, LoopDestination.RunResult);

    [Test] public void Next_DuelForfeited_SameAsLoss() =>
        Check(PlayLoopFlow.Next(LoopEvent.DuelForfeited, 0), DialogueTransition.None, true, LoopDestination.RunResult);

    [Test] public void Next_RunCleared_RunEndEffectThenResult() =>
        Check(PlayLoopFlow.Next(LoopEvent.DuelWonRunCleared, 0), DialogueTransition.None, true, LoopDestination.RunResult);

    [Test] public void Next_FirstInterrupt_StartsNewRun() =>
        Check(PlayLoopFlow.Next(LoopEvent.DuelInterrupted, 0), DialogueTransition.None, false, LoopDestination.NewRunDuel);

    [Test] public void Next_SecondConsecutiveInterrupt_Halts() =>
        Check(PlayLoopFlow.Next(LoopEvent.DuelInterrupted, 1), DialogueTransition.None, false, LoopDestination.Halt);

    [Test] public void Next_ShopFinished_PlaysAfterShopThenDuel() =>
        Check(PlayLoopFlow.Next(LoopEvent.ShopFinished, 0), DialogueTransition.AfterShop, false, LoopDestination.Duel);

    [Test] public void Next_NewRunChosen_NoBeat() =>
        Check(PlayLoopFlow.Next(LoopEvent.NewRunChosen, 0), DialogueTransition.None, false, LoopDestination.NewRunDuel);

    [Test]
    public void Next_EveryEvent_RunEndIsNeverABeat()
    {
        foreach (LoopEvent e in Enum.GetValues(typeof(LoopEvent)))
            foreach (int n in new[] { 0, 1 })
            {
                var s = PlayLoopFlow.Next(e, n);
                Assert.AreNotEqual(DialogueTransition.RunEnd, s.Beat, e.ToString());
                if (s.RunEndEffect) Assert.AreEqual(DialogueTransition.None, s.Beat, e.ToString());
            }
    }
}
