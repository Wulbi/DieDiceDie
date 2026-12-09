using System.Globalization;
using DieDiceDie.Score;
using TMPro;
using UnityEngine;

namespace DieDiceDie.UI
{
    /// <summary>
    /// The subtotal bonus line of a scorecard (Resources/UI/Elements/BonusProgress): "+35", the dice subtotal
    /// against the threshold, and a bar that fills toward it. The "Bonus" label is a LocalizedText in the prefab.
    /// </summary>
    public sealed class BonusProgressView : MonoBehaviour
    {
        public const string PrefabPath = "UI/Elements/BonusProgress";

        /// <summary>Name of the value label: the theme pass leaves its color alone (pending / earned).</summary>
        public const string ValueLabelName = "Bonus Value";

        [SerializeField] TMP_Text valueText;
        [SerializeField] TMP_Text progressText;

        // Stretched across the bar; its right anchor is the progress.
        [SerializeField] RectTransform fill;

        public void Show(BonusProgress progress)
        {
            bool hasBonus = progress.Threshold > 0;
            valueText.text = hasBonus ? "+" + progress.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
            valueText.color = progress.Earned
                ? YachtPointContainer.CommittedScoreColor
                : YachtPointContainer.EmptyScoreColor;
            progressText.text = hasBonus
                ? progress.Subtotal.ToString(CultureInfo.InvariantCulture) + " / "
                    + progress.Threshold.ToString(CultureInfo.InvariantCulture)
                : YachtPointContainer.EmptyScoreText;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(progress.Fill, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
        }

#if UNITY_EDITOR
        /// <summary>Editor-only setter for tools and tests.</summary>
        public void EditorSet(TMP_Text value, TMP_Text progressLabel, RectTransform fillRect)
        {
            valueText = value;
            progressText = progressLabel;
            fill = fillRect;
        }
#endif
    }
}
