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

        public StickerEffect Effect => effect;
        public YachtPointEnum Category => category;
        public bool NumberTemplate => numberTemplate;
        public Sprite Sprite => sprite;
        public string NameKey => nameKey;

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
#endif
    }
}
