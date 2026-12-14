using System.Collections.Generic;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Stickers
{
    /// <summary>
    /// Presentation data for one sticker: artwork and the localization key of its name.
    /// Text lives in Strings.xlsx; this asset only stores the key. Effect numbers stay in <see cref="StickerTuning"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "StickerDefinition", menuName = "DieDiceDie/Sticker Definition")]
    public sealed class StickerDefinition : ScriptableObject
    {
        [SerializeField] StickerEffect effect;

        [Tooltip("Row the sticker belongs to. NONE for common stickers and number templates.")]
        [SerializeField] YachtPointEnum category = YachtPointEnum.NONE;

        [Tooltip("Stands in for every number category 7..20 that has no definition of its own. The name may use {0} for the category.")]
        [SerializeField] bool numberTemplate;

        [SerializeField] Sprite sprite;

        [Tooltip("Key in Strings.xlsx, e.g. sticker.name.infernal_eye.")]
        [SerializeField] string nameKey;

        [Tooltip("Log key. Number templates use {0} for the category, e.g. {0}.flat.")]
        [SerializeField] string key;

        [SerializeReference, StickerBlockPicker] List<StickerCondition> conditions = new List<StickerCondition>();

        [SerializeReference, StickerBlockPicker] StickerReward reward;

        [Tooltip("Key in Strings.xlsx of the description text, e.g. sticker.category_flat.")]
        [SerializeField] string descriptionKey;

        public string Key => key;
        public IReadOnlyList<StickerCondition> Conditions => conditions;
        public StickerReward Reward => reward;
        public string DescriptionKey => descriptionKey;

        public StickerEffect Effect => effect;
        public YachtPointEnum Category => category;
        public bool NumberTemplate => numberTemplate;
        public Sprite Sprite => sprite;
        public string NameKey => nameKey;

        /// <summary>The runtime spec of a non-template definition. Unassigned condition slots are dropped.</summary>
        public StickerSpec ToSpec() => BuildSpec(key, conditions);

        /// <summary>The runtime spec of a number template for <paramref name="templateCategory"/>.</summary>
        public StickerSpec ToSpec(YachtPointEnum templateCategory)
        {
            var copy = new List<StickerCondition>();
            if (conditions != null)
            {
                foreach (StickerCondition c in conditions)
                {
                    if (c == null)
                        continue;
                    copy.Add(c is CategoryIsCondition && c.Category == YachtPointEnum.NONE
                        ? new CategoryIsCondition(templateCategory)
                        : c);
                }
            }

            return BuildSpec(string.Format(key ?? string.Empty, templateCategory), copy);
        }

        StickerSpec BuildSpec(string specKey, List<StickerCondition> source)
        {
            var kept = new List<StickerCondition>();
            if (source != null)
                foreach (StickerCondition c in source)
                    if (c != null)
                        kept.Add(c);
            return new StickerSpec(specKey, kept, reward, nameKey, descriptionKey, sprite);
        }

#if UNITY_EDITOR
        /// <summary>Editor-only setter for tools and tests.</summary>
        public void EditorSet(StickerEffect newEffect, YachtPointEnum newCategory, bool isNumberTemplate,
            Sprite newSprite, string newNameKey)
        {
            effect = newEffect;
            category = newCategory;
            numberTemplate = isNumberTemplate;
            sprite = newSprite;
            nameKey = newNameKey;
        }

        /// <summary>Editor-only setter for the block fields (migration, tests).</summary>
        public void EditorSetBlocks(string newKey, List<StickerCondition> newConditions, StickerReward newReward,
            string newDescriptionKey)
        {
            key = newKey;
            conditions = newConditions;
            reward = newReward;
            descriptionKey = newDescriptionKey;
        }
#endif
    }
}
