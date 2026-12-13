using System;
using System.Collections.Generic;
using System.Globalization;
using DieDiceDie.Stickers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// The sticker strip on a scorecard (Resources/UI/Elements/StickerStrip): "스티커 n" on the left and the stickers
    /// themselves on the right, tilted like stickers stuck on by hand. Clicking it asks the card to open the list.
    /// </summary>
    public sealed class StickerStripView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public const string PrefabPath = "UI/Elements/StickerStrip";
        const float IconSize = 44f;
        const float IconGap = 8f;

        [SerializeField] TMP_Text countLabel;
        [SerializeField] RectTransform iconArea;
        [SerializeField] Image iconPrefab;
        [SerializeField] Image tint;

        readonly List<Image> icons = new();
        int count;

        public event Action Clicked;

        public int IconCount => count;

        public IEnumerable<RectTransform> IconRects
        {
            get
            {
                for (int i = 0; i < count; i++)
                    yield return icons[i].rectTransform;
            }
        }

        public void Show(IReadOnlyList<StickerId> stickers)
        {
            count = stickers?.Count ?? 0;
            countLabel.text = Localization.Get("ui.stickers.count", count.ToString(CultureInfo.InvariantCulture));

            while (icons.Count < count)
            {
                var icon = Instantiate(iconPrefab, iconArea, false);
                icon.name = "Sticker";
                icons.Add(icon);
            }

            // Right-aligned: the newest sticker ends at the strip's right edge.
            float[] xs = StickerStripLayout.Xs(count, iconArea.rect.width, IconSize, IconGap);
            float shift = count > 0 ? iconArea.rect.width - IconSize - xs[count - 1] : 0f;
            for (int i = 0; i < icons.Count; i++)
            {
                Image icon = icons[i];
                bool shown = i < count;
                icon.gameObject.SetActive(shown);
                if (!shown)
                    continue;

                icon.sprite = StickerArt.SpriteFor(stickers[i]);
                icon.enabled = icon.sprite != null;
                RectTransform rect = icon.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.sizeDelta = new Vector2(IconSize, IconSize);
                rect.anchoredPosition = new Vector2(Mathf.Max(0f, shift) + xs[i], 0f);
                rect.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 7f : -6f); // 1st, 3rd.. lean left
            }
        }

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke();

        public void OnPointerEnter(PointerEventData eventData)
            => tint.color = new Color(CasinoTheme.Stamp.r, CasinoTheme.Stamp.g, CasinoTheme.Stamp.b, 0.07f);

        public void OnPointerExit(PointerEventData eventData) => tint.color = Color.clear;
    }
}
