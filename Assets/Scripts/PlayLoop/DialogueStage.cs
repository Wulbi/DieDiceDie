using DieDiceDie.Characters;
using UnityEngine;

namespace DieDiceDie.PlayLoop
{
    /// <summary>
    /// Stage for a dialogue beat: shows Null through the dialogue camera (drawn over the Main Camera, which is never
    /// moved), points Null's censor box at that camera, starts Null's Talk motion once, and hides the panel UI
    /// (duel HUD, both scorecards, shop panels) so only the dialogue card and the settings button stay on screen.
    /// Exit puts everything back exactly as Enter found it. The play loop director calls Enter/Exit.
    /// The title screen borrows the same camera as its backdrop (EnterTitle/ExitTitle): Null behind the table, the
    /// camera a step to the left so the menu has the left of the screen; no Talk motion and the HUD is left alone.
    /// </summary>
    public sealed class DialogueStage : MonoBehaviour
    {
        static readonly int TalkTrigger = Animator.StringToHash("Talk");
        static readonly int TalkVariant = Animator.StringToHash("TalkVariant");

        [SerializeField] Camera dialogueCamera;
        [SerializeField] Animator nullAnimator;

        /// <summary>How far the dialogue camera moves for the title: left, so Null stands right of the menu.</summary>
        public static readonly Vector3 TitleOffset = new Vector3(-3.6f, 0f, 0f);

        bool active;
        bool title;
        Vector3 titlePositionBefore;
        bool titleObjectWasActive;
        bool titleCameraWasEnabled;
        float titleDepthBefore;
        Camera titleOverrideBefore;
        bool cameraObjectWasActive;
        bool cameraWasEnabled;
        float cameraDepthBefore;
        Camera overrideBefore;
        CanvasGroup hudGroup;
        float hudAlphaBefore;
        bool hudInteractableBefore;
        bool hudBlocksRaycastsBefore;

        public bool IsActive => active;
        public bool IsTitle => title;

        /// <summary>Shows the table and Null behind the title menu. False (and nothing changes) without a camera.</summary>
        public bool EnterTitle()
        {
            if (title)
                return true;
            if (active || dialogueCamera == null)
                return false;
            title = true;

            var cameraObject = dialogueCamera.gameObject;
            titleObjectWasActive = cameraObject.activeSelf;
            titleCameraWasEnabled = dialogueCamera.enabled;
            titleDepthBefore = dialogueCamera.depth;
            titlePositionBefore = dialogueCamera.transform.position;
            var main = Camera.main;
            if (main != null && main != dialogueCamera && dialogueCamera.depth <= main.depth)
                dialogueCamera.depth = main.depth + 1f;
            dialogueCamera.transform.position = titlePositionBefore + TitleOffset;
            dialogueCamera.enabled = true;
            cameraObject.SetActive(true);

            titleOverrideBefore = NullCameraTarget.Override;
            NullCameraTarget.Override = dialogueCamera;
            return true;
        }

        public void ExitTitle()
        {
            if (!title)
                return;
            title = false;

            if (dialogueCamera != null)
            {
                dialogueCamera.transform.position = titlePositionBefore;
                dialogueCamera.depth = titleDepthBefore;
                dialogueCamera.enabled = titleCameraWasEnabled;
                dialogueCamera.gameObject.SetActive(titleObjectWasActive);
            }
            NullCameraTarget.Override = titleOverrideBefore;
            titleOverrideBefore = null;
        }

        public void Enter()
        {
            if (active)
                return;
            // A beat that starts from the title takes the camera back to its own pose first.
            ExitTitle();
            if (dialogueCamera == null)
            {
                Debug.LogError("[DialogueStage] No dialogue camera assigned.", this);
                return;
            }
            active = true;

            var cameraObject = dialogueCamera.gameObject;
            cameraObjectWasActive = cameraObject.activeSelf;
            cameraWasEnabled = dialogueCamera.enabled;
            cameraDepthBefore = dialogueCamera.depth;
            var main = Camera.main;
            if (main != null && main != dialogueCamera && dialogueCamera.depth <= main.depth)
                dialogueCamera.depth = main.depth + 1f;
            dialogueCamera.enabled = true;
            cameraObject.SetActive(true);

            overrideBefore = NullCameraTarget.Override;
            NullCameraTarget.Override = dialogueCamera;

            if (nullAnimator != null && nullAnimator.isActiveAndEnabled)
            {
                nullAnimator.SetInteger(TalkVariant, 0);
                nullAnimator.SetTrigger(TalkTrigger);
            }

            HideHud();
        }

        public void Exit()
        {
            if (!active)
                return;
            active = false;

            if (dialogueCamera != null)
            {
                dialogueCamera.depth = cameraDepthBefore;
                dialogueCamera.enabled = cameraWasEnabled;
                dialogueCamera.gameObject.SetActive(cameraObjectWasActive);
            }

            NullCameraTarget.Override = overrideBefore;
            overrideBefore = null;

            if (nullAnimator != null && nullAnimator.isActiveAndEnabled)
                nullAnimator.ResetTrigger(TalkTrigger);

            RestoreHud();
        }

        void OnDisable()
        {
            ExitTitle();
            Exit();
        }

        // The panels (GamePanel, YachtPaperPanel, GameMasterScorePanel, shop panels) all live under PanelRoot,
        // which UIManager instantiates them into. The dialogue card and the settings shell are its siblings, so a
        // CanvasGroup on the panel root hides exactly the panels. Panels keep their active state, so UIManager's
        // stack and IsPanelOpen are untouched and panels opened during the beat show up on Exit.
        void HideHud()
        {
            hudGroup = null;
            var root = PanelRoot();
            if (root == null)
            {
                Debug.LogWarning("[DialogueStage] Panel root not found; the HUD stays visible.", this);
                return;
            }
            hudGroup = root.GetComponent<CanvasGroup>();
            if (hudGroup == null)
                hudGroup = root.gameObject.AddComponent<CanvasGroup>();
            hudAlphaBefore = hudGroup.alpha;
            hudInteractableBefore = hudGroup.interactable;
            hudBlocksRaycastsBefore = hudGroup.blocksRaycasts;
            hudGroup.alpha = 0f;
            hudGroup.interactable = false;
            hudGroup.blocksRaycasts = false;
        }

        void RestoreHud()
        {
            if (hudGroup == null)
                return;
            hudGroup.alpha = hudAlphaBefore;
            hudGroup.interactable = hudInteractableBefore;
            hudGroup.blocksRaycasts = hudBlocksRaycastsBefore;
            hudGroup = null;
        }

        // Same lookup as UIManager.CanvasTransform, minus its fallback to the canvas itself (which also holds the
        // dialogue card and the settings button: hiding it would hide those too). CasinoShell builds PanelRoot.
        static Transform PanelRoot()
        {
            var canvas = GameObject.Find("UI Canvas");
            return canvas != null ? canvas.transform.Find("PanelRoot") : null;
        }
    }
}
