using System;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie
{
    [Serializable]
    public struct YachtPointPanelEntry
    {
        public GameObject panelPrefab;
    }

    [CreateAssetMenu(
        fileName = "YachtPointPanelCatalog",
        menuName = "DieDiceDie/UI/Yacht Point Panel Catalog")]
    public class YachtPointPanelCatalog : ScriptableObject
    {
        [SerializeField] YachtPointEnumToPanel enumToPanel = new();

        public GameObject GetPanelPrefab(YachtPointEnum pointType)
        {
            return TryGetPanelPrefab(pointType, out GameObject prefab) ? prefab : null;
        }

        public bool TryGetPanelPrefab(YachtPointEnum pointType, out GameObject prefab)
        {
            prefab = null;

            if (enumToPanel == null)
                return false;

            if (!enumToPanel.TryGetValue(pointType, out YachtPointPanelEntry entry))
                return false;

            prefab = entry.panelPrefab;
            return prefab != null;
        }

        [Serializable]
        public class YachtPointEnumToPanel : SerializableDictionary<YachtPointEnum, YachtPointPanelEntry>
        {
        }
    }
}
