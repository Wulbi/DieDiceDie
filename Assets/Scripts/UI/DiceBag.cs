using System.Collections.Generic;
using DieDiceDie.Dice;

namespace DieDiceDie.UI
{
    public enum DiceBagSlotKind { Owned, Empty }

    /// <summary>One slot of the "내 주사위" row in the dice gacha window.</summary>
    public readonly struct DiceBagSlot
    {
        public readonly DiceBagSlotKind Kind;
        /// <summary>The die in an owned slot; meaningless for an empty one.</summary>
        public readonly DieKind Die;
        /// <summary>Clicking does something: an empty slot adds the chosen offer, an owned slot swaps it in.</summary>
        public readonly bool CanAct;

        public DiceBagSlot(DiceBagSlotKind kind, DieKind die, bool canAct)
        {
            Kind = kind;
            Die = die;
            CanAct = canAct;
        }

        public DiceBagSlot WithCanAct(bool canAct) => new DiceBagSlot(Kind, Die, canAct);
    }

    public static class DiceBag
    {
        /// <summary>
        /// The row as <paramref name="capacity"/> slots: the owned dice first, then empty slots. Nothing can be
        /// clicked until an offer is chosen.
        /// </summary>
        public static DiceBagSlot[] Slots(IReadOnlyList<DieKind> owned, int capacity, bool offerSelected)
        {
            var slots = new DiceBagSlot[capacity < 0 ? 0 : capacity];
            int count = owned?.Count ?? 0;
            for (int i = 0; i < slots.Length; i++)
                slots[i] = i < count
                    ? new DiceBagSlot(DiceBagSlotKind.Owned, owned[i], offerSelected)
                    : new DiceBagSlot(DiceBagSlotKind.Empty, default, offerSelected);
            return slots;
        }

        /// <summary>"D10과 교체" / "D4와 교체" / "Swap for D10": what clicking an owned slot does with the chosen die.</summary>
        public static string SwapLabel(DieKind chosen)
            => Localization.Get(EndsInConsonant((int)chosen) ? "ui.shop.bag.swap" : "ui.shop.bag.swap_vowel", "D" + (int)chosen);

        // How the number is read in Korean decides 과/와: 영·일·삼·육·칠·팔 and 십 end in a consonant, 이·사·오·구 do not.
        static bool EndsInConsonant(int number)
        {
            int last = number % 10;
            return last == 0 || last == 1 || last == 3 || last == 6 || last == 7 || last == 8;
        }
    }
}
