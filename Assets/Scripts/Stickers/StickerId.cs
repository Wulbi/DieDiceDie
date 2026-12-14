using System;
using GameLogic.Enum;

namespace DieDiceDie.Stickers
{
    /// <summary>
    /// A sticker's log key ("ONES.flat", "common.credit_gain"). What it does lives in <see cref="StickerDatabase"/>.
    /// </summary>
    public readonly struct StickerId : IEquatable<StickerId>
    {
        StickerId(string key) => Key = key;

        public string Key { get; }

        public static StickerId FromKey(string key) => new StickerId(key);
        public static StickerId Flat(YachtPointEnum c) => new StickerId(c + ".flat");
        public static StickerId Mult(YachtPointEnum c) => new StickerId(c + ".mult");

        /// <summary>The sticker's spec from the project database; null when the key is unknown.</summary>
        public StickerSpec Spec => StickerDatabase.Load()?.Find(this);

        /// <summary>The row the sticker belongs to; NONE for common stickers and unknown keys.</summary>
        public YachtPointEnum Category => Spec?.Category ?? YachtPointEnum.NONE;

        public bool IsCommon => Category == YachtPointEnum.NONE;

        public bool Equals(StickerId other) => string.Equals(Key, other.Key, StringComparison.Ordinal);
        public override bool Equals(object obj) => obj is StickerId o && Equals(o);
        public override int GetHashCode() => Key == null ? 0 : StringComparer.Ordinal.GetHashCode(Key);
        public override string ToString() => Key ?? string.Empty;
    }
}
