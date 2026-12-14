using System.Collections;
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
    /// The run's opening beat starts from the title pose and glides to the dialogue pose (<see cref="GlideHome"/>)
    /// instead of cutting; the beat still ends with a cut to the duel.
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
        // The title panel closes (ExitTitle) just before the opening beat enters, in the same frame.
        int titleExitFrame = -1;
        Vector3 titleExitPosition;
        bool cameraObjectWasActive;
        bool cameraWasEnabled;
        float cameraDepthBefore;
        Camera overrideBefore;
        Vector3 homePosition;
        Quaternion homeRotation;
        float homeFieldOfView;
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
                titleExitFrame = Time.frameCount;
                titleExitPosition = dialogueCamera.transform.position;
                dialogueCamera.transform.position = titlePositionBefore;
                dialogueCamera.depth = titleDepthBefore;
                dialogueCamera.enabled = titleCameraWasEnabled;
                dialogueCamera.gameObject.SetActive(titleObjectWasActive);
            }
            NullCameraTarget.Override = titleOverrideBefore;
            titleOverrideBefore = null;
        }

        /// <param name="keepTitlePose">Start the beat where the title left the camera; <see cref="GlideHome"/> then
        /// brings it to the dialogue pose. Without a title before it, the beat starts at the dialogue pose.</param>
        public void Enter(bool keepTitlePose = false)
        {
            if (active)
                return;
            // A beat that starts from the title takes the camera back to its own pose first.
            ExitTitle();
            bool fromTitle = keepTitlePose && dialogueCamera != null && titleExitFrame == Time.frameCount;
            Vector3 titlePosition = titleExitPosition;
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
            homePosition = dialogueCamera.transform.position;
            homeRotation = dialogueCamera.transform.rotation;
            homeFieldOfView = dialogueCamera.fieldOfView;
            var main = Camera.main;
            if (main != null && main != dialogueCamera && dialogueCamera.depth <= main.depth)
                dialogueCamera.depth = main.depth + 1f;
            if (fromTitle)
                dialogueCamera.transform.position = titlePosition;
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
                // A glide may have left the camera anywhere; the next beat finds it at the dialogue pose again.
                dialogueCamera.transform.SetPositionAndRotation(homePosition, homeRotation);
                dialogueCamera.fieldOfView = homeFieldOfView;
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

        /// <summary>Moves the camera of a running beat to the dialogue pose (scaled time; at once when 0 seconds).</summary>
        public IEnumerator GlideHome(float seconds)
        {
            if (!active || dialogueCamera == null)
                yield break;
            yield return Glide(homePosition, homeRotation, homeFieldOfView, seconds);
        }

        IEnumerator Glide(Vector3 position, Quaternion rotation, float fieldOfView, float seconds)
        {
            Transform t = dialogueCamera.transform;
            Vector3 fromPosition = t.position;
            Quaternion fromRotation = t.rotation;
            float fromFieldOfView = dialogueCamera.fieldOfView;
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.deltaTime)
            {
                // The beat can end under a running glide (the director was disabled): leave the camera to Exit.
                if (!active || dialogueCamera == null)
                    yield break;
                float k = Mathf.SmoothStep(0f, 1f, elapsed / seconds);
                t.SetPositionAndRotation(Vector3.Lerp(fromPosition, position, k), Quaternion.Slerp(fromRotation, rotation, k));
                dialogueCamera.fieldOfView = Mathf.Lerp(fromFieldOfView, fieldOfView, k);
                yield return null;
            }
            if (!active || dialogueCamera == null)
                yield break;
            t.SetPositionAndRotation(position, rotation);
            dialogueCamera.fieldOfView = fieldOfView;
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
