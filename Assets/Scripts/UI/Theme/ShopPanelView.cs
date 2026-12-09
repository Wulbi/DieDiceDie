using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>Shared dark ledger, brass trim and restrained controls for the three shop windows.</summary>
    public static class ShopPanelView
    {
        public static readonly Color Surface = new(0.075f, 0.055f, 0.059f);
        public static readonly Color CardSurface = new(0.13f, 0.105f, 0.103f);
        public static readonly Color SelectedSurface = new(0.23f, 0.115f, 0.12f);
        public static readonly Color Brass = new(0.57f, 0.46f, 0.31f);
        public static readonly Color Letter = new(0.88f, 0.83f, 0.72f);
        public static readonly Color MutedLetter = new(0.66f, 0.61f, 0.53f);

        public static string Text(string key, params object[] args) => Localization.Get("ui.shop.panel." + key, args);

        /// <summary>A shop use's price: "Free" while a free use is left, otherwise "Credits n".</summary>
        public static string Price(int cost) => DieDiceDie.Shop.StickerPrinterView.ReprintLabel(cost);

        public static bool Owns(UIPanelType type) => type == UIPanelType.SHOP_PANEL || type == UIPanelType.DICE_SHOP_PANEL
            || type == UIPanelType.PENCIL_SHOP_PANEL || type == UIPanelType.STICKER_SHOP_PANEL;

        public static void Configure(Transform panel)
        {
            var rect = (RectTransform)panel;
            rect.anchorMin = new Vector2(0.10f, 0.08f);
            rect.anchorMax = new Vector2(0.90f, 0.92f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            Accent("Shop Header Field", panel, new Vector2(0.015f, 0.875f), new Vector2(0.985f, 0.98f),
                new Color(0.11f, 0.055f, 0.065f));
            Accent("Shop Header Rule", panel, new Vector2(0.045f, 0.866f), new Vector2(0.955f, 0.868f), Brass);
            Accent("Shop Footer Field", panel, new Vector2(0.015f, 0.02f), new Vector2(0.985f, 0.135f),
                new Color(0.055f, 0.042f, 0.045f));
            Accent("Shop Footer Rule", panel, new Vector2(0.045f, 0.135f), new Vector2(0.955f, 0.136f),
                new Color(Brass.r, Brass.g, Brass.b, 0.45f));
        }

        public static TMP_Text Heading(Transform parent, string key)
        {
            var label = CasinoUI.Label("ShopHeading", parent, new Vector2(0.06f, 0.89f),
                new Vector2(0.94f, 0.96f), string.Empty, 36f, Letter, TextAlignmentOptions.MidlineLeft);
            label.characterSpacing = 3f;
            Localize(label, key);
            return label;
        }

        public static void Localize(TMP_Text label, string key)
        {
            var localized = label.GetComponent<LocalizedText>() ?? label.gameObject.AddComponent<LocalizedText>();
            localized.SetKey(key);
        }

        public static UnityEngine.UI.Button Back(Transform parent, UnityEngine.Events.UnityAction action)
        {
            var button = CasinoUI.Button("BackToShop", parent, new Vector2(0.75f, 0.045f),
                new Vector2(0.94f, 0.13f), string.Empty, action);
            Localize(button.GetComponentInChildren<TMP_Text>(true), "ui.shop.back");
            return button;
        }

        public static TMP_Text Credits(Transform parent, Vector2 min, Vector2 max)
        {
            var label = CasinoUI.Label("Shop Credits", parent, min, max, string.Empty, 27f,
                Letter, TextAlignmentOptions.MidlineLeft);
            var rect = CasinoUI.Rect("Credit Icon", label.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(36f, 36f);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = Resources.Load<Sprite>("UI/Art/Toon/credit");
            image.preserveAspect = true;
            image.raycastTarget = false;
            label.margin = new Vector4(44f, 0f, 0f, 0f);
            return label;
        }

        public static RectTransform Card(string name, Transform parent, Vector2 min, Vector2 max, bool selected = false)
        {
            var rect = CasinoUI.Rect(name, parent, min, max);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = selected ? SelectedSurface : CardSurface;
            image.raycastTarget = false;
            var outline = rect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = selected ? Letter : new Color(Brass.r, Brass.g, Brass.b, 0.55f);
            outline.effectDistance = new Vector2(1f, -1f);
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
                if (label.name == "ShopHeading") label.color = new Color(0.76f, 0.64f, 0.44f);
                else if (label.name == "Offer Number" || label.name == "MyDice") label.color = MutedLetter;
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
