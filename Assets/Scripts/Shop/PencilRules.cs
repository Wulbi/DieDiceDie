using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;

namespace DieDiceDie.Shop
{
    /// <summary>Validation shared by the number, special and face pencils.</summary>
    public static class PencilRules
    {
        /// <summary>A number category can be written for 1..min(maxFace, MaxNumberFace).</summary>
        public static bool IsValidNumber(int n, int maxFace) =>
            n >= 1 && n <= System.Math.Min(maxFace, YachtScoreRules.MaxNumberFace);

        /// <summary>
        /// The number pencil may write <paramref name="n"/> into <paramref name="slot"/> of <paramref name="card"/>
        /// unless that slot already holds it. Other slots may hold the same number (like the special pencil, it can
        /// make duplicates; each slot records and scores on its own).
        /// </summary>
        public static bool CanWriteNumber(IReadOnlyList<YachtPointEnum> card, int slot, int n, int maxFace)
        {
            if (card == null || slot < 0 || slot >= card.Count || !IsValidNumber(n, maxFace))
                return false;
            YachtPointEnum category = YachtScoreRules.NumberCategory(n);
            return category != YachtPointEnum.NONE && card[slot] != category;
        }

        /// <summary>True when some slot on the card can take some number.</summary>
        public static bool HasNumberChoice(int maxFace, IReadOnlyList<YachtPointEnum> card)
        {
            if (card == null)
                return false;
            int top = System.Math.Min(maxFace, YachtScoreRules.MaxNumberFace);
            for (int slot = 0; slot < card.Count; slot++)
            {
                for (int n = 1; n <= top; n++)
                {
                    if (CanWriteNumber(card, slot, n, maxFace))
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The pencil has something it could do now; whether its next paid use is affordable is checked separately
        /// (<see cref="GameManager.IsShopActionSpent"/>). A special pencil with no strip yet is usable whenever the card
        /// has a slot, because its use is the paid draw (spec 5.4.2).
        /// </summary>
        public static bool IsUsable(ShopAction pencil, int maxFace, IReadOnlyList<YachtPointEnum> card,
            IReadOnlyList<YachtPointEnum> specialOffers, int dieCount)
        {
            switch (pencil)
            {
                case ShopAction.NumberPencil:
                    return HasNumberChoice(maxFace, card);
                case ShopAction.SpecialPencil:
                    if (specialOffers == null || specialOffers.Count == 0)
                        return card != null && card.Count > 0;
                    return HasSpecialChoice(specialOffers, card);
                case ShopAction.FacePencil:
                    return dieCount > 0;
                default:
                    return false;
            }
        }

        /// <summary>True when some special-pencil offer differs from some slot on the card.</summary>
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

        public static bool IsValidFaceValue(int value, int faceCount) => value >= 1 && value <= faceCount;

        /// <summary>The special-pencil pool: every weighted category except number slots (those belong to the number pencil).</summary>
        public static CategoryOfferWeight[] SpecialWeights(IReadOnlyList<CategoryOfferWeight> all)
        {
            var result = new List<CategoryOfferWeight>();
            if (all == null)
                return result.ToArray();
            foreach (CategoryOfferWeight w in all)
            {
                if (!YachtScoreRules.IsNumberCategory(w.category))
                    result.Add(w);
            }

            return result.ToArray();
        }
    }
}
