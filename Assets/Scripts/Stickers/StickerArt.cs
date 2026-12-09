using System.Collections.Generic;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Stickers
{
    /// <summary>
    /// Shared artwork for the shop, printer and scorecard. Basic flat/mult stickers use distinct designs;
    /// extended number categories share neutral symbols while their captions carry the exact number.
    /// </summary>
    public static class StickerArt
    {
        public const string ResourceRoot = "UI/Art/StickersClean/";

        static readonly string[] FlatDesigns =
        {
            "01-infernal-eye", "02-crossed-pencils", "03-trident", "04-black-clover",
            "05-fallen-star", "06-loaded-six", "07-gamblers-hand", "08-four-of-a-kind",
            "09-full-house", "10-small-straight", "11-large-straight", "12-devils-yacht"
        };

        static readonly string[] MultDesigns =
        {
            "17-black-cat-dealer", "18-stake-raven", "19-last-hourglass", "20-forbidden-key",
            "21-broken-bond", "22-comeback-horseshoe", "23-last-bet-chip", "24-soul-contract",
            "25-grinning-skull", "26-tempting-serpent", "27-last-candle", "28-thorn-rose"
        };

        static readonly Dictionary<string, Sprite> Sprites = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => Sprites.Clear();

        /// <summary>Resources owns these sprites; consumers must not destroy them.</summary>
        public static Sprite SpriteFor(StickerId id)
        {
            string design = DesignFor(id);
            if (design == null)
                return null;
            if (!Sprites.TryGetValue(design, out Sprite sprite))
            {
                sprite = Resources.Load<Sprite>(ResourceRoot + design);
                Sprites[design] = sprite;
            }
            return sprite;
        }

        public static Texture2D TextureFor(StickerId id) => SpriteFor(id)?.texture;

        /// <summary>Normalized texture coordinates shared by every RawImage consumer.</summary>
        public static Rect Uv(StickerId id)
        {
            Sprite sprite = SpriteFor(id);
            if (sprite == null)
                return new Rect(0f, 0f, 1f, 1f);
            Rect rect = sprite.textureRect;
            return new Rect(rect.x / sprite.texture.width, rect.y / sprite.texture.height,
                rect.width / sprite.texture.width, rect.height / sprite.texture.height);
        }

        static string DesignFor(StickerId id)
        {
            if (!id.IsCommon)
            {
                int index = (int)id.Category - (int)YachtPointEnum.ONES;
                if (index >= 0 && index < FlatDesigns.Length)
                    return id.Effect == StickerEffect.CategoryFlat ? FlatDesigns[index] : MultDesigns[index];

                if (YachtScoreRules.TryGetNumberFace(id.Category, out int face) && face >= 7)
                    return id.Effect == StickerEffect.CategoryFlat ? "24-soul-contract" : "23-last-bet-chip";
                return null;
            }

            return id.Effect switch
            {
                StickerEffect.ShopFreeReprint => "13-reprint-ticket",
                StickerEffect.CreditGain => "14-credit-purse",
                StickerEffect.DiceReroll => "15-reroll-oath",
                StickerEffect.AllFlat => "16-devils-seal",
                // No clean art of its own yet (29 stickers, 28 sprites): the purse fits a price cut best.
                StickerEffect.ShopDiscount => "14-credit-purse",
                _ => null
            };
        }

        /// <summary>
        /// The category stickers among <paramref name="applied"/> that belong to the <paramref name="category"/> row,
        /// in the order they were applied. Common stickers belong to no row.
        /// </summary>
        public static List<StickerId> RowIcons(YachtPointEnum category, IReadOnlyList<StickerId> applied)
        {
            var icons = new List<StickerId>();
            if (applied == null)
                return icons;

            foreach (StickerId id in applied)
            {
                if (!id.IsCommon && id.Category == category)
                    icons.Add(id);
            }

            return icons;
        }
    }
}
