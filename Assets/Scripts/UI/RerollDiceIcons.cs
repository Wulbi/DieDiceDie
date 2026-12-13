using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>A row of small die icons: one per reroll this turn. Spent rerolls stay as faded dice.
    /// The row is Resources/UI/Elements/RerollDiceIcons; each die is a copy of its icon prefab (RerollDieIcon).</summary>
    public sealed class RerollDiceIcons : MonoBehaviour
    {
        public const string PrefabPath = "UI/Elements/RerollDiceIcons";
        const float SpentAlpha = 0.28f;

        [SerializeField] Image iconPrefab;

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

        /// <summary>A new row from the prefab under <paramref name="parent"/>.</summary>
        public static RerollDiceIcons Create(RectTransform parent)
        {
            var prefab = Resources.Load<RerollDiceIcons>(PrefabPath);
            if (prefab == null)
                throw new System.InvalidOperationException($"Missing Resources/{PrefabPath}.");
            var row = Instantiate(prefab, parent, false);
            row.name = prefab.name;
            return row;
        }

        /// <summary>Shows max(remaining, max) dice; the last <paramref name="remaining"/> are lit, spent ones on the left are faded.
        /// If remaining is above max, every die is lit.</summary>
        public void SetCount(int remaining, int max)
        {
            remaining = Mathf.Max(0, remaining);
            int total = Mathf.Max(remaining, max);
            while (icons.Count < total)
                icons.Add(CreateIcon());
            int spent = total - remaining; // spent dice fade from the left
            for (int i = 0; i < icons.Count; i++)
            {
                icons[i].gameObject.SetActive(i < total);
                Color lit = CasinoTheme.Text;
                icons[i].color = i < spent ? new Color(lit.r, lit.g, lit.b, SpentAlpha) : lit;
            }
            ActiveCount = remaining;
        }

        Image CreateIcon()
        {
            var image = Instantiate(iconPrefab, transform, false);
            image.name = "Die";
            image.gameObject.SetActive(true);
            return image;
        }
    }
}
