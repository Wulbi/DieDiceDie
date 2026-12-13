using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>Shared dark ledger, brass trim and restrained controls for the three shop windows. Their fixed frame
    /// (header, footer, status, credits, back) is in each panel prefab.</summary>
    public static class ShopPanelView
    {
        public static readonly Color Surface = new(0.075f, 0.055f, 0.059f);
        public static readonly Color CardSurface = new(0.13f, 0.105f, 0.103f);
        public static readonly Color SelectedSurface = new(0.23f, 0.115f, 0.12f);
        public static readonly Color Brass = new(0.57f, 0.46f, 0.31f);
        public static readonly Color Letter = new(0.88f, 0.83f, 0.72f);
        public static readonly Color MutedLetter = new(0.66f, 0.61f, 0.53f);
        public static readonly Color HeadingLetter = new(0.76f, 0.64f, 0.44f);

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
        public static void ApplyStyle(Transform panel)
        {
            var surface = panel.GetComponent<UnityEngine.UI.Image>();
            if (surface != null)
            {
                surface.sprite = null;
                surface.type = UnityEngine.UI.Image.Type.Simple;
                surface.color = Surface;
                Border(surface.gameObject, Brass);
            }

            foreach (var button in panel.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                if (button.targetGraphic is not UnityEngine.UI.Image image)
                    continue;
                image.sprite = null;
                image.type = UnityEngine.UI.Image.Type.Simple;
                image.color = Color.white;
                Border(image.gameObject, new Color(Brass.r, Brass.g, Brass.b, 0.8f));
                var colors = button.colors;
                colors.normalColor = new Color(0.18f, 0.095f, 0.105f);
                colors.highlightedColor = new Color(0.29f, 0.18f, 0.17f);
                colors.selectedColor = new Color(0.27f, 0.16f, 0.15f);
                colors.pressedColor = new Color(0.10f, 0.065f, 0.07f);
                colors.disabledColor = new Color(0.075f, 0.065f, 0.066f);
                colors.colorMultiplier = 1f;
                colors.fadeDuration = 0.12f;
                button.colors = colors;
                button.transition = Selectable.Transition.ColorTint;
            }

            foreach (var label in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                var button = label.GetComponentInParent<UnityEngine.UI.Button>(true);
                label.color = button != null && !button.interactable ? MutedLetter : Letter;
                if (label.name == "ShopHeading") label.color = HeadingLetter;
                else if (label.name == "Offer Number" || label.name == "MyDice") label.color = MutedLetter;
                else if (label.name.StartsWith("StickerName", System.StringComparison.Ordinal)) label.color = HeadingLetter;
            }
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
