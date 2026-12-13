using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// One choice in a pencil-shop step (Resources/UI/Elements/FaceTile), in three looks: a die face (its number in
    /// an ink box, "면 n" above), a new number to write (pencilled in a dashed box; under the pointer it is inked
    /// crimson) and a row (a scorecard slot or a hand: picture and name).
    /// </summary>
    public sealed class FaceTileView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public const string PrefabPath = "UI/Elements/FaceTile";
        static readonly Color FaceColor = new Color32(0xFF, 0xFA, 0xF0, 255);
        static readonly Color Nothing = new Color(1f, 1f, 1f, 0f);

        enum Look { Face, New, Row }

        [SerializeField] Image fill;
        [SerializeField] GameObject line;
        [SerializeField] GameObject dashed;
        [SerializeField] GameObject chosen;
        [SerializeField] TMP_Text caption;
        [SerializeField] TMP_Text value;
        [SerializeField] TMP_Text newValue;
        [SerializeField] Image icon;
        [SerializeField] TMP_Text rowLabel;
        [SerializeField] Button button;

        Look _look;
        bool _selected;
        bool _hovered;
        bool _wired;

        public event Action Clicked;
        /// <summary>The pointer came over (true) or left (false) a tile that can be clicked.</summary>
        public event Action<bool> Hovered;

        void Awake() => Wire();

        void Wire()
        {
            if (_wired)
                return;
            _wired = true;
            button.onClick.AddListener(() =>
            {
                if (button.interactable)
                    Clicked?.Invoke();
            });
        }

        /// <summary>A face of the chosen die: <paramref name="captionText"/> is "면 2", <paramref name="number"/> what it shows now.</summary>
        public void ShowFace(string captionText, string number, bool selected)
        {
            Set(Look.Face, selected, true);
            caption.text = captionText;
            value.text = number;
            // Smaller tiles (many faces) carry smaller numbers.
            value.fontSize = ((RectTransform)transform).rect.width < 70f ? 26f : 38f;
        }

        /// <summary>A number that can be written. Clicking writes it at once.</summary>
        public void ShowNew(string number, bool canWrite)
        {
            Set(Look.New, false, canWrite);
            newValue.text = number;
            newValue.fontSize = ((RectTransform)transform).rect.width < 70f ? 36f : 50f;
        }

        /// <summary>A scorecard slot or a hand: picture (may be null) and name.</summary>
        public void ShowRow(Sprite picture, string text, bool selected, bool canPick)
        {
            Set(Look.Row, selected, canPick);
            icon.sprite = picture;
            icon.gameObject.SetActive(picture != null);
            rowLabel.rectTransform.offsetMin = new Vector2(picture != null ? 56f : 16f, 0f);
            rowLabel.text = text;
        }

        void Set(Look look, bool selected, bool interactable)
        {
            Wire();
            _look = look;
            _selected = selected;
            button.interactable = interactable;
            caption.gameObject.SetActive(look == Look.Face);
            value.gameObject.SetActive(look == Look.Face);
            newValue.gameObject.SetActive(look == Look.New);
            rowLabel.gameObject.SetActive(look == Look.Row);
            if (look != Look.Row)
                icon.gameObject.SetActive(false);
            line.SetActive(look != Look.New);
            dashed.SetActive(look == Look.New);
            chosen.SetActive(selected && look == Look.Face);
            Redraw();
        }

        public void SetHovered(bool hovered)
        {
            bool was = _hovered;
            _hovered = hovered && button.interactable;
            Redraw();
            if (was != _hovered)
                Hovered?.Invoke(_hovered);
        }

        public void OnPointerEnter(PointerEventData eventData) => SetHovered(true);
        public void OnPointerExit(PointerEventData eventData) => SetHovered(false);

        // A tile that goes away under the pointer just forgets it: whoever removed it redraws what it showed.
        void OnDisable()
        {
            _hovered = false;
            Redraw();
        }

        void Redraw()
        {
            switch (_look)
            {
                case Look.New:
                    fill.color = _hovered ? CasinoTheme.Crimson : Nothing;
                    newValue.color = _hovered ? CasinoTheme.Text : CasinoTheme.Pencil;
                    break;
                case Look.Row:
                    fill.color = _selected || _hovered ? CasinoTheme.PaperHover : FaceColor;
                    rowLabel.color = button.interactable ? CasinoTheme.Ink : CasinoTheme.InkSoft;
                    break;
                default:
                    fill.color = _hovered ? CasinoTheme.PaperHover : FaceColor;
                    break;
            }
        }
    }
}
