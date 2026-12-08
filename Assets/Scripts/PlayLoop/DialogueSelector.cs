using System;
using System.Collections.Generic;

namespace DieDiceDie.PlayLoop
{
    public enum DuelResult { None, Win, Tie, Loss, Clear }

    public readonly struct DialogueContext
    {
        public readonly DialogueTransition Transition;
        public readonly DuelResult Result;
        public readonly int Duel, Attempt, PlayerTotal, OpponentTotal;
        public readonly bool Forfeit;

        public DialogueContext(DialogueTransition transition, DuelResult result, int duel, int attempt, int playerTotal, int opponentTotal, bool forfeit)
        {
            Transition = transition;
            Result = result;
            Duel = duel;
            Attempt = attempt;
            PlayerTotal = playerTotal;
            OpponentTotal = opponentTotal;
            Forfeit = forfeit;
        }
    }

    public static class DialogueSelector
    {
        private static readonly string[] Empty = new string[0];
        private static readonly string[] Intro = { "intro" };
        private static readonly string[] AfterDuelWin = { "after_duel.win", "after_duel" };
        private static readonly string[] AfterDuelTie = { "after_duel.tie", "after_duel" };
        private static readonly string[] AfterShop = { "after_shop" };
        private static readonly string[] RunEndLoss = { "run_end.loss", "run_end" };
        private static readonly string[] RunEndClear = { "run_end.clear", "run_end" };

        /// <summary>Dialogue event IDs to try, most specific first.</summary>
        public static IReadOnlyList<string> Candidates(DialogueContext c)
        {
            switch (c.Transition)
            {
                case DialogueTransition.Intro: return Intro;
                case DialogueTransition.AfterShop: return AfterShop;
                case DialogueTransition.AfterDuel:
                    if (c.Result == DuelResult.Win) return AfterDuelWin;
                    if (c.Result == DuelResult.Tie) return AfterDuelTie;
                    return Empty;
                case DialogueTransition.RunEnd:
                    if (c.Result == DuelResult.Loss) return RunEndLoss;
                    if (c.Result == DuelResult.Clear) return RunEndClear;
                    return Empty;
                default: return Empty;
            }
        }

        /// <summary>First candidate for which exists returns true, else null.</summary>
        public static string Choose(DialogueContext c, Func<string, bool> exists)
        {
            foreach (var id in Candidates(c))
                if (exists(id)) return id;
            return null;
        }
    }
}
