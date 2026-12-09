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
        // The three 3D machines open their matching selection panels; the old hub shortcuts stay hidden.
        static readonly string[] LegacySubShopButtons = { "DiceShopButton", "PencilShopButton", "StickerShop" };

        /// <summary>Top of the hub strip (viewport y); the 3D shop machines are framed above it.</summary>
        public const float BottomStripTop = 0.24f;

        [SerializeField] SimpleButton continueButton;

        const string BackButtonName = "Back";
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
            if (continueButton == null && transform.Find("NextRound") == null)
            {
                DieDiceDie.UI.CasinoUI.Button("NextRound", transform, new Vector2(0.36f, 0.12f),
                    new Vector2(0.64f, 0.23f), "", ContinueToNextLoop);
                transform.Find("NextRound").GetComponentInChildren<TMP_Text>(true)
                    ?.gameObject.AddComponent<LocalizedText>().SetKey("ui.shop.next_round");
            }

            if (transform.Find(BackButtonName) == null)
            {
                DieDiceDie.UI.CasinoUI.Button(BackButtonName, transform, Vector2.zero, Vector2.one, "",
                    BackToOverview);
                transform.Find(BackButtonName).GetComponentInChildren<TMP_Text>(true)
                    ?.gameObject.AddComponent<LocalizedText>().SetKey("ui.shop.back");
            }

            LayoutAsBottomStrip();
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
            Transform back = transform.Find(BackButtonName);
            if (back != null)
            {
                back.gameObject.SetActive(focused);
                // The theme pass colors labels of inactive buttons as plain paper text; give it button text again.
                var label = back.GetComponentInChildren<TMP_Text>(true);
                if (focused && label != null)
                    label.color = DieDiceDie.UI.CasinoTheme.Text;
            }
            SetAnchors(back, 0.08f, 0.1f, 0.49f, 0.58f);
            SetAnchors(continueButton != null ? continueButton.transform : transform.Find("NextRound"),
                focused ? 0.51f : 0.2f, 0.1f, focused ? 0.92f : 0.8f, 0.58f);
        }

        // The shop machines on the table are the shop now: the hub shrinks to a strip along the bottom edge with the
        // credits and "다음 라운드"; the old 2D sub-shop buttons stay hidden. Without the old
        // credit offer cards (removed 2026-12-07) the strip is a centered card instead of the full width.
        void LayoutAsBottomStrip()
        {
            SetAnchors(transform, 0.3f, 0f, 0.7f, BottomStripTop);
            foreach (string buttonName in LegacySubShopButtons)
            {
                Transform button = transform.Find(buttonName);
                if (button != null)
                    button.gameObject.SetActive(false);
            }

            SetAnchors(transform.Find("Run Credits"), 0.05f, 0.64f, 0.95f, 0.92f);
            backShown = null;
            LayoutBackButton();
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

            if (continueButton != null)
                continueButton.OnClick += ContinueToNextLoop;
        }

        void OnDisable()
        {
            Localization.Changed -= OnLanguageChanged;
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
                growthView = new GrowthShopView(transform, font);
            }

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
