using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// One pencil of the pencil shop (Resources/UI/Elements/PencilCard), drawn as a pencil: eraser, ferrule, a body
    /// banded in the kind's colour and a sharpened tip. The chosen pencil turns gold and slides out to the right;
    /// a used one fades.
    /// </summary>
    public sealed class PencilCardView : MonoBehaviour
    {
        public const string PrefabPath = "UI/Elements/PencilCard";
        public static readonly Color BodyColor = new Color32(0xFB, 0xF5, 0xDF, 255);
        const float SlideOut = 18f;

        [SerializeField] RectTransform pencil;
        [SerializeField] Image bands;
        [SerializeField] Image body;
        [SerializeField] TMP_Text nameLabel;
        [SerializeField] TMP_Text costLabel;
        [SerializeField] TMP_Text useLabel;
        [SerializeField] Button button;
        [SerializeField] CanvasGroup group;

        bool _wired;
        public event Action Clicked;

        void Awake() => Wire();

        void Wire()
        {
            if (_wired)
                return;
            _wired = true;
            button.onClick.AddListener(() => Clicked?.Invoke());
        }

        public void Show(string title, string use, string cost, Color kind, bool selected, bool used)
        {
            Wire();
            nameLabel.text = title;
            useLabel.text = use;
            costLabel.text = cost;
            bands.color = kind;
            body.color = selected ? CasinoTheme.GoldLight : BodyColor;
            pencil.anchoredPosition = new Vector2(selected ? SlideOut : 0f, pencil.anchoredPosition.y);
            group.alpha = used ? 0.55f : 1f;
        }
    }
}
