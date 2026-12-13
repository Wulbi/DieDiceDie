using UnityEngine;

namespace DieDiceDie.UI
{
    /// <summary>Where a score on the ledger stands: nothing yet, pencilled in, about to be written, written.</summary>
    public enum ScoreBoxState { Empty, Preview, Hover, Committed }

    public readonly struct ScoreBoxLook
    {
        public readonly Color Text;
        /// <summary>Draw the hand-drawn red circle around the number.</summary>
        public readonly bool Circle;
        /// <summary>Tint the whole row.</summary>
        public readonly bool RowTint;

        public ScoreBoxLook(Color text, bool circle, bool rowTint)
        {
            Text = text;
            Circle = circle;
            RowTint = rowTint;
        }
    }

    /// <summary>
    /// How a score is written on the ledger paper (DESIGN.md): a preview is pencil grey (also when stickers raise
    /// it: it is not written yet), the row under the pointer is red and circled, a recorded score is blue ink, or
    /// red when stickers raised it.
    /// </summary>
    public static class ScoreBoxStyle
    {
        public static ScoreBoxLook For(ScoreBoxState state, bool boosted)
        {
            switch (state)
            {
                case ScoreBoxState.Hover:
                    return new ScoreBoxLook(CasinoTheme.Stamp, true, true);
                case ScoreBoxState.Preview:
                    return new ScoreBoxLook(CasinoTheme.Pencil, false, false);
                case ScoreBoxState.Committed:
                    return new ScoreBoxLook(boosted ? CasinoTheme.Stamp : CasinoTheme.InkBlue, false, false);
                default:
                    return new ScoreBoxLook(CasinoTheme.NoteLine, false, false);
            }
        }
    }
}
