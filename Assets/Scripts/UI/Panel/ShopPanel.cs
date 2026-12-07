using System;
using System.Collections.Generic;
using DieDiceDie.Growth;
using DieDiceDie.Shop;
using TMPro;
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
        GrowthShopView growthView;
        RunGrowthState growthState;
        ShopVisitState visitState;

        public override UIPanelType TypeOfPanel => UIPanelType.SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.PANEL;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
            if (continueButton == null && transform.Find("NextRound") == null)
            {
                DieDiceDie.UI.CasinoUI.Button("NextRound", transform, new Vector2(0.36f, 0.12f),
                    new Vector2(0.64f, 0.23f), "다음 라운드", ContinueToNextLoop);
            }
        }

        public override void OnExit()
        {
            gameObject.SetActive(false);
        }

        void OnEnable()
        {
            BindShopButtons();
            BindGrowthOffers();
            BindVisitState();

            if (continueButton != null)
                continueButton.OnClick += ContinueToNextLoop;
        }

        void OnDisable()
        {
            UnbindShopButtons();
            if (visitState != null)
            {
                visitState.Changed -= RefreshShopButtons;
                visitState = null;
            }

            if (growthState != null)
            {
                growthState.Changed -= RefreshGrowthOffers;
                growthState = null;
            }

            if (continueButton != null)
                continueButton.OnClick -= ContinueToNextLoop;
        }

        void BindGrowthOffers()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;

            if (growthView == null)
            {
                var font = GetComponentInChildren<TMP_Text>(true)?.font;
                growthView = new GrowthShopView(transform, font,
                    () => GameManager.Instance?.TryBuyScorePerk(),
                    () => GameManager.Instance?.TryBuyRerollToken(),
                    game.StickerTuning.allFlatBonus);
            }

            growthState = game.Growth;
            growthState.Changed += RefreshGrowthOffers;
            RefreshGrowthOffers();
        }

        void RefreshGrowthOffers() => growthView.Refresh(growthState);

        void BindVisitState()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;

            visitState = game.ShopVisit;
            visitState.Changed += RefreshShopButtons;
            RefreshShopButtons();
        }

        // Greys out a sub-shop once every action it offers has been used this visit.
        void RefreshShopButtons()
        {
            if (visitState == null)
                return;

            SetShopButtonInteractable("DiceShopButton", !visitState.IsUsed(ShopAction.Gacha));
            SetShopButtonInteractable("PencilShopButton", !visitState.IsUsed(ShopAction.NumberPencil)
                || !visitState.IsUsed(ShopAction.SpecialPencil) || !visitState.IsUsed(ShopAction.FacePencil));
        }

        void SetShopButtonInteractable(string buttonName, bool interactable)
        {
            // Through SimpleButton: its OnEnable re-applies its own flag to the Button.
            Transform buttonTransform = transform.Find(buttonName);
            if (buttonTransform != null && buttonTransform.TryGetComponent(out SimpleButton button))
                button.SetInteractable(interactable);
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

        /// <summary>Closes a dice or pencil sub-shop and shows the shop hub again; never starts the next round.</summary>
        public static void ReturnFromSubShop(UIPanelType subPanel)
        {
            UIManager.Instance.ClosePanel(subPanel);
            var game = GameManager.Instance;
            if (game != null && game.Phase == GameManager.ProgressPhase.Shop
                && !UIManager.Instance.IsPanelOpen(UIPanelType.SHOP_PANEL))
                UIManager.Instance.PushPanel(UIPanelType.SHOP_PANEL);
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
