using System;
using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.Stickers
{
    public class StickerBoard : MonoBehaviour
    {
        readonly List<StickerId> _applied = new();
        readonly List<ICategoryScoreModifier> _modifiers = new();
        StickerTuning _tuning = new StickerTuning();

        public IReadOnlyList<StickerId> Applied => _applied;
        public IReadOnlyList<ICategoryScoreModifier> Modifiers => _modifiers;
        public event Action ModifiersChanged;

        public void Configure(StickerTuning tuning)
        {
            _tuning = tuning ?? new StickerTuning();
            Rebuild();
        }

        public int Count(StickerEffect effect)
        {
            int n = 0;
            foreach (StickerId id in _applied)
                if (id.Effect == effect)
                    n++;
            return n;
        }

        public void Apply(StickerId id)
        {
            _applied.Add(id);
            Rebuild();
        }

        public void Reset()
        {
            _applied.Clear();
            Rebuild();
        }

        void Rebuild()
        {
            _modifiers.Clear();
            _modifiers.AddRange(StickerModifiers.Build(_applied, _tuning));
            ModifiersChanged?.Invoke();
        }
    }
}
