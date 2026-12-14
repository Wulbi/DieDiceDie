using System;
using System.Collections.Generic;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Stickers
{
    /// <summary>
    /// Every <see cref="StickerDefinition"/> (Resources/Stickers/StickerDatabase).
    /// Game logic and simulations hold <see cref="StickerId"/> keys; this resolves them to <see cref="StickerSpec"/>s.
    /// </summary>
    [CreateAssetMenu(fileName = "StickerDatabase", menuName = "DieDiceDie/Sticker Database")]
    public sealed class StickerDatabase : ScriptableObject
    {
        public const string ResourcePath = "Stickers/StickerDatabase";

        [SerializeField] StickerDefinition[] definitions = Array.Empty<StickerDefinition>();

        // Built on first use and dropped whenever the definitions change (OnValidate, EditorSet).
        Dictionary<string, StickerSpec> _exact;
        Dictionary<string, StickerDefinition> _templates; // by key suffix, e.g. ".flat"
        Dictionary<string, StickerSpec> _expanded;        // template expansions, by sticker key
        List<StickerSpec> _catalog;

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

        /// <summary>Every non-template sticker, in the order of the definitions array.</summary>
        public IReadOnlyList<StickerSpec> Catalog
        {
            get
            {
                EnsureIndex();
                return _catalog;
            }
        }

        /// <summary>
        /// The sticker's own spec, else the number template's spec for categories 7..20 (keys NUMn.flat/mult),
        /// else null.
        /// </summary>
        public StickerSpec Find(StickerId id)
        {
            string key = id.Key;
            if (string.IsNullOrEmpty(key))
                return null;
            EnsureIndex();
            if (_exact.TryGetValue(key, out StickerSpec spec) || _expanded.TryGetValue(key, out spec))
                return spec;

            int dot = key.IndexOf('.');
            if (dot <= 0 || !Enum.TryParse(key.Substring(0, dot), out YachtPointEnum category)
                || category.ToString() != key.Substring(0, dot)
                || !YachtScoreRules.TryGetNumberFace(category, out int face) || face < 7
                || !_templates.TryGetValue(key.Substring(dot), out StickerDefinition template))
                return null;

            spec = template.ToSpec(category);
            _expanded[key] = spec;
            return spec;
        }

        void EnsureIndex()
        {
            if (_exact != null)
                return;
            _exact = new Dictionary<string, StickerSpec>(StringComparer.Ordinal);
            _templates = new Dictionary<string, StickerDefinition>(StringComparer.Ordinal);
            _expanded = new Dictionary<string, StickerSpec>(StringComparer.Ordinal);
            _catalog = new List<StickerSpec>();
            foreach (StickerDefinition definition in definitions)
            {
                if (definition == null || string.IsNullOrEmpty(definition.Key))
                    continue;
                if (definition.NumberTemplate)
                {
                    const string placeholder = "{0}";
                    if (definition.Key.StartsWith(placeholder, StringComparison.Ordinal))
                        _templates.TryAdd(definition.Key.Substring(placeholder.Length), definition);
                }
                else
                {
                    StickerSpec spec = definition.ToSpec();
                    if (_exact.TryAdd(spec.Key, spec))
                        _catalog.Add(spec);
                }
            }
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
