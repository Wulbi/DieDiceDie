using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// The pill that appears over a die under the pointer (Resources/UI/Hud/DieTooltip): the die's kind on a crimson
    /// badge and the face it shows, "D4 | 눈 3". Nothing in it catches the pointer.
    /// </summary>
    public sealed class DieTooltipView : MonoBehaviour
    {
        public const string PrefabPath = "UI/Hud/DieTooltip";

        [SerializeField] TMP_Text kindLabel;
        [SerializeField] TMP_Text valueLabel;
        [SerializeField] TMP_Text valueText;
        [SerializeField] RectTransform tail;

        public Vector2 Size => ((RectTransform)transform).rect.size;
        public Vector2 Anchored => ((RectTransform)transform).anchoredPosition;

        /// <param name="anchored">Bottom-left corner, from the parent's bottom-left.</param>
        /// <param name="below">True when the pill sits under the die: the tail then points up from its top edge.</param>
        public void Show(string kind, int value, Vector2 anchored, bool below)
        {
            gameObject.SetActive(true);
            kindLabel.text = kind;
            valueLabel.text = Localization.Get("ui.duel.die_value");
            valueText.text = value.ToString(CultureInfo.InvariantCulture);

            var rect = (RectTransform)transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            rect.anchoredPosition = anchored;

            tail.anchorMin = tail.anchorMax = new Vector2(0.5f, below ? 1f : 0f);
            tail.anchoredPosition = new Vector2(0f, below ? -2f : 2f);
            tail.localRotation = Quaternion.Euler(0f, 0f, below ? 180f : 0f);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
