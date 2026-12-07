using System;
using System.Collections.Generic;
using DieDiceDie.Dice;

namespace DieDiceDie.Shop
{
    /// <summary>Shop machine numbers in one place. Sticker numbers stay in StickerTuning.</summary>
    public static class ShopTuning
    {
        public const int MaxPlayerDice = 7;
        public const int MinPlayerDice = 1;
        public const int GachaOfferCount = 3;
        public const int MaxNumberFace = YachtScoreRules.MaxNumberFace;

        /// <summary>Gacha draw weight for each die kind (D6 most common, D4 and D20 rare).</summary>
        public static readonly IReadOnlyList<(DieKind Kind, int Weight)> GachaWeights = Array.AsReadOnly(new[]
        {
            (DieKind.D4, 2),
            (DieKind.D6, 5),
            (DieKind.D8, 4),
            (DieKind.D10, 3),
            (DieKind.D12, 2),
            (DieKind.D20, 1),
        });

        /// <summary>Credit placeholder: every machine is free for now.</summary>
        public static int Cost(ShopAction a) => 0;
    }
}
