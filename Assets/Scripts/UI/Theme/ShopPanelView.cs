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
        public static Color Surface => CasinoTheme.Paper;
        public static Color CardSurface => CasinoTheme.PaperShade;
        public static Color SelectedSurface => CasinoTheme.PaperHover;
        public static Color Brass => CasinoTheme.GoldDark;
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

        public const string CardPrefabPath = "UI/Elements/ShopCard";
        static GameObject cardPrefab;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cardPrefab = null;

        /// <summary>An offer or target card (Resources/UI/Elements/ShopCard) for content laid out from data.</summary>
        public static RectTransform Card(string name, Transform parent, Vector2 min, Vector2 max, bool selected = false)
        {
            if (cardPrefab == null)
                cardPrefab = Resources.Load<GameObject>(CardPrefabPath);
            if (cardPrefab == null)
                throw new System.InvalidOperationException($"Missing Resources/{CardPrefabPath}.");
            var rect = CasinoUI.Spawn(cardPrefab, name, parent, min, max);
            rect.GetComponent<UnityEngine.UI.Image>().color = selected ? SelectedSurface : CardSurface;
            rect.GetComponent<UnityEngine.UI.Outline>().effectColor = selected ? Letter : new Color(Brass.r, Brass.g, Brass.b, 0.55f);
            return rect;
        }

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

        static void Border(GameObject target, Color color)
        {
            var border = target.GetComponent<UnityEngine.UI.Outline>() ?? target.AddComponent<UnityEngine.UI.Outline>();
            border.effectDistance = new Vector2(1f, -1f);
            border.effectColor = color;
            border.useGraphicAlpha = false;
        }

        public static void Accent(string name, Transform parent, Vector2 min, Vector2 max, Color color)
        {
            var rect = CasinoUI.Rect(name, parent, min, max);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
        }
    }
}
