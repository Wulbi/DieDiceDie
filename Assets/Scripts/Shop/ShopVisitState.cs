using System;

namespace DieDiceDie.Shop
{
    /// <summary>Shop machine actions limited to once per visit. The sticker printer tracks its own state.</summary>
    public enum ShopAction { Gacha, NumberPencil, SpecialPencil, FacePencil }

    /// <summary>Which machine actions have been used during the current shop visit.</summary>
    public sealed class ShopVisitState
    {
        readonly bool[] _used = new bool[Enum.GetValues(typeof(ShopAction)).Length];

        public event Action Changed;

        public bool IsUsed(ShopAction a) => _used[(int)a];

        public bool TryUse(ShopAction a)
        {
            if (_used[(int)a]) return false;
            _used[(int)a] = true;
            Changed?.Invoke();
            return true;
        }

        public void Reset()
        {
            Array.Clear(_used, 0, _used.Length);
            Changed?.Invoke();
        }
    }
}
