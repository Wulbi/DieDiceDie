namespace DieDiceDie.Shop
{
    /// <summary>
    /// The dice gacha on the shop table: a prop that is hovered and focused. Its choices are made in the dice shop
    /// panel (<see cref="UIPanelType.DICE_SHOP_PANEL"/>).
    /// </summary>
    public class GachaMachine : ShopMachine
    {
        static readonly ShopAction[] GachaActions = { ShopAction.Gacha };

        public override ShopAction[] Actions => GachaActions;
        public override UIPanelType PanelType => UIPanelType.DICE_SHOP_PANEL;
    }
}
