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

        /// <summary>Spent once a sticker was picked this visit (the printer keeps its own state, not a shop action).</summary>
        public override bool IsSpent => GameManager.Instance != null && GameManager.Instance.StickerPicked;
    }
}
