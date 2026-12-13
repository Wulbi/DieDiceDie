using System;
using DieDiceDie.Dice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// One gacha offer (Resources/UI/Elements/DiceOfferCircle): the die turning inside a white circle, its name and
    /// range under it and a "고르기" button. The chosen one gets a gold ring and a "선택됨" tab.
    /// </summary>
    public sealed class DiceOfferCircle : MonoBehaviour
    {
        public const string PrefabPath = "UI/Elements/DiceOfferCircle";

        [SerializeField] RectTransform previewHost;
        [Tooltip("The large ? shown in the circle before anything is revealed.")]
        [SerializeField] TMP_Text unknown;
        [SerializeField] GameObject ring;
        [SerializeField] GameObject tab;
        [SerializeField] TMP_Text tabLabel;
        [SerializeField] TMP_Text nameLabel;
        [SerializeField] TMP_Text rangeLabel;
        [SerializeField] Button pick;
        [SerializeField] TMP_Text pickLabel;

        bool _hasDie;
        DieKind _shownDie;
        bool _wired;

        public event Action Clicked;

        void Awake() => Wire();

        void Wire()
        {
            if (_wired)
                return;
            _wired = true;
            pick.onClick.AddListener(() => Clicked?.Invoke());
        }

        public void Show(DieKind kind, bool selected, bool available)
        {
            Wire();
            nameLabel.text = "D" + (int)kind;
            rangeLabel.text = Localization.Get("ui.shop.dice.faces", (int)kind);
            ring.SetActive(selected);
            tab.SetActive(selected);
            tabLabel.text = Localization.Get("ui.shop.panel.selected");
            pickLabel.text = Localization.Get(selected ? "ui.shop.unpick" : "ui.shop.panel.choose");
            pick.interactable = available;
            previewHost.gameObject.SetActive(true);
            unknown.gameObject.SetActive(false);
            if (Application.isPlaying && !(_hasDie && _shownDie == kind))
                ShopDiePreview.Attach(previewHost, kind);
            _hasDie = true;
            _shownDie = kind;
        }

        /// <summary>Nothing revealed yet: a question mark that cannot be chosen.</summary>
        public void ShowEmpty()
        {
            Wire();
            nameLabel.text = string.Empty;
            unknown.gameObject.SetActive(true);
            rangeLabel.text = string.Empty;
            ring.SetActive(false);
            tab.SetActive(false);
            pickLabel.text = Localization.Get("ui.shop.panel.choose");
            pick.interactable = false;
            previewHost.gameObject.SetActive(false);
        }
    }
}
