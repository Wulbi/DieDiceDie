using System.Collections.Generic;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Stickers
{
    /// <summary>
    /// Shared artwork for the shop, printer and scorecard, read from <see cref="StickerDatabase"/>.
    /// Extended number categories share the number templates' symbols while their captions carry the exact number.
    /// </summary>
    public static class StickerArt
    {
        /// <summary>Resources owns these sprites; consumers must not destroy them.</summary>
        public static Sprite SpriteFor(StickerId id)
        {
            StickerDatabase database = StickerDatabase.Load();
            return database != null ? database.Find(id)?.Sprite : null;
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
