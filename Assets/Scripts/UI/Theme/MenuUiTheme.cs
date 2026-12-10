using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>Keeps the navigation/settings palette independent of score-sheet paper themes.</summary>
    public static class MenuUiTheme
    {
        public static readonly Color Ivory = new Color(0.92f, 0.87f, 0.75f);

        public static void Apply(Transform root)
        {
            CasinoTheme.ApplyFonts(root);
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                text.color = Ivory;
                text.raycastTarget = false;
            }
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.targetGraphic is not MenuSurface)
                    continue;
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.14f, 1.10f, 1.06f);
                colors.selectedColor = colors.normalColor;
                colors.pressedColor = new Color(0.72f, 0.72f, 0.72f);
                colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.55f);
                colors.colorMultiplier = 1f;
                colors.fadeDuration = 0.08f;
                button.colors = colors;
            }
        }
    }
}
