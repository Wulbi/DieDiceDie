using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>A row of small die icons: one per reroll this turn. Spent rerolls stay as greyed-out dice.</summary>
    public sealed class RerollDiceIcons : MonoBehaviour
    {
        const float IconSize = 44f;
        static readonly Color SpentColor = new Color(0.45f, 0.45f, 0.45f, 0.35f);
        static Sprite dieSprite;

        readonly List<Image> icons = new List<Image>();

        public int VisibleCount
        {
            get
            {
                int count = 0;
                foreach (var icon in icons)
                    if (icon.gameObject.activeSelf)
                        count++;
                return count;
            }
        }

        public int ActiveCount { get; private set; }

        public static RerollDiceIcons Create(RectTransform parent)
        {
            var row = new GameObject("Reroll Dice Icons", typeof(RectTransform), typeof(HorizontalLayoutGroup),
                typeof(ContentSizeFitter), typeof(RerollDiceIcons));
            var rect = (RectTransform)row.transform;
            rect.SetParent(parent, false);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fitter = row.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return row.GetComponent<RerollDiceIcons>();
        }

        /// <summary>Shows max(remaining, max) dice; the last <paramref name="remaining"/> are lit, spent ones on the left are greyed out.
        /// Reroll tokens can push remaining above max, in which case every die is lit.</summary>
        public void SetCount(int remaining, int max)
        {
            remaining = Mathf.Max(0, remaining);
            int total = Mathf.Max(remaining, max);
            while (icons.Count < total)
                icons.Add(CreateIcon());
            int spent = total - remaining; // spent dice grey out from the left
            for (int i = 0; i < icons.Count; i++)
            {
                icons[i].gameObject.SetActive(i < total);
                icons[i].color = i < spent ? SpentColor : CasinoTheme.Text;
            }
            ActiveCount = remaining;
        }

        Image CreateIcon()
        {
            var go = new GameObject("Die", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.sizeDelta = new Vector2(IconSize, IconSize);
            var image = go.GetComponent<Image>();
            image.sprite = DieSprite();
            image.color = CasinoTheme.Text;
            image.raycastTarget = false;
            return image;
        }

        // White rounded square with five pips, generated once.
        static Sprite DieSprite()
        {
            if (dieSprite != null)
                return dieSprite;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pips = new[] { new Vector2(18, 18), new Vector2(46, 18), new Vector2(32, 32), new Vector2(18, 46), new Vector2(46, 46) };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - 31.5f) - 21f);
                float dy = Mathf.Max(0f, Mathf.Abs(y - 31.5f) - 21f);
                float body = Mathf.Clamp01(11f - Mathf.Sqrt(dx * dx + dy * dy));
                float pip = 0f;
                foreach (var p in pips)
                    pip = Mathf.Max(pip, Mathf.Clamp01(6f - Vector2.Distance(new Vector2(x, y), p)));
                float shade = 1f - 0.82f * pip;
                tex.SetPixel(x, y, new Color(shade, shade, shade, body));
            }
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            dieSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            dieSprite.hideFlags = HideFlags.HideAndDontSave;
            return dieSprite;
        }
    }
}
