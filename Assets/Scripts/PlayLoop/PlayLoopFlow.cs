namespace DieDiceDie.PlayLoop
{
    public enum LoopEvent { GameStart, TutorialStart, DuelWon, DuelWonRunCleared, DuelTied, DuelLost, DuelForfeited, DuelInterrupted, ShopFinished, NewRunChosen }
    public enum DialogueTransition { None, Intro, AfterDuel, AfterShop, RunEnd }
    public enum LoopDestination { Duel, Practice, Shop, Rematch, RunResult, NewRunDuel, Halt }

    public readonly struct LoopStep
    {
        public readonly DialogueTransition Beat;
        public readonly bool RunEndEffect;
        public readonly LoopDestination Next;

        public LoopStep(DialogueTransition beat, bool runEndEffect, LoopDestination next)
        {
            Beat = beat;
            RunEndEffect = runEndEffect;
            Next = next;
        }
    }

    public static class PlayLoopFlow
    {
        /// <param name="consecutiveInterrupts">Interrupted duels in a row before this event (0 after a normal finish).</param>
        public static LoopStep Next(LoopEvent e, int consecutiveInterrupts)
        {
            switch (e)
            {
                case LoopEvent.GameStart: return new LoopStep(DialogueTransition.Intro, false, LoopDestination.Duel);
                case LoopEvent.TutorialStart: return new LoopStep(DialogueTransition.Intro, false, LoopDestination.Practice);
                case LoopEvent.DuelWon: return new LoopStep(DialogueTransition.AfterDuel, false, LoopDestination.Shop);
                case LoopEvent.DuelTied: return new LoopStep(DialogueTransition.AfterDuel, false, LoopDestination.Rematch);
                case LoopEvent.DuelLost:
                case LoopEvent.DuelForfeited:
                case LoopEvent.DuelWonRunCleared:
                    return new LoopStep(DialogueTransition.None, true, LoopDestination.RunResult);
                case LoopEvent.DuelInterrupted:
                    return new LoopStep(DialogueTransition.None, false,
                        consecutiveInterrupts == 0 ? LoopDestination.NewRunDuel : LoopDestination.Halt);
                case LoopEvent.ShopFinished: return new LoopStep(DialogueTransition.AfterShop, false, LoopDestination.Duel);
                case LoopEvent.NewRunChosen: return new LoopStep(DialogueTransition.None, false, LoopDestination.NewRunDuel);
                default: return new LoopStep(DialogueTransition.None, false, LoopDestination.Halt);
            }
        }
    }
}
