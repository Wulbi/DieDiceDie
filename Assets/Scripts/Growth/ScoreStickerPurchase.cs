using DieDiceDie.Stickers;

namespace DieDiceDie.Growth
{
    /// <summary>Buying the score perk prints one AllFlat sticker on the board.</summary>
    public static class ScoreStickerPurchase
    {
        public static bool TryBuy(RunGrowthState growth, StickerBoard board)
        {
            if (growth == null || board == null || !growth.TryBuyScorePerk())
                return false;

            board.Apply(StickerId.Common(StickerEffect.AllFlat));
            return true;
        }
    }
}
