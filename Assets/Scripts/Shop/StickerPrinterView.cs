namespace DieDiceDie.Shop
{
    /// <summary>
    /// Wording for the sticker shop. Only the reprint cost: never odds, strategy or pity.
    /// </summary>
    public static class StickerPrinterView
    {
        /// <summary>What the printer's screen says about the next reprint: free, or its credit cost.</summary>
        public static string ReprintLabel(int cost) => cost > 0
            ? Localization.Get("ui.shop.reprint_cost", cost.ToString(System.Globalization.CultureInfo.InvariantCulture))
            : Localization.Get("ui.shop.reprint_free");
    }
}
