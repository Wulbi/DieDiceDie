using System;
using System.Collections.Generic;
using GameLogic.Enum;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie
{
    public class PencilShopPanel : BasePanel
    {
        const float ButtonWidth = 220f;
        const float ButtonHeight = 44f;
        const float RowSpacing = 8f;

        [SerializeField] RectTransform slotListRoot;
        [SerializeField] RectTransform candidateListRoot;
        [SerializeField] TMP_Text statusText;

        int _selectedSlotIndex = -1;
        bool _uiBuilt;
        readonly List<GameObject> _slotButtons = new();
        readonly List<GameObject> _candidateButtons = new();

        public override UIPanelType TypeOfPanel => UIPanelType.PENCIL_SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
            EnsureUi();
            RefreshView();
        }

        public override void OnExit()
        {
            gameObject.SetActive(false);
        }

        public override void OnClose()
        {
            ShopPanel.CloseAfterSubShopSelection();
        }

        void OnEnable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.YachtPointTypesChanged += RefreshView;
        }

        void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.YachtPointTypesChanged -= RefreshView;
        }

        void EnsureUi()
        {
            if (_uiBuilt)
                return;

            RectTransform panelRect = transform as RectTransform;

            if (statusText == null)
            {
                statusText = CreateText("StatusText", panelRect, new Vector2(0f, 220f), new Vector2(640f, 48f), 22);
                statusText.alignment = TextAlignmentOptions.Center;
            }

            if (slotListRoot == null)
            {
                slotListRoot = CreateSectionRoot("SlotListRoot", panelRect, new Vector2(-260f, -20f));
                CreateText("SlotHeader", slotListRoot, new Vector2(0f, 190f), new Vector2(ButtonWidth, 32f), 18).text =
                    "Replace slot";
            }

            if (candidateListRoot == null)
            {
                candidateListRoot = CreateSectionRoot("CandidateListRoot", panelRect, new Vector2(260f, -20f));
                CreateText("CandidateHeader", candidateListRoot, new Vector2(0f, 190f), new Vector2(ButtonWidth, 32f), 18).text =
                    "New category";
            }

            _uiBuilt = true;
            DieDiceDie.UI.CasinoUI.Label("ShopHeading", panelRect, new Vector2(0.20f, 0.85f),
                new Vector2(0.80f, 0.95f), "연필 상점", 40f,
                DieDiceDie.UI.CasinoTheme.Ink, TextAlignmentOptions.Center);
            DieDiceDie.UI.CasinoUI.Button("NextRound", panelRect, new Vector2(0.36f, 0.04f),
                new Vector2(0.64f, 0.15f), "다음 라운드", OnClose);
        }

        void RefreshView()
        {
            if (!_uiBuilt)
                EnsureUi();

            RefreshStatus();
            RebuildSlotButtons();
            RebuildCandidateButtons();
            DieDiceDie.UI.CasinoTheme.Apply(transform);
        }

        void RefreshStatus()
        {
            if (statusText == null || GameManager.Instance == null)
                return;

            if (!GameManager.Instance.CanUseShopAction(DieDiceDie.Shop.ShopAction.SpecialPencil))
            {
                statusText.text = "Replacement used for this shop visit.";
                _selectedSlotIndex = -1;
                return;
            }

            if (_selectedSlotIndex < 0)
            {
                statusText.text = "Select one slot to replace. (1 chance)";
                return;
            }

            statusText.text = $"Slot {_selectedSlotIndex + 1}: pick a new category.";
        }

        void RebuildSlotButtons()
        {
            ClearButtons(_slotButtons);

            if (GameManager.Instance == null || slotListRoot == null)
                return;

            IReadOnlyList<YachtPointEnum> types = GameManager.Instance.YachtPointTypes;
            bool canReplace = GameManager.Instance.CanUseShopAction(DieDiceDie.Shop.ShopAction.SpecialPencil);

            for (int i = 0; i < types.Count; i++)
            {
                int slotIndex = i;
                YachtPointEnum pointType = types[i];
                string label = $"{i + 1}. {YachtScoreRules.GetDisplayName(pointType)}";
                CreateActionButton(
                    slotListRoot,
                    $"SlotButton_{i}",
                    label,
                    new Vector2(0f, 150f - i * (ButtonHeight + RowSpacing)),
                    canReplace,
                    () => SelectSlot(slotIndex));
            }
        }

        void RebuildCandidateButtons()
        {
            ClearButtons(_candidateButtons);

            if (GameManager.Instance == null || candidateListRoot == null)
                return;

            if (!GameManager.Instance.CanUseShopAction(DieDiceDie.Shop.ShopAction.SpecialPencil) || _selectedSlotIndex < 0)
                return;

            IReadOnlyList<YachtPointEnum> offers = GameManager.Instance.PencilOffers;
            for (int i = 0; i < offers.Count; i++)
            {
                YachtPointEnum category = offers[i];
                CreateActionButton(
                    candidateListRoot,
                    $"Candidate_{category}",
                    YachtScoreRules.GetDisplayName(category),
                    new Vector2(0f, 150f - i * (ButtonHeight + RowSpacing)),
                    true,
                    () => ApplyReplacement(category));
            }
        }

        void SelectSlot(int slotIndex)
        {
            if (GameManager.Instance == null || !GameManager.Instance.CanUseShopAction(DieDiceDie.Shop.ShopAction.SpecialPencil))
                return;

            _selectedSlotIndex = slotIndex;
            RefreshView();
        }

        void ApplyReplacement(YachtPointEnum newType)
        {
            if (GameManager.Instance == null || _selectedSlotIndex < 0)
                return;

            if (!GameManager.Instance.TryReplaceYachtPointType(_selectedSlotIndex, newType))
                return;

            ShopPanel.CloseAfterSubShopSelection();
        }

        void CreateActionButton(
            RectTransform parent,
            string objectName,
            string label,
            Vector2 anchoredPosition,
            bool interactable,
            Action onClick)
        {
            var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);

            var rect = buttonObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
            rect.anchoredPosition = anchoredPosition;

            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.92f);

            var button = buttonObject.GetComponent<Button>();
            button.interactable = interactable;
            button.onClick.AddListener(() => onClick());

            TMP_Text text = CreateText("Label", rect, Vector2.zero, rect.sizeDelta, 18);
            text.text = label;
            text.color = Color.black;

            if (parent == slotListRoot)
                _slotButtons.Add(buttonObject);
            else
                _candidateButtons.Add(buttonObject);
        }

        static RectTransform CreateSectionRoot(string name, RectTransform parent, Vector2 anchoredPosition)
        {
            var rootObject = new GameObject(name, typeof(RectTransform));
            rootObject.transform.SetParent(parent, false);

            var rect = rootObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(ButtonWidth, 420f);
            rect.anchoredPosition = anchoredPosition;
            return rect;
        }

        static TMP_Text CreateText(
            string name,
            RectTransform parent,
            Vector2 anchoredPosition,
            Vector2 size,
            int fontSize)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            var rect = textObject.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;

            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            return text;
        }

        static void ClearButtons(List<GameObject> buttons)
        {
            for (int i = buttons.Count - 1; i >= 0; i--)
            {
                GameObject button = buttons[i];
                if (button != null)
                    Destroy(button);
            }

            buttons.Clear();
        }
    }
}
