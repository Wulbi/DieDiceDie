using System;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    public enum StickerEffect { CategoryFlat, CategoryMult, ShopFreeReprint, CreditGain, DiceReroll, AllFlat, ShopDiscount }

    public readonly struct StickerId : IEquatable<StickerId>
    {
        public StickerEffect Effect { get; }
        public YachtPointEnum Category { get; }

        StickerId(StickerEffect effect, YachtPointEnum category)
        {
            Effect = effect;
            Category = category;
        }

        public bool IsCommon => Effect != StickerEffect.CategoryFlat && Effect != StickerEffect.CategoryMult;

        public string Key
        {
            get
            {
                switch (Effect)
                {
                    case StickerEffect.CategoryFlat: return Category + ".flat";
                    case StickerEffect.CategoryMult: return Category + ".mult";
                    case StickerEffect.ShopFreeReprint: return "common.free_reprint";
                    case StickerEffect.CreditGain: return "common.credit_gain";
                    case StickerEffect.DiceReroll: return "common.dice_reroll";
                    case StickerEffect.ShopDiscount: return "common.shop_discount";
                    default: return "common.all_flat";
                }
            }
        }

        public static StickerId Flat(YachtPointEnum c) => new StickerId(StickerEffect.CategoryFlat, c);
        public static StickerId Mult(YachtPointEnum c) => new StickerId(StickerEffect.CategoryMult, c);
        public static StickerId Common(StickerEffect e) => new StickerId(e, YachtPointEnum.NONE);

        public bool Equals(StickerId other) => Effect == other.Effect && Category == other.Category;
        public override bool Equals(object obj) => obj is StickerId o && Equals(o);
        public override int GetHashCode() => ((int)Effect * 397) ^ (int)Category;
        public override string ToString() => Key;
    }
}
