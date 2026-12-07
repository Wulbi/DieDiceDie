using UnityEngine;

namespace DieDiceDie.Shop
{
    /// <summary>
    /// A shop machine without its own controller yet: it can be hovered, focused and left, and is spent once its
    /// <see cref="Actions"/> are used. The gacha, sharpener and printer controllers replace it.
    /// </summary>
    public class BasicShopMachine : ShopMachine
    {
        [SerializeField] ShopAction[] actions = System.Array.Empty<ShopAction>();

        public override ShopAction[] Actions => actions;
    }
}
