using System.Collections.Generic;
using UnityEngine;

namespace DieDiceDie.Characters
{
    public readonly struct BoxPose
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;

        public BoxPose(Vector3 p, Quaternion r)
        {
            Position = p;
            Rotation = r;
        }
    }

    /// <summary>Pure math: where the CENSORED box sits so the face is hidden from a camera.</summary>
    public static class CensorBoxSolver
    {
        const float MaxDistanceFraction = 0.6f;
        const float VerticalBlendDeg = 15f;

        /// <param name="distance">Box distance from headPos (already scaled to world units).</param>
        /// <param name="minDistance">Floor for the camera-distance clamp, same units (nose depth + half the board
        /// thickness): a very close camera never pulls the box into the face. Capped at distance.</param>
        public static BoxPose Solve(Vector3 headPos, Vector3 headForward, Vector3 headUp,
            Vector3? cameraPos, float distance, float maxAngleDeg, float minDistance = 0f)
        {
            if (!cameraPos.HasValue)
                return new BoxPose(headPos + headForward.normalized * distance,
                    Quaternion.LookRotation(-headForward, headUp));

            Vector3 toCam = cameraPos.Value - headPos;
            float camDist = toCam.magnitude;
            if (camDist < 1e-5f)
                return new BoxPose(headPos + headForward.normalized * distance,
                    Quaternion.LookRotation(-headForward, headUp));

            Vector3 fwd = headForward.normalized;
            Vector3 dir = Vector3.RotateTowards(fwd, toCam / camDist, maxAngleDeg * Mathf.Deg2Rad, 0f);
            // Closer cameras pull the box in (it must stay between camera and face), but never closer than
            // minDistance; a camera inside that radius is inside the box anyway.
            float d = Mathf.Max(Mathf.Min(distance, MaxDistanceFraction * camDist), Mathf.Min(minDistance, distance));
            Vector3 pos = headPos + dir * d;

            Vector3 look = pos - cameraPos.Value;
            Quaternion rot;
            if (look.sqrMagnitude < 1e-10f)
            {
                rot = Quaternion.LookRotation(-headForward, headUp);
            }
            else
            {
                // Near the vertical axis the roll from headUp is unstable; blend toward a
                // fallback up (keeps text upright as the camera arcs over/under the head).
                Vector3 up = headUp.normalized;
                Vector3 lookDir = look.normalized;
                float dotUp = Vector3.Dot(lookDir, up);
                float angleFromVertical = Mathf.Acos(Mathf.Clamp(Mathf.Abs(dotUp), 0f, 1f)) * Mathf.Rad2Deg;
                float w = Mathf.SmoothStep(0f, 1f, angleFromVertical / VerticalBlendDeg);
                if (w < 1f)
                {
                    // Limit of the normal-case roll: above the head it tends to -h, below to +h,
                    // where h is the horizontal direction from head toward the camera.
                    Vector3 h = Vector3.ProjectOnPlane(toCam, up);
                    h = h.sqrMagnitude < 1e-8f ? fwd : h.normalized;
                    Vector3 fallback = Mathf.Sign(dotUp == 0f ? 1f : dotUp) * h;
                    Vector3 blended = up * w + fallback * (1f - w);
                    up = blended.sqrMagnitude < 1e-8f ? fallback : blended;
                }
                rot = Quaternion.LookRotation(look, up);
            }
            return new BoxPose(pos, rot);
        }

        public static bool CoversFace(Vector3 cameraPos, IReadOnlyList<Vector3> facePoints,
            BoxPose box, Vector2 boxSize)
        {
            Vector3 normal = box.Rotation * Vector3.back;
            Quaternion inv = Quaternion.Inverse(box.Rotation);
            for (int i = 0; i < facePoints.Count; i++)
            {
                Vector3 seg = facePoints[i] - cameraPos;
                float denom = Vector3.Dot(normal, seg);
                if (Mathf.Abs(denom) < 1e-6f) return false;
                float t = Vector3.Dot(normal, box.Position - cameraPos) / denom;
                if (t < 0f || t > 1f) return false;
                Vector3 local = inv * (cameraPos + seg * t - box.Position);
                if (Mathf.Abs(local.x) > boxSize.x * 0.5f || Mathf.Abs(local.y) > boxSize.y * 0.5f)
                    return false;
            }
            return true;
        }

        public static Vector3[] FacePoints(Vector3 headPos, Vector3 headForward, Vector3 headUp, float scale)
        {
            Vector3 right = Vector3.Cross(headUp, headForward);
            Vector3 P(float x, float y, float z) =>
                headPos + (right * x + headUp * y + headForward * z) * scale;
            return new[]
            {
                P(-0.035f, 0.03f, 0.09f), P(0.035f, 0.03f, 0.09f),
                P(0f, 0f, 0.11f),
                P(0f, -0.04f, 0.09f),
                P(0f, 0.08f, 0.08f),
                P(0f, -0.09f, 0.06f),
            };
        }
    }
}
