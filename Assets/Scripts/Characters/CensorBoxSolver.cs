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
        // FitHeld: one degree of roll weighs as much as this many margins of Grip-to-hand distance.
        const float RollCostPerDegree = 0.1f;

        /// <param name="distance">Box distance from headPos (already scaled to world units).</param>
        /// <param name="minDistance">Floor for the camera-distance clamp, same units (nose depth + half the board
        /// thickness): a very close camera never pulls the box into the face. Capped at distance.</param>
        /// <param name="sideDistance">Box distance when the camera is 90 deg or more off the face's forward, same
        /// units; in between it grows linearly with the angle. The box sits close to the face from the front, but
        /// the hair at the sides and the fringe seen from above stick out further than the face. 0 (or anything
        /// not above distance): the same distance all round.</param>
        public static BoxPose Solve(Vector3 headPos, Vector3 headForward, Vector3 headUp,
            Vector3? cameraPos, float distance, float maxAngleDeg, float minDistance = 0f, float sideDistance = 0f)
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
            if (sideDistance > distance)
                distance = Mathf.Lerp(distance, sideDistance, Mathf.Clamp01(Vector3.Angle(fwd, dir) / 90f));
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

        /// <summary>
        /// The features the box must hide, around the face origin (the middle of the features): outer eye corners,
        /// brows, nose tip, mouth. The chin and the forehead/top of the head are left out on purpose: they are meant
        /// to show around the box. Laid out for Null.fbx (face origin = head bone + (0, 0.0325, 0.0975)).
        /// </summary>
        public static Vector3[] FacePoints(Vector3 faceOrigin, Vector3 headForward, Vector3 headUp, float scale)
        {
            Vector3 right = Vector3.Cross(headUp, headForward);
            Vector3 P(float x, float y, float z) =>
                faceOrigin + (right * x + headUp * y + headForward * z) * scale;
            return new[]
            {
                P(-0.064f, 0.0125f, -0.0025f), P(0.064f, 0.0125f, -0.0025f),
                P(-0.04f, 0.0475f, 0.0075f), P(0.04f, 0.0475f, 0.0075f),
                P(0f, -0.0125f, 0.0225f),
                P(0f, -0.0375f, 0.0105f),
            };
        }

        /// <summary>
        /// Twelve points outlining the region the board must hide, around faceCentre (world units): a slab
        /// half.x wide either side, half.y up and down; on the centre line it runs half.z in front of and behind the
        /// centre, at the sides (|x| = half.x) from half.z behind it up to the centre plane, as the face curves back.
        /// </summary>
        public static Vector3[] FeaturePoints(Vector3 faceCentre, Vector3 right, Vector3 up, Vector3 forward, Vector3 half)
        {
            var pts = new Vector3[12];
            int i = 0;
            for (int sy = -1; sy <= 1; sy += 2)
            {
                Vector3 y = up * (sy * half.y);
                pts[i++] = faceCentre + y - forward * half.z;
                pts[i++] = faceCentre + y + forward * half.z;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    pts[i++] = faceCentre + y + right * (sx * half.x) - forward * half.z;
                    pts[i++] = faceCentre + y + right * (sx * half.x);
                }
            }
            return pts;
        }

        /// <summary>
        /// Turns the board pose from Solve into one held by its end. The board keeps facing the camera; it
        /// 1. may roll about its own normal, by any whole degree at which the feature region (the hull of
        ///    featurePoints, world units, as the camera sees them projected onto the board) fits its height with
        ///    margin to spare (if no roll fits: those within margin of the shortest the region gets, so it never does
        ///    worse than upright);
        /// 2. centres the region vertically on the board; if it is taller than the board, the board covers its top
        ///    (eyes and brows matter more than the jaw);
        /// 3. slides along its own X toward the hand: the Grip (gripLocal, box-local, world units) comes as close to
        ///    handAnchor as it can while the region stays on the board with margin.
        /// Of the rolls allowed by 1, it takes the one whose Grip ends up nearest the hand, each degree of roll
        /// counting as RollCostPerDegree x margin of distance, so it stays upright unless rolling really helps the
        /// cover or the hand. Roll never exceeds 90 deg, so the text is never upside down. cameraPos null: projects
        /// straight along the board's normal.
        /// </summary>
        public static BoxPose FitHeld(BoxPose pose, Vector3? cameraPos, IReadOnlyList<Vector3> pts, Vector2 boxSize,
            float margin, Vector3 gripLocal, Vector3 handAnchor)
        {
            Vector3 normal = pose.Rotation * Vector3.back;
            Quaternion inv = Quaternion.Inverse(pose.Rotation);
            var uv = new Vector2[pts.Count];
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 q = pts[i] - normal * Vector3.Dot(normal, pts[i] - pose.Position);
                if (cameraPos.HasValue)
                {
                    Vector3 seg = pts[i] - cameraPos.Value;
                    float denom = Vector3.Dot(normal, seg);
                    if (Mathf.Abs(denom) > 1e-6f)
                        q = cameraPos.Value + seg * (Vector3.Dot(normal, pose.Position - cameraPos.Value) / denom);
                }
                Vector3 l = inv * (q - pose.Position);
                uv[i] = new Vector2(l.x, l.y);
            }

            float halfW = boxSize.x * 0.5f - margin, halfH = boxSize.y * 0.5f - margin;
            var heights = new float[181];
            float minHeight = float.MaxValue;
            for (int k = -90; k <= 90; k++)
            {
                float lo, hi;
                Range(uv, k, false, out lo, out hi);
                heights[k + 90] = (hi - lo) * 0.5f;
                minHeight = Mathf.Min(minHeight, heights[k + 90]);
            }
            float limit = Mathf.Max(halfH, minHeight + margin);

            BoxPose best = pose;
            float bestCost = float.MaxValue;
            for (int k = 0; k <= 90; k++)
            {
                for (int sign = 1; sign >= -1; sign -= 2)
                {
                    int deg = sign * k;
                    if ((k == 0 && sign < 0) || heights[deg + 90] > limit) continue;
                    float uLo, uHi, vLo, vHi;
                    Range(uv, deg, true, out uLo, out uHi);
                    Range(uv, deg, false, out vLo, out vHi);
                    Quaternion rot = pose.Rotation * Quaternion.AngleAxis(deg, Vector3.forward);
                    Vector3 bx = rot * Vector3.right;
                    float oy = vHi - vLo <= 2f * halfH ? (vLo + vHi) * 0.5f : vHi - halfH;
                    float oxLo = uHi - halfW, oxHi = uLo + halfW;
                    if (oxLo > oxHi) oxLo = oxHi = (uLo + uHi) * 0.5f;
                    Vector3 gripAtZero = pose.Position + rot * (gripLocal + new Vector3(0f, oy, 0f));
                    float ox = Mathf.Clamp(Vector3.Dot(handAnchor - gripAtZero, bx), oxLo, oxHi);
                    var cand = new BoxPose(pose.Position + rot * new Vector3(ox, oy, 0f), rot);
                    float cost = (cand.Position + rot * gripLocal - handAnchor).magnitude + k * RollCostPerDegree * margin;
                    if (cost < bestCost) { bestCost = cost; best = cand; }
                }
            }
            return best;
        }

        // Extent of the projected points along the board's X (alongX) or Y once it is rolled by deg about its normal.
        static void Range(Vector2[] uv, int deg, bool alongX, out float lo, out float hi)
        {
            float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            lo = float.MaxValue; hi = float.MinValue;
            for (int i = 0; i < uv.Length; i++)
            {
                // Board axes after rolling by deg about local +Z (Unity: rotation from +X toward +Y).
                float v = alongX ? uv[i].x * c + uv[i].y * s : -uv[i].x * s + uv[i].y * c;
                if (v < lo) lo = v;
                if (v > hi) hi = v;
            }
        }
    }
}
