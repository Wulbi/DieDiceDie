using System;
using System.Collections.Generic;
using DieDiceDie.Dice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie
{
    public class DiceShopPanel : BasePanel
    {
        const float DiceButtonWidth = 180f;
        const float DiceButtonHeight = 40f;
        const float DiceRowSpacing = 8f;

        [SerializeField] GameObject buttonPanel;
        [SerializeField] GameObject dicePanel;
        [SerializeField] Button rerollButton;
        [SerializeField] Button diceButton;

        TMP_Text _diceStatusText;
        RectTransform _dieListRoot;
        RectTransform _faceListRoot;
        RectTransform _valueListRoot;
        bool _diceUiBuilt;
        int _selectedDieIndex = -1;
        int _selectedFaceIndex = -1;
        readonly List<GameObject> _dieButtons = new();
        readonly List<GameObject> _faceButtons = new();
        readonly List<GameObject> _valueButtons = new();

        public override UIPanelType TypeOfPanel => UIPanelType.DICE_SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
            ShowButtonSelection();
            RefreshRerollButton();
        }

        public override void OnExit()
        {
            gameObject.SetActive(false);
        }

        public override void OnClose()
        {
            UIManager.Instance.ClosePanel(UIPanelType.DICE_SHOP_PANEL);
        }

        void Awake()
        {
            EnsureButtonRaycasts(rerollButton);
            EnsureButtonRaycasts(diceButton);
        }

        void OnEnable()
        {
            BindButtons();
            RefreshRerollButton();
        }

        void OnDisable()
        {
            UnbindButtons();
        }

        void BindButtons()
        {
            if (rerollButton != null)
            {
                rerollButton.onClick.RemoveListener(OnRerollButtonClicked);
                rerollButton.onClick.AddListener(OnRerollButtonClicked);
            }

            if (diceButton != null)
            {
                diceButton.onClick.RemoveListener(OnDiceButtonClicked);
                diceButton.onClick.AddListener(OnDiceButtonClicked);
            }
        }

        void UnbindButtons()
        {
            if (rerollButton != null)
                rerollButton.onClick.RemoveListener(OnRerollButtonClicked);

            if (diceButton != null)
                diceButton.onClick.RemoveListener(OnDiceButtonClicked);
        }

        void OnRerollButtonClicked()
        {
            if (GameManager.Instance == null || !GameManager.Instance.TryPurchaseRerollUpgrade())
                return;

            UIManager.Instance.ClosePanel(UIPanelType.DICE_SHOP_PANEL);
        }

        void OnDiceButtonClicked()
        {
            if (buttonPanel != null)
                buttonPanel.SetActive(false);

            if (dicePanel != null)
                dicePanel.SetActive(true);

            _selectedDieIndex = -1;
            _selectedFaceIndex = -1;
            RefreshDicePanelView();
        }

        void ShowButtonSelection()
        {
            if (buttonPanel != null)
                buttonPanel.SetActive(true);

            if (dicePanel != null)
                dicePanel.SetActive(false);
        }

        void RefreshRerollButton()
        {
            if (rerollButton == null || GameManager.Instance == null)
                return;

            rerollButton.interactable = GameManager.Instance.CanPurchaseRerollUpgrade;
        }

        void RefreshDicePanelView()
        {
            EnsureDicePanelUi();
            RefreshDiceStatus();
            RebuildDieButtons();
            RebuildFaceButtons();
            RebuildValueButtons();
        }

        void EnsureDicePanelUi()
        {
            if (_diceUiBuilt || dicePanel == null)
                return;

            var panelRect = dicePanel.transform as RectTransform;
            if (panelRect == null)
                return;

            _diceStatusText = CreateDiceText(
                "StatusText",
                panelRect,
                new Vector2(0f, 240f),
                new Vector2(720f, 48f),
                22,
                Color.black);
            _diceStatusText.alignment = TextAlignmentOptions.Center;

            _dieListRoot = CreateDiceSectionRoot("DieListRoot", panelRect, new Vector2(-320f, -20f));
            CreateDiceText("DieHeader", _dieListRoot, new Vector2(0f, 190f), new Vector2(DiceButtonWidth, 32f), 18, Color.black).text =
                "Die";

            _faceListRoot = CreateDiceSectionRoot("FaceListRoot", panelRect, new Vector2(0f, -20f));
            CreateDiceText("FaceHeader", _faceListRoot, new Vector2(0f, 190f), new Vector2(DiceButtonWidth, 32f), 18, Color.black).text =
                "Face";

            _valueListRoot = CreateDiceSectionRoot("ValueListRoot", panelRect, new Vector2(320f, -20f));
            CreateDiceText("ValueHeader", _valueListRoot, new Vector2(0f, 190f), new Vector2(DiceButtonWidth, 32f), 18, Color.black).text =
                "Value";

            _diceUiBuilt = true;
        }

        void RefreshDiceStatus()
        {
            if (_diceStatusText == null)
                return;

            if (GameManager.Instance == null || GameManager.Instance.TemplateDieCount == 0)
            {
                _diceStatusText.text = "No dice available. Assign template dice on GameManager.";
                _selectedDieIndex = -1;
                _selectedFaceIndex = -1;
                return;
            }

            if (_selectedDieIndex < 0)
            {
                _diceStatusText.text = "Select a die, then a face, then a value (1-6).";
                return;
            }

            if (_selectedFaceIndex < 0)
            {
                _diceStatusText.text = $"Die {_selectedDieIndex + 1}: select a face.";
                return;
            }

            _diceStatusText.text = $"Die {_selectedDieIndex + 1}, Face {_selectedFaceIndex + 1}: pick a value.";
        }

        void RebuildDieButtons()
        {
            ClearDiceButtons(_dieButtons);

            if (GameManager.Instance == null || _dieListRoot == null)
                return;

            int dieCount = GameManager.Instance.TemplateDieCount;
            if (_selectedDieIndex >= dieCount)
                _selectedDieIndex = -1;

            for (int i = 0; i < dieCount; i++)
            {
                int dieIndex = i;
                bool selected = dieIndex == _selectedDieIndex;
                CreateDiceActionButton(
                    _dieListRoot,
                    $"DieButton_{i}",
                    selected ? $"Die {i + 1} *" : $"Die {i + 1}",
                    new Vector2(0f, 150f - i * (DiceButtonHeight + DiceRowSpacing)),
                    true,
                    () => SelectDie(dieIndex),
                    _dieButtons);
            }
        }

        void RebuildFaceButtons()
        {
            ClearDiceButtons(_faceButtons);

            if (GameManager.Instance == null || _faceListRoot == null || _selectedDieIndex < 0)
                return;

            Die die = GameManager.Instance.GetTemplateDie(_selectedDieIndex);
            if (die == null)
                return;

            int faceCount = die.FaceCount;
            if (_selectedFaceIndex >= faceCount)
                _selectedFaceIndex = -1;

            for (int i = 0; i < faceCount; i++)
            {
                int faceIndex = i;
                int faceValue = die.GetFaceValue(i);
                bool selected = faceIndex == _selectedFaceIndex;
                string label = selected
                    ? $"Face {i + 1}: {faceValue} *"
                    : $"Face {i + 1}: {faceValue}";

                CreateDiceActionButton(
                    _faceListRoot,
                    $"FaceButton_{i}",
                    label,
                    new Vector2(0f, 150f - i * (DiceButtonHeight + DiceRowSpacing)),
                    true,
                    () => SelectFace(faceIndex),
                    _faceButtons);
            }
        }

        void RebuildValueButtons()
        {
            ClearDiceButtons(_valueButtons);

            if (_valueListRoot == null)
                return;

            bool canApply = GameManager.Instance != null
                && _selectedDieIndex >= 0
                && _selectedFaceIndex >= 0;

            for (int value = 1; value <= 6; value++)
            {
                int faceValue = value;
                CreateDiceActionButton(
                    _valueListRoot,
                    $"ValueButton_{value}",
                    value.ToString(),
                    new Vector2(0f, 150f - (value - 1) * (DiceButtonHeight + DiceRowSpacing)),
                    canApply,
                    () => ApplyFaceValue(faceValue),
                    _valueButtons);
            }
        }

        void SelectDie(int dieIndex)
        {
            _selectedDieIndex = dieIndex;
            _selectedFaceIndex = -1;
            RefreshDicePanelView();
        }

        void SelectFace(int faceIndex)
        {
            _selectedFaceIndex = faceIndex;
            RefreshDicePanelView();
        }

        void ApplyFaceValue(int value)
        {
            if (GameManager.Instance == null
                || _selectedDieIndex < 0
                || _selectedFaceIndex < 0)
            {
                return;
            }

            if (!GameManager.Instance.TrySetTemplateDieFaceValue(_selectedDieIndex, _selectedFaceIndex, value))
                return;

            UIManager.Instance.ClosePanel(UIPanelType.DICE_SHOP_PANEL);
        }

        void CreateDiceActionButton(
            RectTransform parent,
            string objectName,
            string label,
            Vector2 anchoredPosition,
            bool interactable,
            Action onClick,
            List<GameObject> pool)
        {
            var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);

            var rect = buttonObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(DiceButtonWidth, DiceButtonHeight);
            rect.anchoredPosition = anchoredPosition;

            var image = buttonObject.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.92f);

            var button = buttonObject.GetComponent<Button>();
            button.interactable = interactable;
            button.onClick.AddListener(() => onClick());

            TMP_Text text = CreateDiceText("Label", rect, Vector2.zero, rect.sizeDelta, 18, Color.black);
            text.text = label;
            text.raycastTarget = false;

            pool.Add(buttonObject);
        }

        static RectTransform CreateDiceSectionRoot(string name, RectTransform parent, Vector2 anchoredPosition)
        {
            var rootObject = new GameObject(name, typeof(RectTransform));
            rootObject.transform.SetParent(parent, false);

            var rect = rootObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(DiceButtonWidth, 420f);
            rect.anchoredPosition = anchoredPosition;
            return rect;
        }

        static TMP_Text CreateDiceText(
            string name,
            RectTransform parent,
            Vector2 anchoredPosition,
            Vector2 size,
            int fontSize,
            Color color)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            var rect = textObject.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;

            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        static void ClearDiceButtons(List<GameObject> buttons)
        {
            for (int i = buttons.Count - 1; i >= 0; i--)
            {
                GameObject button = buttons[i];
                if (button != null)
                    Destroy(button);
            }

            buttons.Clear();
        }

        static void EnsureButtonRaycasts(Button button)
        {
            if (button == null)
                return;

            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
                label.raycastTarget = false;
        }
    }

    public class StickerShopPanel : BasePanel
    {
        public override UIPanelType TypeOfPanel => UIPanelType.STICKER_SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
        }

        public override void OnExit()
        {
            gameObject.SetActive(false);
        }

        public override void OnClose()
        {
            UIManager.Instance.ClosePanel(UIPanelType.STICKER_SHOP_PANEL);
        }
    }
}
