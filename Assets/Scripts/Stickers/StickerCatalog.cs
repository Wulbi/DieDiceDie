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
            var list = new List<StickerId>(28);
            for (var c = YachtPointEnum.ONES; c <= YachtPointEnum.YACHT; c++)
            {
                list.Add(StickerId.Flat(c));
                list.Add(StickerId.Mult(c));
            }
            list.Add(StickerId.Common(StickerEffect.ShopFreeReprint));
            list.Add(StickerId.Common(StickerEffect.CreditGain));
            list.Add(StickerId.Common(StickerEffect.DiceReroll));
            list.Add(StickerId.Common(StickerEffect.AllFlat));
            return list.ToArray();
        }

        public static int NumberFace(YachtPointEnum c)
        {
            return c >= YachtPointEnum.ONES && c <= YachtPointEnum.SIXES ? (int)c + 1 : 0;
        }
    }
}
