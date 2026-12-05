using System.Globalization;

namespace DieDiceDie.Stickers
{
    public static class StickerText
    {
        public static string Describe(StickerId id, StickerTuning t)
        {
            var inv = CultureInfo.InvariantCulture;
            switch (id.Effect)
            {
                case StickerEffect.CategoryFlat:
                    return YachtScoreRules.GetDisplayName(id.Category) + " +" + t.categoryFlatBonus.ToString(inv);
                case StickerEffect.CategoryMult:
                    return YachtScoreRules.GetDisplayName(id.Category) + " ×" + t.MultiplierFor(id.Category).ToString("0.##", inv);
                case StickerEffect.ShopFreeReprint:
                    return "상점 무료 다시 뽑기 +" + t.freeReprintsPerVisit.ToString(inv);
                case StickerEffect.CreditGain:
                    return "크레딧 획득 +" + t.creditGainPercent.ToString(inv) + "%";
                case StickerEffect.DiceReroll:
                    return "주사위 리롤 +1";
                default:
                    return "모든 기록 +" + t.allFlatBonus.ToString(inv);
            }
        }
    }
}
