using UnityEngine;
using UnityEngine.Rendering;

namespace DieDiceDie.Characters
{
    /// <summary>
    /// Keeps the CENSORED box between the dealer's face and whatever camera is rendering, and moves the right-arm
    /// IK target/hint so the hand follows the box's Grip. The box is a small board held by its end: it hides the
    /// features (eyes, brows, nose, mouth) and leaves the chin and the top of the head showing; it reaches out to
    /// the dealer's right, where her right hand grips it from the front (fingers on the face of the board, thumb
    /// round the end).
    /// - Box: re-aimed in RenderPipelineManager.beginCameraRendering for every game camera, right before that camera
    ///   renders. So it faces each camera exactly, including a camera that cuts or moves after LateUpdate (e.g. a
    ///   Cinemachine brain) and a close-up camera that is neither MainCamera nor NullCameraTarget.Override.
    /// - Hand: LateUpdate aims the box at NullCameraTarget.Current (falling back to the last rendered game camera) and
    ///   puts the IK target on the Grip. The IK is evaluated during the next animation update, so the hand follows
    ///   one frame late (accepted).
    /// Distances, the face offset and the hint offset scale with the avatar (the Animator's transform), not with this
    /// object, so a Model scaled to fit a different height keeps the box on its head.
    /// </summary>
    [DefaultExecutionOrder(1000)]   // LateUpdate after ordinary scripts that move the target camera (belt-and-braces)
    public class CensorBoxAim : MonoBehaviour
    {
        public Animator animator;
        public Transform box;
        public Transform ikTarget;
        public Transform ikHint;
        [Tooltip("Face origin -> box (its aim point) when the camera is straight in front of the face. Null: the " +
                 "fringe overhangs 0.055 m in front of the face origin, + half the 2 cm board + margin.")]
        public float distanceMeters = 0.075f;
        [Tooltip("Closest the box may come to the face origin when the camera is very close. Below this the board " +
                 "sank into the fringe.")]
        public float minDistanceMeters = 0.07f;
        [Tooltip("Face origin -> box when the camera is 90 deg or more off the face's forward (grows linearly with " +
                 "the angle in between): the hair at the sides and the fringe seen from above stick out further " +
                 "than the face. 0: distanceMeters all round.")]
        public float sideDistanceMeters = 0.13f;
        public float maxAngleDeg = 100f;
        public Vector2 boxSizeMeters = new Vector2(0.36f, 0.12f);
        [Tooltip("Outline of the region the board must hide, in meters from the face origin along the head's " +
                 "(right, up, forward); the board covers their hull. Null.fbx (head-bone relative): eyes, brows and " +
                 "the fringe over them, nose and mouth, -0.0225..+0.0875 up, +-0.07 wide, from 0.06 forward to the " +
                 "front surface (fringe 0.145, nose 0.12, cheeks 0.10, under the mouth 0.105).")]
        public Vector3[] featureOutlineMeters =
        {
            new Vector3(0f, 0.055f, 0.0475f), new Vector3(-0.07f, 0.055f, 0.0125f), new Vector3(0.07f, 0.055f, 0.0125f),
            new Vector3(0f, 0.0125f, 0.0275f), new Vector3(-0.07f, 0.0125f, 0.0025f), new Vector3(0.07f, 0.0125f, 0.0025f),
            new Vector3(0f, -0.055f, 0.0075f), new Vector3(-0.07f, -0.055f, -0.0075f), new Vector3(0.07f, -0.055f, -0.0075f),
            new Vector3(-0.07f, 0.055f, -0.0375f), new Vector3(0.07f, 0.055f, -0.0375f),
            new Vector3(-0.07f, -0.055f, -0.0375f), new Vector3(0.07f, -0.055f, -0.0375f),
        };
        [Tooltip("Room left between the feature region and the board's edges, in meters.")]
        public float coverMarginMeters = 0.005f;
        [Tooltip("Where the right hand likes to hold the board, in meters from the head bone along the body's " +
                 "(right, up, forward) (+X = the dealer's right). The board slides along itself toward it as far as " +
                 "the face stays covered. Default: beside her face, at the board's end when seen from the front.")]
        public Vector3 handAnchorMeters = new Vector3(0.325f, -0.0425f, 0.2025f);

        [Tooltip("Head bone -> face origin, in meters along the head's (right, up, forward): the middle of the " +
                 "features (between eyes and mouth), on the face's surface. The box is aimed from this point and " +
                 "CensorBoxSolver.FacePoints are laid out around it. Null.fbx: the head bone sits at the top of " +
                 "the neck; brows +0.08 up, mouth -0.005, chin -0.035, cheeks/eyes ~0.09-0.10 forward, fringe 0.145. " +
                 "From the front the 12 cm board then spans -0.0275..+0.0925: the chin shows under it.")]
        public Vector3 faceOffsetMeters = new Vector3(0f, 0.0325f, 0.0975f);

