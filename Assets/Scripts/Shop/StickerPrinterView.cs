namespace DieDiceDie.Shop
{
    /// <summary>How one sticker on the printer's strip is drawn.</summary>
    public enum StickerSlotLook
    {
        /// <summary>Nothing printed there.</summary>
        Hidden,
        /// <summary>Printed and free to pick.</summary>
        Normal,
        /// <summary>Left on the strip after another sticker was picked.</summary>
        Dimmed,
        /// <summary>Picked: peeled off the strip.</summary>
        Taken,
    }

    /// <summary>
    /// What the label printer shows. Only the stickers themselves and the reprint cost: never odds, strategy or pity.
    /// </summary>
    public static class StickerPrinterView
    {
        /// <summary>
        /// The look of strip slot <paramref name="slot"/>. <paramref name="pickedSlot"/> is the slot this machine saw
        /// picked, or -1 when it did not see the pick (then every slot is dimmed).
        /// </summary>
        public static StickerSlotLook SlotLook(int slot, int stripCount, bool picked, int pickedSlot)
        {
            if (slot < 0 || slot >= stripCount)
                return StickerSlotLook.Hidden;
            if (!picked)
                return StickerSlotLook.Normal;
            return slot == pickedSlot ? StickerSlotLook.Taken : StickerSlotLook.Dimmed;
        }

        /// <summary>A sticker can be offered for picking while it is printed and nothing was picked yet.</summary>
        public static bool CanChoose(int slot, int stripCount, bool picked) =>
            !picked && slot >= 0 && slot < stripCount;

        /// <summary>What the printer's screen says about the next reprint: free, or its credit cost.</summary>
        public static string ReprintLabel(int cost) => cost > 0
            ? Localization.Get("ui.shop.reprint_cost", cost.ToString(System.Globalization.CultureInfo.InvariantCulture))
            : Localization.Get("ui.shop.reprint_free");
    }
}
