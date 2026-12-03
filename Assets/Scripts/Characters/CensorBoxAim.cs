using UnityEngine;

namespace DieDiceDie.Characters
{
    /// <summary>
    /// Keeps the CENSORED box between the dealer's face and the active camera, and moves the
    /// right-arm IK target/hint so the hand follows the box's Grip.
    /// Runs in LateUpdate: it reads this frame's head pose after animation and rigging, so the box
    /// is exact this frame while the hand IK (evaluated during animation) follows one frame later.
    /// </summary>
    public class CensorBoxAim : MonoBehaviour
    {
        public Animator animator;
        public Transform box;
        public Transform ikTarget;
        public Transform ikHint;
        public float distanceMeters = 0.28f;
        public float maxAngleDeg = 100f;
        public Vector2 boxSizeMeters = new Vector2(0.5f, 0.22f);

        [Tooltip("Head bone -> face origin, in meters along the head's (right, up, forward). The box is aimed from " +
                 "this point and CensorBoxSolver.FacePoints are laid out around it (eyes at +0.03 up, nose +0.11 " +
                 "forward). VRoid/VRM head bones sit at the top of the neck: on Seed-san the eyes are ~0.07 m above " +
                 "the bone and the nose ~0.13 m in front, so aiming from the bone itself let a low camera see the eyes.")]
        public Vector3 faceOffsetMeters = new Vector3(0f, 0.05f, 0.02f);

        [Tooltip("Elbow hint offset from the Grip, in meters, in this object's local axes " +
                 "(the model faces local +Z, so +X is the dealer's right). Down and out to the right, " +
                 "slightly back, so the elbow bends down/outward like holding up a sign.")]
        public Vector3 hintOffsetMeters = new Vector3(0.25f, -0.3f, -0.05f);

        Transform head, grip;
        Vector3 headLocalForward = Vector3.forward, headLocalUp = Vector3.up;
        Quaternion gripToHand = Quaternion.identity;
        bool calibrated;

        void Awake()
        {
            Calibrate();
        }

        /// <summary>
        /// Reads the rest pose (the scene is saved in the avatar's T-pose): which head-local axes
        /// point along the body's forward/up, and how the hand must turn so that, at the Grip,
        /// its fingers point up the box's back and its palm faces the box.
        /// </summary>
        void Calibrate()
        {
            if (animator == null || box == null) return;
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            grip = box.Find("Grip");
            if (head == null) return;

            Quaternion invHead = Quaternion.Inverse(head.rotation);
            headLocalForward = invHead * transform.forward;
            headLocalUp = invHead * transform.up;

            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var middle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            var little = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            if (hand != null && middle != null && index != null && little != null)
            {
                Vector3 fingers = (middle.position - hand.position).normalized;
                Vector3 side = Vector3.ProjectOnPlane(index.position - little.position, fingers).normalized;
                // Right hand in T-pose: fingers +X, index side +Z  =>  palm normal -Y (down).
                Vector3 palm = Vector3.Cross(fingers, side);
                Quaternion anatomical = Quaternion.LookRotation(fingers, palm);
                // In box space: fingers along +Y, palm toward -Z (the hand sits behind the box).
                Quaternion wanted = Quaternion.LookRotation(Vector3.up, Vector3.back);
                gripToHand = wanted * Quaternion.Inverse(anatomical) * hand.rotation;
            }
            calibrated = true;
        }

        void LateUpdate()
        {
            if (!calibrated) Calibrate();
            if (!calibrated) return;

            float s = transform.lossyScale.x;
            var cam = NullCameraTarget.Current;
            Vector3? camPos = cam != null ? cam.transform.position : (Vector3?)null;
            var pose = CensorBoxSolver.Solve(FaceOrigin, HeadForward, HeadUp, camPos,
                distanceMeters * s, maxAngleDeg);
            box.SetPositionAndRotation(pose.Position, pose.Rotation);

            if (grip == null) return;
            if (ikTarget != null) ikTarget.SetPositionAndRotation(grip.position, grip.rotation * gripToHand);
            if (ikHint != null) ikHint.position = grip.position + transform.rotation * (hintOffsetMeters * s);
        }

        Vector3 HeadForward { get { return head.rotation * headLocalForward; } }
        Vector3 HeadUp { get { return head.rotation * headLocalUp; } }

        Vector3 FaceOrigin
        {
            get
            {
                Vector3 f = HeadForward, u = HeadUp, r = Vector3.Cross(u, f);
                return head.position + (r * faceOffsetMeters.x + u * faceOffsetMeters.y + f * faceOffsetMeters.z)
                    * transform.lossyScale.x;
            }
        }

        /// <summary>True if, from cam, the box (in its current pose) hides all face sample points.</summary>
        public bool CoversFaceFor(Camera cam)
        {
            if (cam == null) return false;
            if (!calibrated) Calibrate();
            if (!calibrated) return false;
            float s = transform.lossyScale.x;
            var face = CensorBoxSolver.FacePoints(FaceOrigin, HeadForward, HeadUp, s);
            return CensorBoxSolver.CoversFace(cam.transform.position, face,
                new BoxPose(box.position, box.rotation), boxSizeMeters * s);
        }
    }
}
