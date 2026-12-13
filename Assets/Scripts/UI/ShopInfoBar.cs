namespace DieDiceDie.UI
{
    /// <summary>What the shop's info box says about one machine.</summary>
    public readonly struct ShopInfo
    {
        public readonly string NameKey;
        public readonly string DescriptionKey;
        /// <summary>Credits for the next use (0 while a free use is left); null once the machine is spent.</summary>
        public readonly int? Cost;
        public readonly bool Spent;

        public ShopInfo(string nameKey, string descriptionKey, int? cost, bool spent)
        {
            NameKey = nameKey;
            DescriptionKey = descriptionKey;
            Cost = cost;
            Spent = spent;
        }
    }

    public static class ShopInfoBar
    {
        /// <summary>The info for the machine that opens <paramref name="panelType"/> (dice, pencil or sticker shop).</summary>
        public static ShopInfo For(UIPanelType panelType, int cost, bool spent)
        {
            string shop = panelType switch
            {
                UIPanelType.DICE_SHOP_PANEL => "dice",
                UIPanelType.PENCIL_SHOP_PANEL => "pencil",
                _ => "sticker",
            };
            return new ShopInfo("ui.shop.panel." + shop + ".title", "ui.shop.info." + shop, spent ? (int?)null : cost, spent);
        }
    }
}