        [Tooltip("How far the fingers lean from the box's up toward its +X (the face), in degrees. The wrist is just " +
                 "outside the board's -X end; the fingers reach in over the front face, index on top.")]
        public float gripFingerTiltDeg = 55f;

        [Tooltip("Elbow hint offset from the Grip, in meters, in the avatar's local axes " +
                 "(the model faces local +Z, so +X is the dealer's right). Down and out to the right, " +
                 "slightly back, so the elbow bends down/outward like holding up a sign.")]
        public Vector3 hintOffsetMeters = new Vector3(0.25f, -0.3f, -0.05f);

        Transform head, grip;
        Vector3 headLocalForward = Vector3.forward, headLocalUp = Vector3.up;
        Quaternion gripToHand = Quaternion.identity;
        bool calibrated;
        Camera lastRenderedCamera;

        /// <summary>Head-local direction that points along the body's forward in the rest pose.</summary>
        public Vector3 HeadLocalForward { get { return headLocalForward; } }
        /// <summary>Head-local direction that points along the body's up in the rest pose.</summary>
        public Vector3 HeadLocalUp { get { return headLocalUp; } }
        /// <summary>Hand rotation relative to the Grip (IK target rotation = grip.rotation * GripToHand).</summary>
        public Quaternion GripToHand { get { return gripToHand; } }

        /// <summary>World units per meter: the avatar's scale (Animator transform), or this object's without one.</summary>
        float Scale { get { return (animator != null ? animator.transform : transform).lossyScale.x; } }

        void Awake()
        {
            Calibrate();
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        }

        void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
        {
            AimForRenderingCamera(cam);
        }

        /// <summary>
        /// Reads the avatar's rest pose (Avatar.humanDescription.skeleton, i.e. the T-pose the Avatar was built
        /// from), not the current bone pose, so the result does not depend on the pose the scene was saved in:
        /// which head-local axes point along the body's forward/up, and how the hand must turn so that, at the
        /// Grip, it takes the board's end from the front: fingers reaching in over the front face (leaning
        /// gripFingerTiltDeg from the box's up toward the face), their pads against it, thumb on the upper/outer
        /// side where it goes behind the board. Transforms missing from the skeleton fall back to their current
        /// local values.
        /// </summary>
        public void Calibrate()
        {
            if (animator == null || box == null) return;
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            grip = box.Find("Grip");
            if (head == null) return;

            var rest = RestBones(animator);
            Transform body = animator.transform;
            Quaternion invHead = Quaternion.Inverse(RestRotation(head, body, rest));
            headLocalForward = invHead * body.forward;
            headLocalUp = invHead * body.up;

            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var middle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            var little = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            if (hand != null && middle != null && index != null && little != null)
            {
                Vector3 handPos = RestPosition(hand, body, rest);
                Vector3 fingers = (RestPosition(middle, body, rest) - handPos).normalized;
                Vector3 side = Vector3.ProjectOnPlane(
                    RestPosition(index, body, rest) - RestPosition(little, body, rest), fingers).normalized;
                // Right hand in T-pose: fingers +X, index side +Z  =>  palm normal -Y (down).
                Vector3 palm = Vector3.Cross(fingers, side);
                Quaternion anatomical = Quaternion.LookRotation(fingers, palm);
                // In box space: the fingers are in front of the board (-Z side), palm toward +Z (against the front
                // face), fingers leaning from up toward +X.
                Quaternion wanted = Quaternion.LookRotation(
                    Quaternion.Euler(0f, 0f, -gripFingerTiltDeg) * Vector3.up, Vector3.forward);
                gripToHand = wanted * Quaternion.Inverse(anatomical) * RestRotation(hand, body, rest);
            }
            calibrated = true;
        }

        static System.Collections.Generic.Dictionary<string, SkeletonBone> RestBones(Animator a)
        {
            var d = new System.Collections.Generic.Dictionary<string, SkeletonBone>();
            if (a.avatar == null) return d;
            foreach (var b in a.avatar.humanDescription.skeleton) d[b.name] = b;
            return d;
        }

        // Bones from the body root (exclusive) down to t, root-most first; empty if t is not under body.
        static System.Collections.Generic.List<Transform> Chain(Transform t, Transform body)
        {
            var chain = new System.Collections.Generic.List<Transform>();
            for (var c = t; c != body; c = c.parent)
            {
                if (c == null) { chain.Clear(); return chain; }
                chain.Add(c);
            }
            chain.Reverse();
            return chain;
        }

        static Quaternion RestRotation(Transform t, Transform body,
            System.Collections.Generic.Dictionary<string, SkeletonBone> rest)
        {
            var chain = Chain(t, body);
            if (chain.Count == 0) return t.rotation;
            Quaternion r = body.rotation;
            foreach (var c in chain)
            {
                SkeletonBone b;
                r = r * (rest.TryGetValue(c.name, out b) ? b.rotation : c.localRotation);
            }
            return r;
        }

