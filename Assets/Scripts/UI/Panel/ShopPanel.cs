using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DieDiceDie
{
    public class ShopPanel : BasePanel
    {
        static readonly (string ButtonName, UIPanelType PanelType)[] ShopLinks =
        {
            ("DiceShopButton", UIPanelType.DICE_SHOP_PANEL),
            ("PencilShopButton", UIPanelType.PENCIL_SHOP_PANEL),
            ("StickerShop", UIPanelType.STICKER_SHOP_PANEL),
        };

        [SerializeField] SimpleButton continueButton;

        readonly List<(SimpleButton button, Action handler)> _shopButtonHandlers = new();

        public override UIPanelType TypeOfPanel => UIPanelType.SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.PANEL;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
        }

        public override void OnExit()
        {
            gameObject.SetActive(false);
        }

        void OnEnable()
        {
            BindShopButtons();

            if (continueButton != null)
                continueButton.OnClick += ContinueToNextLoop;
        }

        void OnDisable()
        {
            UnbindShopButtons();

            if (continueButton != null)
                continueButton.OnClick -= ContinueToNextLoop;
        }

        void BindShopButtons()
        {
            UnbindShopButtons();

            foreach ((string buttonName, UIPanelType panelType) in ShopLinks)
            {
                Transform buttonTransform = transform.Find(buttonName);
                if (buttonTransform == null
                    || !buttonTransform.TryGetComponent(out SimpleButton button))
                {
                    continue;
                }

                UIPanelType targetPanel = panelType;
                void OpenPanel()
                {
                    UIManager.Instance.PushPanel(targetPanel);

                    if (targetPanel == UIPanelType.DICE_SHOP_PANEL
                        || targetPanel == UIPanelType.PENCIL_SHOP_PANEL)
                        UIManager.Instance.ClosePanel(UIPanelType.SHOP_PANEL);
                }

                button.OnClick += OpenPanel;
                _shopButtonHandlers.Add((button, OpenPanel));
            }
        }

        void UnbindShopButtons()
        {
            foreach ((SimpleButton button, Action handler) in _shopButtonHandlers)
            {
                if (button != null)
                    button.OnClick -= handler;
            }

            _shopButtonHandlers.Clear();
        }

        void Update()
        {
            if (!WasContinuePressedThisFrame())
                return;

            ContinueToNextLoop();
        }

        void ContinueToNextLoop()
        {
            if (GameManager.Instance == null)
                return;

            GameManager.Instance.StartNextLoop();
        }

        public static void CloseAfterSubShopSelection()
        {
            if (UIManager.Instance == null)
                return;

            UIManager.Instance.CloseAllShopPanels();
        }

        static bool WasContinuePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
        }
    }
}
