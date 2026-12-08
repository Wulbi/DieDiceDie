using TMPro;
using UnityEngine;
using DieDiceDie.UI;

namespace DieDiceDie.Growth
{
    public sealed class GrowthShopView
    {
        static Color Ink => CasinoTheme.Current == CasinoStyle.Contract ? CasinoTheme.Ink : CasinoTheme.Text;

        readonly TMP_FontAsset font;
        readonly TMP_Text bank;

        /// <summary>The run credits line of the shop hub. (Its Score Sticker and Reroll Token cards were removed
        /// on 2026-12-07.)</summary>
        public GrowthShopView(Transform parent, TMP_FontAsset font)
        {
            this.font = CasinoTheme.Font != null ? CasinoTheme.Font : font;
            bank = AddText(parent, "Run Credits", "", 33f, TextAlignmentOptions.Center,
                new Vector2(0.23f, 0.85f), new Vector2(0.77f, 0.92f));
        }

        RunGrowthState _last;

        public void Refresh(RunGrowthState growth)
        {
            _last = growth;
            bank.text = Localization.Get("ui.shop.credits", growth.Credits.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Redraws the credits line, e.g. after a language change.</summary>
        public void Redraw()
        {
            if (_last != null)
                Refresh(_last);
        }

        TMP_Text AddText(Transform parent, string name, string value, float size, TextAlignmentOptions alignment,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            TMP_Text label = AddRect(parent, name, anchorMin, anchorMax).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
                label.font = font;
            label.text = value;
            label.color = Ink;
            label.alignment = alignment;
            label.enableAutoSizing = true;
            label.fontSizeMin = 13f;
            label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        static RectTransform AddRect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
