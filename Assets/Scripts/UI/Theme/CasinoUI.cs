using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace DieDiceDie.UI
{
    public static class CasinoUI
    {
        public static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            if (parent != null)
                rect.gameObject.layer = parent.gameObject.layer;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static RectTransform Panel(string name, Transform parent, Vector2 min, Vector2 max, bool paper = false)
        {
            var rect = Rect(name, parent, min, max);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            CasinoTheme.ApplySurface(image, paper);
            return rect;
        }

        public static TMP_Text Label(string name, Transform parent, Vector2 min, Vector2 max, string text,
            float size, Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var rect = Rect(name, parent, min, max);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = CasinoTheme.FontFor(name);
            label.text = text;
            label.fontSize = size;
            label.fontSizeMin = Mathf.Min(14f, size);
            label.fontSizeMax = size;
            label.enableAutoSizing = true;
            bool onButton = parent != null && parent.GetComponentInParent<UnityEngine.UI.Button>() != null;
            label.color = color ?? (CasinoTheme.Current == CasinoStyle.Contract && !onButton
                ? CasinoTheme.Ink : CasinoTheme.Text);
            label.alignment = align;
            label.raycastTarget = false;
            return label;
        }

        public static UnityEngine.UI.Button Button(string name, Transform parent, Vector2 min, Vector2 max,
            string text, UnityAction onClick)
        {
            var rect = Rect(name, parent, min, max);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            CasinoTheme.ApplyButton(button);
            if (onClick != null)
                button.onClick.AddListener(onClick);
            var label = Label("Label", rect, Vector2.zero, Vector2.one, text, 28f,
                CasinoTheme.Text, TextAlignmentOptions.Center);
            label.margin = new Vector4(14f, 4f, 14f, 4f);
            return button;
        }
    }
}
