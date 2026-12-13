using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>The shared look of the three shop windows: a gold-framed paper sheet written in ink, with quiet
    /// outline buttons. Their fixed frame (header, footer, status, back) is in each panel prefab; each shop adds its
    /// own backdrop and furniture on top.</summary>
    public static class ShopPanelView
    {
        public static Color Letter => CasinoTheme.Ink;
        public static Color MutedLetter => CasinoTheme.InkSoft;
        public static Color HeadingLetter => CasinoTheme.Ink;

        public static string Text(string key, params object[] args) => Localization.Get("ui.shop.panel." + key, args);

        /// <summary>A shop use's price: "Free" while a free use is left, otherwise "Credits n".</summary>
        public static string Price(int cost) => DieDiceDie.Shop.StickerPrinterView.ReprintLabel(cost);

        /// <summary>The three shop windows. The hub (SHOP_PANEL) is not one of them: it is paper and crimson like the
        /// duel HUD and keeps the general theme.</summary>
        public static bool Owns(UIPanelType type) => type == UIPanelType.DICE_SHOP_PANEL
            || type == UIPanelType.PENCIL_SHOP_PANEL || type == UIPanelType.STICKER_SHOP_PANEL;

        // Run after the general casino theme so language, pause and theme refreshes preserve this shop treatment.
        // Anything under an OwnColors marker (slots, tabs, key hints) keeps the colours its prefab or view gave it.
        public static void ApplyStyle(Transform panel)
        {
            var surface = panel.GetComponent<UnityEngine.UI.Image>();
            if (surface != null)
            {
                surface.sprite = CasinoTheme.Sprite("frame");
                surface.type = UnityEngine.UI.Image.Type.Sliced;
                surface.color = Color.white;
                NoBorder(surface.gameObject);
            }

            foreach (var button in panel.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                if (button.GetComponentInParent<OwnColors>(true) != null)
                    continue;
                CasinoTheme.ApplyButton(button, CasinoButtonKind.Quiet);
                NoBorder(button.gameObject);
            }

            foreach (var label in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.GetComponentInParent<OwnColors>(true) != null)
                    continue;
                var button = label.GetComponentInParent<UnityEngine.UI.Button>(true);
                label.color = button != null && !button.interactable ? MutedLetter : Letter;
                if (label.name == "ShopHeading") label.color = HeadingLetter;
                else if (label.name == "Offer Number" || label.name == "GachaStatus" || label.name == "Bag Hint") label.color = MutedLetter;
                else if (label.name.StartsWith("StickerName", System.StringComparison.Ordinal)) label.color = HeadingLetter;
            }
        }

        // The general theme outlines dark surfaces in gold; a framed sheet and an outline button draw their own edge.
        static void NoBorder(GameObject target)
        {
            if (target.TryGetComponent<UnityEngine.UI.Outline>(out var border))
                border.enabled = false;
        }
    }
}
