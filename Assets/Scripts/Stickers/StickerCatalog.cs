using System.Collections.Generic;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    public static class StickerCatalog
    {
        // Rebuilt whenever the database publishes a new index (its Catalog list is replaced with it),
        // so a database edit or swap is seen without a domain reload.
        static StickerId[] _all;
        static IReadOnlyList<StickerSpec> _allSource;

        /// <summary>The base catalog: the database's non-template stickers in array order.</summary>
        public static IReadOnlyList<StickerId> All => AllStickers;

        static StickerId[] AllStickers
        {
            get
            {
                StickerDatabase database = StickerDatabase.Load();
                if (database == null)
                    return System.Array.Empty<StickerId>();
                IReadOnlyList<StickerSpec> catalog = database.Catalog;
                StickerId[] cached = _all;
                if (cached != null && ReferenceEquals(_allSource, catalog))
                    return cached;
                var list = new List<StickerId>(catalog.Count);
                foreach (StickerSpec spec in catalog)
                    list.Add(StickerId.FromKey(spec.Key));
                _all = list.ToArray();
                _allSource = catalog;
                return _all;
            }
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
