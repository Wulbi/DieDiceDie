using System;
using DieDiceDie.Dialogue;
using DieDiceDie.UI;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DieDiceDie.Shop
{
    /// <summary>
    /// Mouse input for the shop machines. In the overview, the machine under the cursor is highlighted and a left
    /// click focuses it (<see cref="ShopStage.Focus"/>) and opens its selection panel. The panel owns all choices;
    /// right click, Esc or the hub's "뒤로" button return to the overview. Nothing is accepted outside the shop phase,
    /// while the UI is paused (settings) or while Game Master dialogue blocks; a spent machine cannot be focused.
    /// A spot light shines on the hovered machine (and stays on it while it is focused); it fades out, moves and
    /// fades back in when the target changes, and is off when nothing is hovered.
    /// </summary>
    // Before CasinoShell, so an Esc that goes back is seen while the game is not yet paused (see LateUpdate).
    [DefaultExecutionOrder(-50)]
    public class ShopInteraction : MonoBehaviour
    {
        const float RaycastDistance = 200f;

        [SerializeField] ShopStage stage;
        [Tooltip("Camera to raycast from; Camera.main when empty.")]
        [SerializeField] Camera raycastCamera;
        [SerializeField] LayerMask raycastMask = Physics.DefaultRaycastLayers;
        [Tooltip("Spot light aimed at the hovered machine; its intensity in the scene is the full brightness.")]
        [SerializeField] Light hoverSpot;
        [SerializeField] float hoverSpotHeight = 20f;
        [SerializeField] float hoverSpotFadeSeconds = 0.2f;

        ShopMachine[] _machines = Array.Empty<ShopMachine>();
        ShopMachine _hovered;
        ShopMachine _focused;
        UIPanelType _focusedPanel;
        RectTransform _modalBlocker;
        int _backByEscapeFrame = -1;
        float _spotFullIntensity;
        float _spotLevel;
        ShopMachine _spotMachine;

        /// <summary>The machine the camera is on, or null in the overview.</summary>
        public ShopMachine Focused => _focused;
        public bool IsFocused => _focused != null;
        public ShopMachine Hovered => _hovered;
        /// <summary>Raised when a machine is focused or the view returns to the overview.</summary>
        public event Action FocusChanged;

        Camera RaycastCamera => raycastCamera != null ? raycastCamera : Camera.main;

        void Awake()
        {
            if (stage == null)
                stage = GetComponent<ShopStage>();
            if (stage != null)
                _machines = stage.GetComponentsInChildren<ShopMachine>(true);
            if (hoverSpot != null)
            {
                _spotFullIntensity = hoverSpot.intensity;
                hoverSpot.enabled = false;
            }
        }

        void OnDisable()
        {
            EndInteraction();
            SetSpotLevel(0f);
            _spotMachine = null;
        }

        void Update()
        {
            var game = GameManager.Instance;
            if (game == null || !game.HasStarted || game.Phase != GameManager.ProgressPhase.Shop || stage == null)
            {
                // Left the shop: ShopStage takes the camera home; just drop our state.
                EndInteraction();
                return;
            }

            if (game.IsUiPaused || GameMasterDialogue.IsBlocking)
            {
                SetHovered(null);
                return;
            }

            if (_focused != null)
            {
                bool escape = WasEscapePressedThisFrame();
                if (escape || WasRightClickThisFrame())
                {
                    if (escape)
                        _backByEscapeFrame = Time.frameCount;
                    Back();
                    return;
                }
                if (!UIManager.Instance.IsPanelOpen(_focusedPanel))
                    Back();
                return;
            }

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (ShopPanel.IsSubShopOpen)
                return;

            ShopMachine target = overUi ? null : MachineUnderPointer();
            if (target != null && target.IsSpent)
                target = null;
            SetHovered(target);
            if (target != null && WasLeftClickThisFrame())
                TryOpen(target);
        }

        void LateUpdate()
        {
            // Esc also opens the settings in CasinoShell this frame; the Esc was ours, so close them again.
            if (_backByEscapeFrame == Time.frameCount && CasinoShell.Instance != null)
                CasinoShell.Instance.CloseSettings();

            var game = GameManager.Instance;
            bool inShop = game != null && game.Phase == GameManager.ProgressPhase.Shop;
            UpdateHoverSpot(inShop);
            if (!inShop)
                return;

            Camera cam = RaycastCamera;
            foreach (ShopMachine machine in _machines)
            {
                if (machine != null && machine.isActiveAndEnabled)
                    machine.RefreshLook(machine == _hovered, Time.unscaledTime, cam);
            }
        }

        // Fade toward the wanted machine: out, move, back in. Unscaled time, like the camera blend.
        void UpdateHoverSpot(bool inShop)
        {
            if (hoverSpot == null)
                return;

            if (!inShop)
            {
                SetSpotLevel(0f);
                _spotMachine = null;
                return;
            }

            ShopMachine wanted = _focused != null ? _focused : _hovered;
            float step = hoverSpotFadeSeconds > 0f ? Time.unscaledDeltaTime / hoverSpotFadeSeconds : 1f;
            if (wanted != _spotMachine)
            {
                SetSpotLevel(Mathf.MoveTowards(_spotLevel, 0f, step));
                if (_spotLevel > 0f)
                    return;
                _spotMachine = wanted;
            }

            if (_spotMachine != null && _spotMachine.TryGetBounds(out Bounds bounds))
            {
                hoverSpot.transform.SetPositionAndRotation(bounds.center + Vector3.up * hoverSpotHeight,
                    Quaternion.LookRotation(Vector3.down, Vector3.forward));
            }

            SetSpotLevel(Mathf.MoveTowards(_spotLevel, _spotMachine != null ? 1f : 0f, step));
        }

        void SetSpotLevel(float level)
        {
            _spotLevel = level;
            if (hoverSpot == null)
                return;

            float eased = level * level * (3f - 2f * level);
            hoverSpot.intensity = _spotFullIntensity * eased;
            hoverSpot.enabled = level > 0f;
        }

        /// <summary>Returns from a focused machine to the overview of all three.</summary>
        public void Back()
        {
            if (_focused == null)
                return;

            ShopMachine machine = _focused;
            _focused = null;
            ShopPanel.SuppressFinishForCurrentFrame();
            UIManager.Instance.ClosePanel(_focusedPanel);
            HideModalBlocker();
            machine.OnBack();
            stage.Overview();
            FocusChanged?.Invoke();
        }

        /// <summary>Opens a machine's choices without invoking its legacy 3D purchase controls.</summary>
        public bool TryOpen(ShopMachine machine)
        {
            var game = GameManager.Instance;
            if (game == null || !game.HasStarted || game.Phase != GameManager.ProgressPhase.Shop
                || game.IsUiPaused || GameMasterDialogue.IsBlocking || stage == null || machine == null
                || machine.IsSpent || _focused != null || ShopPanel.IsSubShopOpen
                || Array.IndexOf(_machines, machine) < 0 || !TryGetPanelType(machine, out var panelType))
                return false;

            SetHovered(null);
            _focused = machine;
            _focusedPanel = panelType;
            stage.Focus(machine.transform);
            ShowModalBlocker();
            UIManager.Instance.PushPanel(panelType);
            FocusChanged?.Invoke();
            return true;
        }

        public static bool TryGetPanelType(ShopMachine machine, out UIPanelType panelType)
        {
            if (machine is GachaMachine)
                panelType = UIPanelType.DICE_SHOP_PANEL;
            else if (machine is PencilSharpenerMachine)
                panelType = UIPanelType.PENCIL_SHOP_PANEL;
            else if (machine is StickerPrinterMachine)
                panelType = UIPanelType.STICKER_SHOP_PANEL;
            else
            {
                panelType = default;
                return false;
            }
            return true;
        }

        void ShowModalBlocker()
        {
            if (_modalBlocker == null)
            {
                _modalBlocker = CasinoUI.Rect("Shop UI Blocker", UIManager.Instance.CanvasTransform,
                    Vector2.zero, Vector2.one);
                var image = _modalBlocker.gameObject.AddComponent<UnityEngine.UI.Image>();
                image.color = new Color(0.025f, 0.01f, 0.015f, 0.72f);
                image.raycastTarget = true;
            }
            _modalBlocker.gameObject.SetActive(true);
            _modalBlocker.SetAsLastSibling();
        }

        void HideModalBlocker()
        {
            if (_modalBlocker != null)
                _modalBlocker.gameObject.SetActive(false);
        }

        void EndInteraction()
        {
            SetHovered(null);
            HideModalBlocker();
            if (_focused == null)
                return;

            ShopMachine machine = _focused;
            _focused = null;
            UIManager.Instance.ClosePanel(_focusedPanel);
            machine.OnBack();
            FocusChanged?.Invoke();
        }

        void SetHovered(ShopMachine machine)
        {
            if (_hovered == machine)
                return;

            // Take the highlight off at once; the next LateUpdate redraws whatever still applies (the spent look).
            if (_hovered != null)
                _hovered.ClearLook();
            _hovered = machine;
        }

        ShopMachine MachineUnderPointer()
        {
            if (!TryRaycast(out RaycastHit hit))
                return null;

            // Parts with their own colliders (the sharpener's pencils) resolve to their machine.
            ShopMachine machine = hit.collider.GetComponentInParent<ShopMachine>();
            return machine != null && Array.IndexOf(_machines, machine) >= 0 ? machine : null;
        }

        bool TryRaycast(out RaycastHit hit)
        {
            hit = default;
            Camera cam = RaycastCamera;
            if (cam == null)
                return false;

            Ray ray = cam.ScreenPointToRay(GetPointerScreenPosition());
            return Physics.Raycast(ray, out hit, RaycastDistance, raycastMask, QueryTriggerInteraction.Ignore);
        }

        static bool WasLeftClickThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        static bool WasRightClickThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(1);
#endif
        }

        static bool WasEscapePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        static Vector2 GetPointerScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
            return Input.mousePosition;
#endif
        }
    }
}
