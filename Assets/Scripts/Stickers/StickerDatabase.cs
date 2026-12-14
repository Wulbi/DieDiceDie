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

        /// <summary>
        /// Everything resolved from the definitions, built whole and published with one assignment, so a thread
        /// that sees it never sees it half filled. Nothing writes to it afterwards: simulation threads only read.
        /// </summary>
        sealed class Index
        {
            public readonly Dictionary<string, StickerSpec> Specs = new Dictionary<string, StickerSpec>(StringComparer.Ordinal);
            public readonly List<StickerSpec> Catalog = new List<StickerSpec>();
        }

        volatile Index _index;
        readonly object _indexLock = new object();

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
        public IReadOnlyList<StickerSpec> Catalog => GetIndex().Catalog;

        /// <summary>
        /// The sticker's own spec, else the number template's spec for categories 7..20 (keys NUMn.flat/mult),
        /// else null. Safe to call from several threads once the project database is loaded (see <see cref="Warm"/>).
        /// </summary>
        public StickerSpec Find(StickerId id)
        {
            string key = id.Key;
            if (string.IsNullOrEmpty(key))
                return null;
            return GetIndex().Specs.TryGetValue(key, out StickerSpec spec) ? spec : null;
        }

        /// <summary>
        /// Builds the index now. Call on the main thread before running simulations on worker threads
        /// (Resources.Load must not run there).
        /// </summary>
        public void Warm() => GetIndex();

        Index GetIndex()
        {
            Index index = _index;
            if (index != null)
                return index;
            lock (_indexLock)
            {
                if (_index == null)
                    _index = BuildIndex();
                return _index;
            }
        }

        Index BuildIndex()
        {
            var index = new Index();
            var templates = new List<StickerDefinition>();
            foreach (StickerDefinition definition in definitions)
            {
                if (definition == null || string.IsNullOrEmpty(definition.Key))
                    continue;
                if (definition.NumberTemplate)
                {
                    templates.Add(definition);
                    continue;
                }

                StickerSpec spec = definition.ToSpec();
                if (index.Specs.TryAdd(spec.Key, spec))
                    index.Catalog.Add(spec);
            }

            // A template stands in for every number category 7..20 that has no definition of its own.
            foreach (StickerDefinition template in templates)
            {
                for (int face = 7; face <= YachtScoreRules.MaxNumberFace; face++)
                {
                    StickerSpec spec = template.ToSpec(YachtScoreRules.NumberCategory(face));
                    index.Specs.TryAdd(spec.Key, spec);
                }
            }

            return index;
        }

        void OnValidate() => _index = null;

#if UNITY_EDITOR
        /// <summary>Editor-only setter for tools and tests.</summary>
        public void EditorSet(StickerDefinition[] newDefinitions)
        {
            definitions = newDefinitions ?? Array.Empty<StickerDefinition>();
            _index = null;
        }
#endif
    }
}
