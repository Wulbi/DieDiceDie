using System;
using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Charms
{
    [Serializable]
    public struct CategoryBonusCharmDefinition
    {
        public YachtPointEnum category;
        public int flatBonus;
        public int order;
    }

    public class CategoryCharmManager : MonoBehaviour
    {
        [SerializeField] CategoryBonusCharmDefinition[] categoryBonuses = Array.Empty<CategoryBonusCharmDefinition>();

        readonly List<ICategoryScoreModifier> _modifiers = new();

        public IReadOnlyList<ICategoryScoreModifier> Modifiers => _modifiers;
        public event Action ModifiersChanged;

        void Awake()
        {
            RebuildModifiers();
        }

        public void RebuildModifiers()
        {
            _modifiers.Clear();

            if (categoryBonuses == null)
            {
                ModifiersChanged?.Invoke();
                return;
            }

            foreach (CategoryBonusCharmDefinition definition in categoryBonuses)
            {
                if (definition.flatBonus == 0)
                    continue;

                _modifiers.Add(new FlatCategoryBonusModifier(
                    definition.category,
                    definition.flatBonus,
                    definition.order));
            }

            ModifiersChanged?.Invoke();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (!Application.isPlaying)
                return;

            RebuildModifiers();
        }
#endif
    }
}