        static Vector3 RestPosition(Transform t, Transform body,
            System.Collections.Generic.Dictionary<string, SkeletonBone> rest)
        {
            var chain = Chain(t, body);
            if (chain.Count == 0) return t.position;
            Matrix4x4 m = body.localToWorldMatrix;
            foreach (var c in chain)
            {
                SkeletonBone b;
                m = m * (rest.TryGetValue(c.name, out b)
                    ? Matrix4x4.TRS(b.position, b.rotation, b.scale)
                    : Matrix4x4.TRS(c.localPosition, c.localRotation, c.localScale));
            }
            return m.MultiplyPoint3x4(Vector3.zero);
        }

        void LateUpdate()
        {
            AimAndDriveHand();
        }

        /// <summary>
        /// Per-frame step (LateUpdate): aims the box at NullCameraTarget.Current, or the last rendered game camera
        /// when there is none (head forward if neither), and moves the IK target onto the Grip and the hint beside it.
        /// </summary>
        public void AimAndDriveHand()
        {
            var cam = NullCameraTarget.Current;
            if (cam == null && lastRenderedCamera != null && lastRenderedCamera.isActiveAndEnabled) cam = lastRenderedCamera;
            if (!AimFor(cam)) return;

            if (grip == null) return;
            float s = Scale;
            if (ikTarget != null) ikTarget.SetPositionAndRotation(grip.position, grip.rotation * gripToHand);
            if (ikHint != null) ikHint.position = grip.position + animator.transform.rotation * (hintOffsetMeters * s);
        }

        /// <summary>
        /// Render-time step: re-aims the box at cam right before it renders. Only game (and VR) cameras count;
        /// SceneView, Preview and Reflection cameras are ignored.
        /// </summary>
        public void AimForRenderingCamera(Camera cam)
        {
            if (cam == null || (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.VR)) return;
            lastRenderedCamera = cam;
            AimFor(cam);
        }

        /// <summary>Poses the box between the face and cam (null: in front of the face). False if not calibrated.</summary>
        public bool AimFor(Camera cam)
        {
            if (!calibrated) Calibrate();
            if (!calibrated) return false;

            float s = Scale;
            Vector3? camPos = cam != null ? cam.transform.position : (Vector3?)null;
            Vector3 face = FaceOrigin, fwd = HeadForward, up = HeadUp;
            var pose = CensorBoxSolver.Solve(face, fwd, up, camPos,
                distanceMeters * s, maxAngleDeg, minDistanceMeters * s, sideDistanceMeters * s);
            // Held by its end: roll only as far as the face needs, slide toward the right hand.
            float bs = box.lossyScale.x;
            Vector3 gripLocal = grip != null ? grip.localPosition : new Vector3(-boxSizeMeters.x * 0.5f, 0f, 0f);
            Transform bodyT = animator.transform;
            Vector3 anchor = head.position + bodyT.rotation * (handAnchorMeters * s);
            pose = CensorBoxSolver.FitHeld(pose, camPos, FeatureWorldPoints(), boxSizeMeters * bs,
                coverMarginMeters * bs, gripLocal * bs, anchor);
            box.SetPositionAndRotation(pose.Position, pose.Rotation);
            return true;
        }

        /// <summary>featureOutlineMeters in world space (around FaceOrigin, scaled with the avatar).</summary>
        public Vector3[] FeatureWorldPoints()
        {
            Vector3 face = FaceOrigin, f = HeadForward, u = HeadUp, r = Vector3.Cross(u, f);
            float s = Scale;
            var outline = featureOutlineMeters ?? new Vector3[0];
            var pts = new Vector3[outline.Length];
            for (int i = 0; i < outline.Length; i++)
                pts[i] = face + (r * outline[i].x + u * outline[i].y + f * outline[i].z) * s;
            return pts;
        }

        /// <summary>Current face forward (head rotation applied to the calibrated axis).</summary>
        public Vector3 HeadForward { get { return head.rotation * headLocalForward; } }
        /// <summary>Current face up.</summary>
        public Vector3 HeadUp { get { return head.rotation * headLocalUp; } }

        /// <summary>Head bone + faceOffsetMeters: where the box is aimed from and FacePoints are centred.</summary>
        public Vector3 FaceOrigin
        {
            get
            {
                Vector3 f = HeadForward, u = HeadUp, r = Vector3.Cross(u, f);
                return head.position + (r * faceOffsetMeters.x + u * faceOffsetMeters.y + f * faceOffsetMeters.z)
                    * Scale;
            }
        }

        /// <summary>
        /// True if, from cam, the box (in its current pose) hides all face sample points. The face points scale with
        /// the avatar; the box rectangle uses the box's own scale (its real rendered size).
        /// </summary>
        public bool CoversFaceFor(Camera cam)
        {
            if (cam == null) return false;
            if (!calibrated) Calibrate();
            if (!calibrated) return false;
            var face = CensorBoxSolver.FacePoints(FaceOrigin, HeadForward, HeadUp, Scale);
            return CensorBoxSolver.CoversFace(cam.transform.position, face,
                new BoxPose(box.position, box.rotation), boxSizeMeters * box.lossyScale.x);
        }
    }
}
