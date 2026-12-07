using UnityEngine;

namespace DieDiceDie.Shop
{
    /// <summary>
    /// The three shop machines on the play table. They are shown only while <see cref="GameManager.Phase"/> is
    /// <see cref="GameManager.ProgressPhase.Shop"/>; on entering the shop the camera blends from its duel pose to
    /// <c>overviewPose</c>, and on leaving it blends back to the exact pose it had before. Machine controllers live
    /// under this object and find their parts by child name.
    /// </summary>
    public class ShopStage : MonoBehaviour
    {
        // Leave some air around a focused machine.
        const float FocusMargin = 1.15f;

        [SerializeField] Transform gachaAnchor;
        [SerializeField] Transform pencilAnchor;
        [SerializeField] Transform printerAnchor;
        [SerializeField] Transform overviewPose;
        [SerializeField] float blendSeconds = 0.6f;
        [Tooltip("Camera to move; Camera.main when empty.")]
        [SerializeField] Camera stageCamera;

        bool _shown;
        bool _hasHomePose;
        Pose _homePose;
        Pose _blendFrom;
        Pose _blendTo;
        float _blendElapsed;
        bool _blending;

        /// <summary>The machine that performs <paramref name="a"/>: the gacha, or the pencil sharpener for the three pencils.</summary>
        public Transform Machine(ShopAction a) => a == ShopAction.Gacha ? MachineAt(gachaAnchor) : MachineAt(pencilAnchor);

        /// <summary>The sticker printer (it has no <see cref="ShopAction"/>; it follows the sticker printer rules).</summary>
        public Transform PrinterMachine => MachineAt(printerAnchor);

        Camera StageCamera => stageCamera != null ? stageCamera : Camera.main;

        /// <summary>Blends the camera in on <paramref name="machine"/>, keeping the overview's viewing angle.</summary>
        public void Focus(Transform machine)
        {
            Camera cam = StageCamera;
            if (!_shown || machine == null || cam == null || overviewPose == null
                || !TryGetRendererBounds(machine, out Bounds bounds))
                return;

            BlendTo(FramePose(bounds.center, bounds.extents.magnitude, overviewPose.rotation, cam.fieldOfView,
                cam.aspect, DieDiceDie.ShopPanel.BottomStripTop));
        }

        /// <summary>Blends the camera back to the view of all three machines.</summary>
        public void Overview()
        {
            if (_shown && overviewPose != null)
                BlendTo(new Pose(overviewPose.position, overviewPose.rotation));
        }

        void Awake() => SetMachinesVisible(false);

        void OnDisable()
        {
            // Never leave the duel camera stranded at the shop view.
            Camera cam = StageCamera;
            if (_hasHomePose && cam != null)
                cam.transform.SetPositionAndRotation(_homePose.position, _homePose.rotation);
            _hasHomePose = false;
            _blending = false;
            _shown = false;
            SetMachinesVisible(false);
        }

        void LateUpdate()
        {
            var game = GameManager.Instance;
            bool inShop = game != null && game.Phase == GameManager.ProgressPhase.Shop;
            if (inShop != _shown)
            {
                if (inShop)
                    EnterShop();
                else
                    LeaveShop();
            }

            StepBlend();
        }

        void EnterShop()
        {
            Camera cam = StageCamera;
            if (cam == null)
                return;

            _shown = true;
            SetMachinesVisible(true);
            // Keep the pose from before the first entry if we re-enter while still blending home.
            if (!_hasHomePose)
            {
                _homePose = new Pose(cam.transform.position, cam.transform.rotation);
                _hasHomePose = true;
            }

            Overview();
        }

        void LeaveShop()
        {
            _shown = false;
            SetMachinesVisible(false);
            if (_hasHomePose)
                BlendTo(_homePose);
        }

        void BlendTo(Pose target)
        {
            Camera cam = StageCamera;
            if (cam == null)
                return;

            _blendFrom = new Pose(cam.transform.position, cam.transform.rotation);
            _blendTo = target;
            _blendElapsed = 0f;
            _blending = true;
        }

        void StepBlend()
        {
            Camera cam = StageCamera;
            if (!_blending || cam == null)
                return;

            // Unscaled, so a paused time scale cannot strand the camera half-way.
            _blendElapsed += Time.unscaledDeltaTime;
            float t = blendSeconds > 0f ? _blendElapsed / blendSeconds : 1f;
            if (t >= 1f)
            {
                _blending = false;
                cam.transform.SetPositionAndRotation(_blendTo.position, _blendTo.rotation);
                // Home reached exactly; the next entry records the duel pose again.
                if (!_shown)
                    _hasHomePose = false;
                return;
            }

            Pose pose = BlendPose(_blendFrom, _blendTo, t);
            cam.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        void SetMachinesVisible(bool visible)
        {
            SetActive(gachaAnchor, visible);
            SetActive(pencilAnchor, visible);
            SetActive(printerAnchor, visible);
        }

        static void SetActive(Transform anchor, bool active)
        {
            if (anchor != null && anchor.gameObject.activeSelf != active)
                anchor.gameObject.SetActive(active);
        }

        static Transform MachineAt(Transform anchor) =>
            anchor == null ? null : anchor.childCount > 0 ? anchor.GetChild(0) : anchor;

        static bool TryGetRendererBounds(Transform root, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!any)
                {
                    bounds = r.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            return any;
        }

        /// <summary>Smoothstep blend between two camera poses; <paramref name="t"/> is clamped to 0..1.</summary>
        public static Pose BlendPose(Pose from, Pose to, float t)
        {
            t = Mathf.Clamp01(t);
            t = t * t * (3f - 2f * t);
            return new Pose(Vector3.Lerp(from.position, to.position, t), Quaternion.Slerp(from.rotation, to.rotation, t));
        }

        /// <summary>
        /// Camera pose looking along <paramref name="rotation"/> that fits a sphere (<paramref name="center"/>,
        /// <paramref name="radius"/>) into the part of the screen above <paramref name="viewportBottom"/> (0..1).
        /// </summary>
        public static Pose FramePose(Vector3 center, float radius, Quaternion rotation, float verticalFovDegrees,
            float aspect, float viewportBottom)
        {
            float tanV = Mathf.Tan(0.5f * verticalFovDegrees * Mathf.Deg2Rad);
            float tanH = tanV * Mathf.Max(aspect, 0.01f);
            viewportBottom = Mathf.Clamp(viewportBottom, 0f, 0.9f);
            float bandHalf = 0.5f * (1f - viewportBottom);          // usable half-height, as a fraction of the screen
            float bandCenter = 0.5f * (1f + viewportBottom);        // usable band center, viewport y
            float fit = Mathf.Min(tanV * 2f * bandHalf, tanH);
            float distance = FocusMargin * radius / Mathf.Max(fit, 0.0001f);

            Vector3 forward = rotation * Vector3.forward;
            Vector3 up = rotation * Vector3.up;
            // Lower the camera so the target sits in the middle of the band, not the middle of the screen.
            float lift = (bandCenter - 0.5f) * 2f * tanV * distance;
            return new Pose(center - forward * distance - up * lift, rotation);
        }
    }
}
