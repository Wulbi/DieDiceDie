using System;
using System.Collections.Generic;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Stickers
{
    /// <summary>
    /// Every <see cref="StickerDefinition"/> (Resources/Stickers/StickerDatabase).
    /// Game logic and simulations keep using <see cref="StickerId"/>; only presentation looks here.
    /// </summary>
    [CreateAssetMenu(fileName = "StickerDatabase", menuName = "DieDiceDie/Sticker Database")]
    public sealed class StickerDatabase : ScriptableObject
    {
        public const string ResourcePath = "Stickers/StickerDatabase";

        [SerializeField] StickerDefinition[] definitions = Array.Empty<StickerDefinition>();

        Dictionary<StickerId, StickerDefinition> _exact;
        Dictionary<StickerEffect, StickerDefinition> _templates;

        static StickerDatabase _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => _loaded = null;

        public IReadOnlyList<StickerDefinition> Definitions => definitions;

        /// <summary>The project database. Resources owns it; consumers must not destroy it.</summary>
        public static StickerDatabase Load()
        {
            if (_loaded == null)
                _loaded = Resources.Load<StickerDatabase>(ResourcePath);
            return _loaded;
        }

        /// <summary>
        /// The sticker's own definition, else the number template for categories 7..20, else null.
        /// </summary>
        public StickerDefinition Find(StickerId id)
        {
            EnsureIndex();
            if (_exact.TryGetValue(id, out StickerDefinition definition))
                return definition;
            if (!id.IsCommon && YachtScoreRules.TryGetNumberFace(id.Category, out int face) && face >= 7
                && _templates.TryGetValue(id.Effect, out definition))
                return definition;
            return null;
        }

        void EnsureIndex()
        {
            if (_exact != null)
                return;
            _exact = new Dictionary<StickerId, StickerDefinition>();
            _templates = new Dictionary<StickerEffect, StickerDefinition>();
            foreach (StickerDefinition definition in definitions)
            {
                if (definition == null)
                    continue;
                if (definition.NumberTemplate)
                    _templates.TryAdd(definition.Effect, definition);
                else
                    _exact.TryAdd(IdOf(definition), definition);
            }
        }

        /// <summary>The id a non-template definition stands for.</summary>
        public static StickerId IdOf(StickerDefinition definition)
        {
            return definition.Effect switch
            {
                StickerEffect.CategoryFlat => StickerId.Flat(definition.Category),
                StickerEffect.CategoryMult => StickerId.Mult(definition.Category),
                _ => StickerId.Common(definition.Effect)
            };
        }

        void OnValidate() => _exact = null;

#if UNITY_EDITOR
        /// <summary>Editor-only setter for tools and tests.</summary>
        public void EditorSet(StickerDefinition[] newDefinitions)
        {
            definitions = newDefinitions ?? Array.Empty<StickerDefinition>();
            _exact = null;
        }
#endif
    }
}
