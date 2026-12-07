namespace DieDiceDie.Shop
{
    /// <summary>Shop machine numbers in one place. Sticker numbers stay in StickerTuning.</summary>
    public static class ShopTuning
    {
        public const int MaxPlayerDice = 7;
        public const int MinPlayerDice = 1;
        public const int GachaOfferCount = 3;
        public const int MaxNumberFace = YachtScoreRules.MaxNumberFace;

        /// <summary>Gacha die faces, parallel to <see cref="GachaWeights"/> (D4 D6 D8 D10 D12 D20).</summary>
        public static readonly int[] GachaFaceCounts = { 4, 6, 8, 10, 12, 20 };
        public static readonly int[] GachaWeights = { 2, 5, 4, 3, 2, 1 };

        /// <summary>Credit placeholder: every machine is free for now.</summary>
        public static int Cost(ShopAction a) => 0;
    }
}
