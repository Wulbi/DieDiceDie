namespace DieDiceDie.Shop
{
    /// <summary>
    /// The label printer on the shop table: a prop that is hovered and focused. Stickers are printed and picked in
    /// the sticker shop panel (<see cref="UIPanelType.STICKER_SHOP_PANEL"/>).
    /// </summary>
    public class StickerPrinterMachine : ShopMachine
    {
        public override ShopAction[] Actions => System.Array.Empty<ShopAction>();
        public override UIPanelType PanelType => UIPanelType.STICKER_SHOP_PANEL;

        /// <summary>
        /// Spent when no strip is waiting and the next print costs more than the credits; printing again after a pick
        /// is allowed (spec 5.4.2). The printer is not a <see cref="ShopAction"/>, so it reads its machine directly.
        /// </summary>
        public override bool IsSpent =>
            GameManager.Instance != null
            && GameManager.Instance.IsShopMachineSpent(DieDiceDie.Shop.Offers.ShopMachineKind.Printer);
    }
}
