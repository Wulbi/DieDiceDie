using System.Collections.Generic;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Stickers
{
    /// <summary>
    /// The sticker pictures: one quarter of the sticker atlas per kind of effect (the same picture for every
    /// category), shared by the 2D sticker panel, the label printer on the shop table and the score card's icons.
    /// </summary>
    public static class StickerArt
    {
        public const string AtlasPath = "UI/Art/stickers";

        // Quarters of the sticker atlas. The lower motifs have their clean dividing gap slightly left of center.
        static readonly Rect LuckyStar = new(0f, 0.5f, 0.5f, 0.5f);
        static readonly Rect Rainbow = new(0.5f, 0.5f, 0.5f, 0.5f);
        static readonly Rect FourLeafClover = new(0f, 0f, 0.475f, 0.5f);
        static readonly Rect LittleDevil = new(0.475f, 0f, 0.525f, 0.5f);

        static Texture2D _atlas;

        /// <summary>The atlas (loaded once from Resources).</summary>
        public static Texture2D Atlas => _atlas != null ? _atlas : _atlas = Resources.Load<Texture2D>(AtlasPath);

        /// <summary>The part of the atlas (0..1) that pictures <paramref name="id"/>.</summary>
        public static Rect Uv(StickerId id)
        {
            switch (id.Effect)
            {
                case StickerEffect.CategoryFlat: return LuckyStar;
                case StickerEffect.CategoryMult: return Rainbow;
                case StickerEffect.AllFlat: return LittleDevil;
                default: return FourLeafClover;
            }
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
