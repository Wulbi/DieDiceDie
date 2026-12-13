using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// The head of one step in the pencil shop (Resources/UI/Elements/StepHeader): a hand-numbered circle, the
    /// step's name and what was chosen in it. Done is an ink circle, the step to do now is crimson, a later one is
    /// only outlined.
    /// </summary>
    public sealed class StepHeaderView : MonoBehaviour
    {
        public const string PrefabPath = "UI/Elements/StepHeader";
        public static readonly Color EmptyColor = new Color32(0xFF, 0xFA, 0xF0, 255);

        [SerializeField] Image dot;
        [SerializeField] GameObject ring;
        [SerializeField] TMP_Text number;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text summary;

        public void Show(int stepNumber, StepState state, string name, string chosen)
        {
            number.text = stepNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);
            title.text = name;
            summary.text = chosen ?? string.Empty;
            dot.color = state == StepState.Done ? CasinoTheme.Ink : state == StepState.Now ? CasinoTheme.Crimson : EmptyColor;
            number.color = state == StepState.Done ? CasinoTheme.Paper : state == StepState.Now ? CasinoTheme.Text : CasinoTheme.Ink;
            ring.SetActive(state == StepState.Todo);
        }
    }
}
