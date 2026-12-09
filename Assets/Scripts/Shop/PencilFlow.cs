using System;
using System.Collections.Generic;
using GameLogic.Enum;

namespace DieDiceDie.Shop
{
    /// <summary>The sharpener's three pencils.</summary>
    public enum PencilKind { Number, Special, Face }

    /// <summary>Where the pencil sharpener is with the pencil currently out of its resting place.</summary>
    public enum PencilStep
    {
        /// <summary>All pencils lie by the score sheet; one can be picked.</summary>
        Idle,
        /// <summary>A pencil is picked up; its targets are highlighted.</summary>
        Picked,
        /// <summary>A target was clicked; the choice card is up.</summary>
        Choose,
        /// <summary>The pencil is going back to where it lay (written with, or put back).</summary>
        Returning,
    }

    /// <summary>
    /// Step state of the pencil sharpener's controls, plus the rules for what each pencil may write (no Unity
    /// objects; the writes themselves go through <see cref="GameManager"/>). Only one pencil is out at a time: it is
    /// picked, a target is clicked, a value is chosen and offered to the game.
    /// </summary>
    public sealed class PencilFlow
    {
        /// <summary>One button of the choice card.</summary>
        public readonly struct Choice<T>
        {
            public readonly T Value;
            public readonly bool Enabled;

            public Choice(T value, bool enabled)
            {
                Value = value;
                Enabled = enabled;
            }
        }

        public PencilStep Step { get; private set; } = PencilStep.Idle;

        /// <summary>The pencil that is out (meaningful while <see cref="HasPencil"/>).</summary>
        public PencilKind Pencil { get; private set; }

        public bool HasPencil => Step != PencilStep.Idle;

        /// <summary>The clicked target (a score slot or a die face) while choosing, or -1.</summary>
        public int Target { get; private set; } = -1;

        public static ShopAction ActionOf(PencilKind kind) => kind switch
        {
            PencilKind.Number => ShopAction.NumberPencil,
            PencilKind.Special => ShopAction.SpecialPencil,
            _ => ShopAction.FacePencil,
        };

        /// <summary>Picks up <paramref name="kind"/>; only when no pencil is out and it can be used.</summary>
        public bool Pick(PencilKind kind, bool usable)
        {
            if (Step != PencilStep.Idle || !usable)
                return false;

            Pencil = kind;
            Step = PencilStep.Picked;
            return true;
        }

        /// <summary>Clicks <paramref name="target"/> with the picked pencil (another target while choosing moves the choice).</summary>
        public bool Select(int target)
        {
            if (target < 0 || (Step != PencilStep.Picked && Step != PencilStep.Choose))
                return false;

            Target = target;
            Step = PencilStep.Choose;
            return true;
        }

        /// <summary>The choice card was closed without a pick: the pencil stays picked.</summary>
        public void CancelChoice()
        {
            if (Step != PencilStep.Choose)
                return;

            Step = PencilStep.Picked;
            Target = -1;
        }

        /// <summary>
        /// A value was picked and offered to the game. Accepted: the pencil goes home (it is now used). Refused: it
        /// stays picked. True when it was accepted from the choice.
        /// </summary>
        public bool Commit(bool accepted)
        {
            if (Step != PencilStep.Choose)
                return false;

            Target = -1;
            Step = accepted ? PencilStep.Returning : PencilStep.Picked;
            return accepted;
        }

        /// <summary>
        /// Backs out of an unwritten pencil: it goes home without using anything. True when a pencil must be sent
        /// back; false when none is out or it is already going home.
        /// </summary>
        public bool Cancel()
        {
            if (Step != PencilStep.Picked && Step != PencilStep.Choose)
                return false;

            Step = PencilStep.Returning;
            Target = -1;
            return true;
        }

        public void Returned()
        {
            if (Step == PencilStep.Returning)
                Restore();
        }

        /// <summary>No pencil out, no target.</summary>
        public void Restore()
        {
            Step = PencilStep.Idle;
            Target = -1;
        }

        // ---- What each pencil may write ----

        /// <summary>
        /// Numbers 1..min(<paramref name="maxFace"/>, MaxNumberFace) for <paramref name="slot"/> of
        /// <paramref name="card"/>; only the slot's own number is disabled (other slots may hold the same number).
        /// </summary>
        public static List<Choice<int>> NumberChoices(int maxFace, IReadOnlyList<YachtPointEnum> card, int slot)
        {
            int top = Math.Min(maxFace, ShopTuning.MaxNumberFace);
            var result = new List<Choice<int>>(Math.Max(0, top));
            for (int n = 1; n <= top; n++)
                result.Add(new Choice<int>(n, PencilRules.CanWriteNumber(card, slot, n, maxFace)));
            return result;
        }

        /// <summary>True when some slot on the card can take some number.</summary>
        public static bool HasNumberChoice(int maxFace, IReadOnlyList<YachtPointEnum> card)
        {
            if (card == null)
                return false;
            int top = Math.Min(maxFace, ShopTuning.MaxNumberFace);
            for (int slot = 0; slot < card.Count; slot++)
            {
                for (int n = 1; n <= top; n++)
                {
                    if (PencilRules.CanWriteNumber(card, slot, n, maxFace))
                        return true;
                }
            }

            return false;
        }

        /// <summary>This visit's offers; the slot's own category is disabled.</summary>
        public static List<Choice<YachtPointEnum>> SpecialChoices(IReadOnlyList<YachtPointEnum> offers,
            YachtPointEnum current)
        {
            var result = new List<Choice<YachtPointEnum>>();
            if (offers == null)
                return result;
            foreach (YachtPointEnum offer in offers)
                result.Add(new Choice<YachtPointEnum>(offer, offer != current));
            return result;
        }

        /// <summary>
        /// The pencil has something it could do now; whether its next paid use is affordable is checked separately
        /// (<see cref="GameManager.IsShopActionSpent"/>).
        /// </summary>
        public static bool IsUsable(PencilKind kind, int maxFace, IReadOnlyList<YachtPointEnum> card,
            IReadOnlyList<YachtPointEnum> specialOffers, int dieCount)
        {
            switch (kind)
            {
                case PencilKind.Number:
                    return HasNumberChoice(maxFace, card);
                case PencilKind.Special:
                    // No strip yet: the pencil's use is the paid draw, possible whenever there is a slot to write into.
                    if (specialOffers == null || specialOffers.Count == 0)
                        return card != null && card.Count > 0;
                    return HasSpecialChoice(specialOffers, card);
                default:
                    return dieCount > 0;
            }
        }

        /// <summary>True when some offer differs from some slot on the card.</summary>
        public static bool HasSpecialChoice(IReadOnlyList<YachtPointEnum> offers, IReadOnlyList<YachtPointEnum> card)
        {
            if (offers == null || card == null)
                return false;
            foreach (YachtPointEnum slot in card)
            {
                foreach (YachtPointEnum offer in offers)
                {
                    if (offer != slot)
                        return true;
                }
            }

            return false;
        }

        /// <summary>Values 1..<paramref name="faceCount"/>; the face's current value is disabled.</summary>
        public static List<Choice<int>> FaceChoices(int faceCount, int currentValue)
        {
            var result = new List<Choice<int>>(Math.Max(0, faceCount));
            for (int v = 1; v <= faceCount; v++)
                result.Add(new Choice<int>(v, v != currentValue));
            return result;
        }

        /// <summary>Columns for a choice card of <paramref name="count"/> buttons, so long number lists stay short.</summary>
        public static int ChoiceColumns(int count) => count <= 4 ? 1 : count <= 9 ? 3 : count <= 16 ? 4 : 5;
    }
}
