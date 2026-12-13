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
        public const float BottomStripTop = 0.15f;

        // The shop machines on the table are the shop. This hub only frames them: the shop plate with the credits at
        // the top, and along the bottom the info box for the hovered machine and "다음 대결" (all laid out in the prefab).
        [SerializeField] UnityEngine.UI.Button continueButton;
        [SerializeField] DieDiceDie.UI.ShopPlateView plate;
        [Tooltip("Dims the table and blocks it while a shop window is open. It sits under the plate, so the credits stay readable.")]
        [SerializeField] GameObject scrim;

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
        }

        void Awake() => continueButton.onClick.AddListener(ContinueToNextLoop);

        public override void OnExit()
        {
            gameObject.SetActive(false);
        }

        void OnEnable()
        {
            Localization.Changed += RefreshPlate;
            var game = GameManager.Instance;
            if (game != null)
            {
                growthState = game.Growth;
                growthState.Changed += RefreshPlate;
            }
            RefreshPlate();
        }

        void OnDisable()
        {
            Localization.Changed -= RefreshPlate;
            if (growthState != null)
            {
                growthState.Changed -= RefreshPlate;
                growthState = null;
            }
        }

        void RefreshPlate() => plate.Show(growthState != null ? growthState.Credits : 0);

        void Update()
        {
            if (interactionGroup == null)
            {
                interactionGroup = GetComponent<CanvasGroup>();
                if (interactionGroup == null)
                    interactionGroup = gameObject.AddComponent<CanvasGroup>();
            }
            bool subShopOpen = IsSubShopOpen;
            if (scrim.activeSelf != subShopOpen)
                scrim.SetActive(subShopOpen);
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
