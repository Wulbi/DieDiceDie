using System.Collections.Generic;
using GameLogic.Enum;
using UnityEditor;
using UnityEngine;

namespace DieDiceDie.Stickers.Editor
{
    /// <summary>One-off: fills the block fields of every StickerDefinition from its legacy effect and category.</summary>
    public static class StickerBlockMigration
    {
        [MenuItem("DieDiceDie/Stickers/Migrate Legacy Effects To Blocks")]
        public static void MigrateAll()
        {
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(StickerDefinition)))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var definition = AssetDatabase.LoadAssetAtPath<StickerDefinition>(path);
                if (definition == null)
                    continue;
                if (!string.IsNullOrEmpty(definition.Key) && definition.Reward != null)
                    continue; // already migrated; skipping keeps reruns from churning reference ids
                Migrate(definition);
                EditorUtility.SetDirty(definition);
                count++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Migrated {count} sticker definitions to blocks.");
        }

        static void Migrate(StickerDefinition d)
        {
            YachtPointEnum c = d.NumberTemplate ? YachtPointEnum.NONE : d.Category;
            string key = d.NumberTemplate ? "{0}" : c.ToString();
            bool number = d.NumberTemplate || YachtScoreRules.TryGetNumberFace(c, out _);
            var none = new List<StickerCondition>();
            var category = new List<StickerCondition> { new CategoryIsCondition(c) };

            switch (d.Effect)
            {
                case StickerEffect.CategoryFlat:
                    d.EditorSetBlocks(key + ".flat", category, new SlotFlatReward(5), "sticker.category_flat");
                    break;
                case StickerEffect.CategoryMult:
                    d.EditorSetBlocks(key + ".mult", category,
                        number ? new SlotMultByFaceReward(3) : new SlotMultReward(1.5), "sticker.category_mult");
                    break;
                case StickerEffect.ShopFreeReprint:
                    d.EditorSetBlocks("common.free_reprint", none, new ExtraFreeReprintsReward(1), "sticker.shop_free_reprint");
                    break;
                case StickerEffect.CreditGain:
                    d.EditorSetBlocks("common.credit_gain", none, new CreditGainReward(25), "sticker.credit_gain");
                    break;
                case StickerEffect.DiceReroll:
                    d.EditorSetBlocks("common.dice_reroll", none, new ExtraRerollsReward(1), "sticker.dice_reroll");
                    break;
                case StickerEffect.AllFlat:
                    d.EditorSetBlocks("common.all_flat", none, new SlotFlatReward(2), "sticker.all_flat");
                    break;
                case StickerEffect.ShopDiscount:
                    d.EditorSetBlocks("common.shop_discount", none, new ShopDiscountReward(), "sticker.shop_discount");
                    break;
            }
        }
    }
}
