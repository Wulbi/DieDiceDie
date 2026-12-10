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
        /// <summary>Top of the hub strip (viewport y); the 3D shop machines are framed above it.</summary>
        public const float BottomStripTop = 0.24f;

        // The shop machines on the table are the shop: this hub is a strip along the bottom edge with the credits,
        // "다음 라운드" and, while a machine is focused, "뒤로" (all laid out in the prefab).
        [SerializeField] UnityEngine.UI.Button continueButton;
        [SerializeField] UnityEngine.UI.Button backButton;
        [SerializeField] TMP_Text creditsLabel;

        ShopInteraction shopInteraction;
        bool? backShown;

        GrowthShopView growthView;
        RunGrowthState growthState;
        CanvasGroup interactionGroup;
        static int subShopClosedFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetInputGuard() => subShopClosedFrame = -1;

        public static void SuppressFinishForCurrentFrame() => subShopClosedFrame = Time.frameCount;

        public static bool IsSubShopOpen => UIManager.Instance.IsPanelOpen(UIPanelType.DICE_SHOP_PANEL)
            || UIManager.Instance.IsPanelOpen(UIPanelType.PENCIL_SHOP_PANEL)
            || UIManager.Instance.IsPanelOpen(UIPanelType.STICKER_SHOP_PANEL);

        public override UIPanelType TypeOfPanel => UIPanelType.SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.PANEL;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
            backShown = null;
            LayoutBackButton();
        }

        void Awake()
        {
            continueButton.onClick.AddListener(ContinueToNextLoop);
            backButton.onClick.AddListener(BackToOverview);
        }

        void BackToOverview()
        {
            if (FindShopInteraction() != null)
                shopInteraction.Back();
        }

        ShopInteraction FindShopInteraction()
        {
            if (shopInteraction == null)
                shopInteraction = FindAnyObjectByType<ShopInteraction>();
            return shopInteraction;
        }

        // "뒤로" shows only while a machine is focused; it takes the left half of the "다음 라운드" row.
        void LayoutBackButton()
        {
            ShopInteraction interaction = FindShopInteraction();
            bool focused = interaction != null && interaction.IsFocused;
            if (backShown == focused)
                return;

            backShown = focused;
            backButton.gameObject.SetActive(focused);
            // The theme pass colors labels of inactive buttons as plain paper text; give it button text again.
            var label = backButton.GetComponentInChildren<TMP_Text>(true);
            if (focused && label != null)
                label.color = DieDiceDie.UI.CasinoTheme.Text;
            SetAnchors(continueButton.transform, focused ? 0.51f : 0.2f, 0.1f, focused ? 0.92f : 0.8f, 0.58f);
        }

        static void SetAnchors(Transform target, float minX, float minY, float maxX, float maxY)
        {
            if (target is not RectTransform rect)
                return;

            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public override void OnExit()
        {
            gameObject.SetActive(false);
        }

        void OnEnable()
        {
            BindGrowthOffers();
            Localization.Changed += OnLanguageChanged;
        }

        void OnDisable()
        {
            Localization.Changed -= OnLanguageChanged;
            if (growthState != null)
            {
                growthState.Changed -= RefreshGrowthOffers;
                growthState = null;
            }
        }

        void BindGrowthOffers()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;

            if (growthView == null)
                growthView = new GrowthShopView(creditsLabel);

            growthState = game.Growth;
            growthState.Changed += RefreshGrowthOffers;
            RefreshGrowthOffers();
        }

        void RefreshGrowthOffers() => growthView.Refresh(growthState);

        void OnLanguageChanged() => growthView?.Redraw();

        void Update()
        {
            LayoutBackButton();
            if (interactionGroup == null)
            {
                interactionGroup = GetComponent<CanvasGroup>();
                if (interactionGroup == null)
                    interactionGroup = gameObject.AddComponent<CanvasGroup>();
            }
            bool subShopOpen = IsSubShopOpen;
            interactionGroup.interactable = !subShopOpen;
            interactionGroup.blocksRaycasts = !subShopOpen;
            if (subShopOpen || subShopClosedFrame == Time.frameCount)
                return;
            if (!WasContinuePressedThisFrame())
                return;

            ContinueToNextLoop();
        }

        void ContinueToNextLoop()
        {
            if (GameManager.Instance == null || IsSubShopOpen || subShopClosedFrame == Time.frameCount)
                return;

            GameManager.Instance.FinishShop();
        }

        /// <summary>Closes a selection panel and returns the camera to the shop overview without ending the visit.</summary>
        public static void ReturnFromSubShop(UIPanelType subPanel)
        {
            SuppressFinishForCurrentFrame();
            UIManager.Instance.ClosePanel(subPanel);
            FindAnyObjectByType<ShopInteraction>()?.Back();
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
