using System;
using System.Collections.Generic;
using DieDiceDie.Dice;
using UnityEngine;

namespace DieDiceDie.UI
{
    /// <summary>
    /// The "내 주사위" row of the dice gacha window: a felt tray of slots. With an offer chosen, clicking an empty
    /// slot adds it and clicking an owned die swaps that die for it.
    /// </summary>
    public sealed class DiceBagView : MonoBehaviour
    {
        [SerializeField] DiceBagSlotView slotPrefab;

        readonly List<DiceBagSlotView> _views = new List<DiceBagSlotView>();
        DiceBagSlot[] _slots = Array.Empty<DiceBagSlot>();

        /// <summary>−1 for an empty slot (add the chosen die), otherwise the index of the owned die to swap out.</summary>
        public event Action<int> SlotClicked;

        public int SlotCount => _views.Count;
        public DiceBagSlotView Slot(int index) => _views[index];

        /// <summary><paramref name="chosen"/> is the offer picked above, null when none is.</summary>
        public void Show(DiceBagSlot[] slots, DieKind? chosen)
        {
            _slots = slots ?? Array.Empty<DiceBagSlot>();
            while (_views.Count < _slots.Length)
            {
                int index = _views.Count;
                DiceBagSlotView view = Instantiate(slotPrefab, transform);
                view.name = "Slot " + index;
                view.Clicked += () => OnClicked(index);
                _views.Add(view);
            }
            while (_views.Count > _slots.Length)
            {
                DiceBagSlotView extra = _views[_views.Count - 1];
                _views.RemoveAt(_views.Count - 1);
                if (Application.isPlaying)
                    Destroy(extra.gameObject);
                else
                    DestroyImmediate(extra.gameObject);
            }

            string swap = chosen.HasValue ? DiceBag.SwapLabel(chosen.Value) : null;
            for (int i = 0; i < _slots.Length; i++)
                _views[i].Show(_slots[i], swap);
        }

        void OnClicked(int index)
        {
            if (index >= _slots.Length || !_slots[index].CanAct)
                return;
            SlotClicked?.Invoke(_slots[index].Kind == DiceBagSlotKind.Empty ? -1 : index);
        }
    }
}
