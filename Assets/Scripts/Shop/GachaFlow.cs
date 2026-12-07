using System;

namespace DieDiceDie.Shop
{
    /// <summary>Where the 3D gacha is in one shop visit.</summary>
    public enum GachaStep
    {
        /// <summary>Waiting for the handle to be turned a full circle.</summary>
        Crank,
        /// <summary>The handle went round; the capsules are rolling out.</summary>
        Dispensing,
        /// <summary>The offered dice are on the table; none is picked.</summary>
        Choose,
        /// <summary>One offer is picked and the add/replace card is up.</summary>
        Card,
        /// <summary>"교체" was chosen: waiting for a click on one of the player's dice.</summary>
        PickReplace,
        /// <summary>A die was taken; the gacha is used for this visit.</summary>
        Done,
    }

    /// <summary>
    /// Step and selection state of the gacha machine's controls (no Unity objects, no randomness: the offers come
    /// from <see cref="GameManager.TryRollGacha"/>). The crank counts the net angle the handle was dragged through, in
    /// either direction; a full turn either way rolls.
    /// </summary>
    public sealed class GachaFlow
    {
        public const float TurnDegrees = 360f;

        public GachaStep Step { get; private set; } = GachaStep.Crank;

        /// <summary>Net drag angle on the handle this attempt (clockwise positive).</summary>
        public float CrankDegrees { get; private set; }

        /// <summary>0..1 share of the full turn.</summary>
        public float CrankProgress => Math.Min(1f, Math.Abs(CrankDegrees) / TurnDegrees);

        /// <summary>Index into the gacha offers, or -1.</summary>
        public int SelectedOffer { get; private set; } = -1;

        /// <summary>Adds one drag step to the crank; true exactly when this step completes the turn.</summary>
        public bool Turn(float deltaDegrees)
        {
            if (Step != GachaStep.Crank)
                return false;

            CrankDegrees += deltaDegrees;
            if (Math.Abs(CrankDegrees) < TurnDegrees)
                return false;

            Step = GachaStep.Dispensing;
            return true;
        }

        /// <summary>The roll was refused (the shop is not usable right now): the crank starts over.</summary>
        public void CrankRejected()
        {
            Step = GachaStep.Crank;
            CrankDegrees = 0f;
        }

        /// <summary>The dice are on the table.</summary>
        public void Dispensed()
        {
            if (Step == GachaStep.Dispensing)
                Step = GachaStep.Choose;
        }

        /// <summary>Picks offer <paramref name="offer"/> (also switches from another pick); shows the card.</summary>
        public bool Select(int offer, int offerCount)
        {
            if (!IsChoosing || offer < 0 || offer >= offerCount)
                return false;

            SelectedOffer = offer;
            Step = GachaStep.Card;
            return true;
        }

        /// <summary>Drops the pick; the offers stay on the table.</summary>
        public void Deselect()
        {
            if (!IsChoosing)
                return;

            SelectedOffer = -1;
            Step = GachaStep.Choose;
        }

        /// <summary>"교체" on the card: the player's dice become the targets.</summary>
        public bool BeginReplace()
        {
            if (Step != GachaStep.Card)
                return false;

            Step = GachaStep.PickReplace;
            return true;
        }

        /// <summary>The game refused the take: everything is selectable again.</summary>
        public void TakeFailed() => Deselect();

        /// <summary>The game accepted the take.</summary>
        public void Taken()
        {
            if (SelectedOffer >= 0 && (Step == GachaStep.Card || Step == GachaStep.PickReplace))
                Step = GachaStep.Done;
        }

        /// <summary>Puts the flow where the game is: gacha used, offers waiting, or nothing rolled yet.</summary>
        public void Restore(bool used, int offerCount)
        {
            CrankDegrees = 0f;
            SelectedOffer = -1;
            Step = used ? GachaStep.Done : offerCount > 0 ? GachaStep.Choose : GachaStep.Crank;
        }

        bool IsChoosing => Step == GachaStep.Choose || Step == GachaStep.Card || Step == GachaStep.PickReplace;

        /// <summary>"추가" is offered below the dice limit.</summary>
        public static bool AddEnabled(int diceCount) => PlayerDiceRules.CanAdd(diceCount);

        /// <summary>"교체" needs a die to give up.</summary>
        public static bool ReplaceEnabled(int diceCount) => diceCount >= ShopTuning.MinPlayerDice;

        /// <summary>Offset of item <paramref name="index"/> in a centered row of <paramref name="count"/>.</summary>
        public static float RowOffset(int index, int count, float spacing) => (index - (count - 1) * 0.5f) * spacing;
    }
}
