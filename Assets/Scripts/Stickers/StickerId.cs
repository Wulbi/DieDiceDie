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

        /// <summary>What this sticker's effect does (<see cref="StickerRules"/>).</summary>
        public StickerEffectRule Rule => StickerRules.For(Effect);

        public bool IsCommon => !Rule.PerCategory;

        public string Key => Rule.Key(Category);

        public static StickerId Flat(YachtPointEnum c) => new StickerId(StickerEffect.CategoryFlat, c);
        public static StickerId Mult(YachtPointEnum c) => new StickerId(StickerEffect.CategoryMult, c);
        public static StickerId Common(StickerEffect e) => new StickerId(e, YachtPointEnum.NONE);

        /// <summary>The sticker of <paramref name="e"/>; the category only counts for per-category effects.</summary>
        public static StickerId Of(StickerEffect e, YachtPointEnum c) =>
            new StickerId(e, StickerRules.For(e).PerCategory ? c : YachtPointEnum.NONE);

        public bool Equals(StickerId other) => Effect == other.Effect && Category == other.Category;
        public override bool Equals(object obj) => obj is StickerId o && Equals(o);
        public override int GetHashCode() => ((int)Effect * 397) ^ (int)Category;
        public override string ToString() => Key;
    }
}
