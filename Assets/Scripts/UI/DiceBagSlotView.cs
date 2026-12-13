using System;
using DieDiceDie.Dice;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// One slot of the dice bag (Resources/UI/Elements/DiceBagSlot). An owned slot is paper with the die and "D6";
    /// under the pointer it turns Paper-hover and a tab says what a click swaps it for. An empty slot is a dashed
    /// outline saying "+ 추가".
    /// </summary>
    public sealed class DiceBagSlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        static readonly Color EmptyFill = new Color(0.988f, 0.949f, 0.839f, 0.08f);
        static readonly Color EmptyHoverFill = new Color(0.988f, 0.949f, 0.839f, 0.20f);

        [SerializeField] Image fill;
        [SerializeField] GameObject dashed;
        [SerializeField] RectTransform dieHost;
        [SerializeField] TMP_Text plus;
        [SerializeField] TMP_Text label;
        [SerializeField] Button button;
        [SerializeField] GameObject tab;
        [SerializeField] TMP_Text tabLabel;

        DiceBagSlot _slot;
        bool _hovered;
        bool _selected;
        bool _hasDie;
        DieKind _shownDie;

        public Button Button => button;
        public event Action Clicked;

        void Awake() => Wire();

        // Wired on first use too: a prefab instantiated in edit mode never gets Awake.
        bool _wired;
        void Wire()
        {
            if (_wired)
                return;
            _wired = true;
            button.onClick.AddListener(() =>
            {
                if (_slot.CanAct)
                    Clicked?.Invoke();
            });
        }

        /// <summary><paramref name="swapLabel"/> is the tab over an owned slot ("D10과 교체"), null when nothing is chosen.</summary>
        /// <param name="caption">Replaces the "D6" under an owned die (the pencil shop numbers its dice: "7 · D4").</param>
        public void Show(DiceBagSlot slot, string swapLabel, string caption = null)
        {
            Wire();
            _slot = slot;
            bool owned = slot.Kind == DiceBagSlotKind.Owned;
            dashed.SetActive(!owned);
            plus.gameObject.SetActive(!owned);
            dieHost.gameObject.SetActive(owned);
            label.text = !owned ? Localization.Get("ui.shop.bag.add") : caption ?? "D" + (int)slot.Die;
            label.color = owned ? CasinoTheme.InkSoft : CasinoTheme.Text;
            label.fontStyle = owned ? FontStyles.Normal : FontStyles.Bold;
            tabLabel.text = swapLabel ?? string.Empty;
            button.interactable = slot.CanAct;
            ShowDie(owned, slot.Die);
            Redraw();
        }

        // The spinning die is a live render: made only while playing, and only when the die changes.
        void ShowDie(bool owned, DieKind die)
        {
            if (!Application.isPlaying || owned && _hasDie && _shownDie == die)
                return;
            if (owned)
                ShopDiePreview.Attach(dieHost, die);
            _hasDie = owned;
            _shownDie = die;
        }

        public void SetHovered(bool hovered)
        {
            _hovered = hovered;
            Redraw();
        }

        /// <summary>Keeps the slot lit: the die picked in the pencil shop.</summary>
        public void SetSelected(bool selected)
        {
            _selected = selected;
            Redraw();
        }

        public void OnPointerEnter(PointerEventData eventData) => SetHovered(true);
        public void OnPointerExit(PointerEventData eventData) => SetHovered(false);

        void OnDisable() => _hovered = false;

        void Redraw()
        {
            bool owned = _slot.Kind == DiceBagSlotKind.Owned;
            bool lit = _hovered && _slot.CanAct;
            fill.color = owned ? (lit || _selected ? CasinoTheme.PaperHover : CasinoTheme.Paper) : (lit ? EmptyHoverFill : EmptyFill);
            tab.SetActive(owned && lit && !string.IsNullOrEmpty(tabLabel.text));
        }
    }
}
