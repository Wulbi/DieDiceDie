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
    /// click focuses it (<see cref="ShopStage.Focus"/>). While focused, presses, drags and releases go to that machine;
    /// right click, Esc or the hub's "뒤로" button return to the overview. Nothing is accepted outside the shop phase,
    /// while the UI is paused (settings) or while Game Master dialogue blocks; a spent machine cannot be focused.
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

        ShopMachine[] _machines = Array.Empty<ShopMachine>();
        ShopMachine _hovered;
        ShopMachine _focused;
        ShopMachine _pressed;
        int _backByEscapeFrame = -1;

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
        }

        void OnDisable() => EndInteraction();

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
                ReleasePress();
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
            }

            if (_pressed != null)
            {
                if (IsLeftHeld())
                    _pressed.OnDrag(GetPointerScreenPosition());
                else
                    ReleasePress();
                return;
            }

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (_focused != null)
            {
                SetHovered(null);
                if (WasLeftClickThisFrame() && !overUi && !_focused.IsSpent)
                {
                    TryRaycast(out RaycastHit hit);
                    _pressed = _focused;
                    _focused.OnPointerDown(hit);
                }

                return;
            }

            ShopMachine target = overUi ? null : MachineUnderPointer();
            if (target != null && target.IsSpent)
                target = null;
            SetHovered(target);
            if (target != null && WasLeftClickThisFrame())
                Focus(target);
        }

        void LateUpdate()
        {
            // Esc also opens the settings in CasinoShell this frame; the Esc was ours, so close them again.
            if (_backByEscapeFrame == Time.frameCount && CasinoShell.Instance != null)
                CasinoShell.Instance.CloseSettings();

            var game = GameManager.Instance;
            if (game == null || game.Phase != GameManager.ProgressPhase.Shop)
                return;

            Camera cam = RaycastCamera;
            foreach (ShopMachine machine in _machines)
            {
                if (machine != null && machine.isActiveAndEnabled)
                    machine.RefreshLook(machine == _hovered, Time.unscaledTime, cam);
            }
        }

        /// <summary>Returns from a focused machine to the overview of all three.</summary>
        public void Back()
        {
            if (_focused == null)
                return;

            ReleasePress();
            ShopMachine machine = _focused;
            _focused = null;
            machine.OnBack();
            stage.Overview();
            FocusChanged?.Invoke();
        }

        void Focus(ShopMachine machine)
        {
            SetHovered(null);
            _focused = machine;
            stage.Focus(machine.transform);
            machine.OnFocus();
            FocusChanged?.Invoke();
        }

        void EndInteraction()
        {
            SetHovered(null);
            ReleasePress();
            if (_focused == null)
                return;

            ShopMachine machine = _focused;
            _focused = null;
            machine.OnBack();
            FocusChanged?.Invoke();
        }

        void ReleasePress()
        {
            if (_pressed == null)
                return;

            ShopMachine machine = _pressed;
            _pressed = null;
            machine.OnPointerUp();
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

        static bool IsLeftHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
            return Input.GetMouseButton(0);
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
