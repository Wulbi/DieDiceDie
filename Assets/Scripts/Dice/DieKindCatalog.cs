using System;
using UnityEngine;

namespace DieDiceDie.Dice
{
    /// <summary>Rollable die prefab for each <see cref="DieKind"/> (Resources/DieKindCatalog).</summary>
    [CreateAssetMenu(fileName = "DieKindCatalog", menuName = "DieDiceDie/Die Kind Catalog")]
    public class DieKindCatalog : ScriptableObject
    {
        const string ResourcePath = "DieKindCatalog";

        [Serializable]
        struct Entry
        {
            public DieKind kind;
            public Die prefab;
        }

        [SerializeField] Entry[] entries = Array.Empty<Entry>();

        public static DieKindCatalog Load() => Resources.Load<DieKindCatalog>(ResourcePath);

        public Die GetPrefab(DieKind kind)
        {
            foreach (Entry entry in entries)
            {
                if (entry.kind == kind)
                    return entry.prefab;
            }

            return null;
        }
    }
}
