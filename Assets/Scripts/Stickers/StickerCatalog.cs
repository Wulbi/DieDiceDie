using System.Collections.Generic;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    public static class StickerCatalog
    {
        static readonly StickerId[] AllStickers = Build();

        public static IReadOnlyList<StickerId> All => AllStickers;

        static StickerId[] Build()
        {
            var list = new List<StickerId>(29);
            for (var c = YachtPointEnum.ONES; c <= YachtPointEnum.YACHT; c++)
            {
                list.Add(StickerId.Flat(c));
                list.Add(StickerId.Mult(c));
            }
            list.Add(StickerId.Common(StickerEffect.ShopFreeReprint));
            list.Add(StickerId.Common(StickerEffect.CreditGain));
            list.Add(StickerId.Common(StickerEffect.DiceReroll));
            list.Add(StickerId.Common(StickerEffect.AllFlat));
            list.Add(StickerId.Common(StickerEffect.ShopDiscount));
            return list.ToArray();
        }

        /// <summary>
        /// Offer pool: the base 29 plus flat/mult stickers for 7..20 number categories that are reachable
        /// (a player die has at least that many faces) or already on the scorecard.
        /// With all-D6 dice and no 7+ category on the card this is exactly <see cref="All"/>.
        /// </summary>
        public static IReadOnlyList<StickerId> PoolFor(int maxFace, IReadOnlyList<YachtPointEnum> scorecard)
        {
            List<StickerId> pool = null;
            for (int face = 7; face <= YachtScoreRules.MaxNumberFace; face++)
            {
                var c = YachtScoreRules.NumberCategory(face);
                if (face > maxFace && !OnCard(scorecard, c)) continue;
                if (pool == null) pool = new List<StickerId>(AllStickers);
                pool.Add(StickerId.Flat(c));
                pool.Add(StickerId.Mult(c));
            }
            return pool != null ? pool : AllStickers;
        }

        static bool OnCard(IReadOnlyList<YachtPointEnum> scorecard, YachtPointEnum c)
        {
            if (scorecard == null) return false;
            for (int i = 0; i < scorecard.Count; i++)
                if (scorecard[i] == c) return true;
            return false;
        }

        public static int NumberFace(YachtPointEnum c)
        {
            return YachtScoreRules.TryGetNumberFace(c, out int face) ? face : 0;
        }
    }
}
