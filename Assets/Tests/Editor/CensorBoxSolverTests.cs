using DieDiceDie.Characters;
using NUnit.Framework;
using UnityEngine;

public class CensorBoxSolverTests
{
    static readonly Vector3 Head = new Vector3(0f, 1.5f, 0f);
    static readonly Vector2 BoxSize = new Vector2(0.36f, 0.12f);
    const float Distance = 0.075f;
    const float MaxAngle = 100f;

    static BoxPose Solve(Vector3? cam)
    {
        return CensorBoxSolver.Solve(Head, Vector3.forward, Vector3.up, cam, Distance, MaxAngle);
    }

    static bool Covers(Vector3 cam)
    {
        var pose = Solve(cam);
        var pts = CensorBoxSolver.FacePoints(Head, Vector3.forward, Vector3.up, 1f);
        return CensorBoxSolver.CoversFace(cam, pts, pose, BoxSize);
    }

    [Test]
    public void CameraAhead_BoxOnLineAndFacingCamera()
    {
        var pose = Solve(new Vector3(0f, 1.5f, 2f));
        Assert.That(Vector3.Distance(pose.Position, new Vector3(0f, 1.5f, Distance)), Is.LessThan(1e-4f));
        Assert.That(Vector3.Dot(pose.Rotation * Vector3.back, Vector3.forward), Is.GreaterThan(0.999f));
    }

    // The box hides the features only: the chin and the top of the head are meant to show around it.
    [Test]
    public void BoxCoversFeatures_ChinAndCrownShow()
    {
        var cam = new Vector3(0f, 1.5f, 1f);
        var pose = Solve(cam);
        Assert.That(Covers(cam), Is.True, "features");
        var chin = new[] { Head + new Vector3(0f, -0.08f, 0f) };
        var crown = new[] { Head + new Vector3(0f, 0.16f, -0.05f) };
        Assert.That(CensorBoxSolver.CoversFace(cam, chin, pose, BoxSize), Is.False, "chin hidden");
        Assert.That(CensorBoxSolver.CoversFace(cam, crown, pose, BoxSize), Is.False, "crown hidden");
    }

    // Close to the face from the front, further out as the camera swings round (hair at the sides and the fringe
    // seen from above stick out further than the face).
    [Test]
    public void SideDistance_GrowsWithAngleFromFaceForward()
    {
        const float side = 0.13f;
        float At(float yawDeg)
        {
            var cam = Head + Quaternion.Euler(0f, yawDeg, 0f) * Vector3.forward * 2f;
            var pose = CensorBoxSolver.Solve(Head, Vector3.forward, Vector3.up, cam, Distance, MaxAngle, 0f, side);
            return Vector3.Distance(pose.Position, Head);
        }
        Assert.That(At(0f), Is.EqualTo(Distance).Within(1e-4f));
        Assert.That(At(45f), Is.EqualTo((Distance + side) * 0.5f).Within(1e-3f));
        Assert.That(At(90f), Is.EqualTo(side).Within(1e-4f));
        Assert.That(At(100f), Is.EqualTo(side).Within(1e-4f), "no shrinking past 90 deg");
        var up = CensorBoxSolver.Solve(Head, Vector3.forward, Vector3.up, Head + new Vector3(0f, 1f, 1f), Distance, MaxAngle, 0f, side);
        Assert.That(Vector3.Distance(up.Position, Head), Is.EqualTo((Distance + side) * 0.5f).Within(1e-3f), "45 deg above");
        var none = CensorBoxSolver.Solve(Head, Vector3.forward, Vector3.up, Head + Vector3.right * 2f, Distance, MaxAngle);
        Assert.That(Vector3.Distance(none.Position, Head), Is.EqualTo(Distance).Within(1e-4f), "no side distance given");
    }

    [Test]
    public void SpecViewpoints_AllCoverFace()
    {
        var cams = new[]
        {
            new Vector3(0f, 1.5f, 1f),
            Head + Quaternion.Euler(0f, -45f, 0f) * Vector3.forward,
            Head + Quaternion.Euler(0f, 45f, 0f) * Vector3.forward,
            new Vector3(0f, 2.5f, 0.8f),
            new Vector3(0f, 0.9f, 0.9f),
            new Vector3(0f, 1.6f, 3f),
        };
        foreach (var cam in cams)
            Assert.That(Covers(cam), Is.True, "camera " + cam);
    }

    [Test]
    public void CameraBehind_ClampedToMaxAngle()
    {
        var pose = Solve(new Vector3(0f, 1.5f, -2f));
        Assert.That(Vector3.Angle(pose.Position - Head, Vector3.forward), Is.LessThanOrEqualTo(100.01f));
    }

    [Test]
    public void CameraSwitch_ReaimsImmediately()
    {
        Solve(new Vector3(2f, 1.5f, 2f));
        var second = Solve(new Vector3(-2f, 1.5f, 2f));
        Assert.That(second.Position.x, Is.LessThan(0f));
    }

    [Test]
    public void VeryCloseCamera_BoxStaysBetween()
    {
        var cam = new Vector3(0f, 1.5f, 0.3f);
        var pose = Solve(cam);
        Assert.That(Vector3.Distance(pose.Position, Head), Is.LessThanOrEqualTo(0.18f + 1e-4f));
        Assert.That(Covers(cam), Is.True);
    }

    [Test]
    public void MinDistance_FloorsVeryCloseCamera()
    {
        // 0.6 x 0.2 = 0.12 m would sink the box into the nose; the floor keeps it at 0.14 m, still in front of a
        // camera beyond the floor.
        var cam = new Vector3(0f, 1.5f, 0.2f);
        var pose = CensorBoxSolver.Solve(Head, Vector3.forward, Vector3.up, cam, 0.28f, MaxAngle, 0.14f);
        Assert.That(Vector3.Distance(pose.Position, Head), Is.EqualTo(0.14f).Within(1e-4f));
        Assert.That(pose.Position.z, Is.LessThan(cam.z), "box stays between camera and face");
        var pts = CensorBoxSolver.FacePoints(Head, Vector3.forward, Vector3.up, 1f);
        Assert.That(CensorBoxSolver.CoversFace(cam, pts, pose, BoxSize), Is.True);
    }

    [Test]
    public void MinDistance_NeverExceedsDistance_AndScales()
    {
        var far = CensorBoxSolver.Solve(Head, Vector3.forward, Vector3.up, new Vector3(0f, 1.5f, 3f), Distance, MaxAngle, 0.5f);
        Assert.That(Vector3.Distance(far.Position, Head), Is.EqualTo(Distance).Within(1e-4f));

        const float s = 28f;
        var head = Head * s;
        var close = CensorBoxSolver.Solve(head, Vector3.forward, Vector3.up, head + Vector3.forward * 0.2f * s,
            0.28f * s, MaxAngle, 0.14f * s);
        Assert.That(Vector3.Distance(close.Position, head), Is.EqualTo(0.14f * s).Within(1e-3f));
    }

    [Test]
    public void NoCamera_UsesHeadForward()
    {
        BoxPose pose = default(BoxPose);
        Assert.DoesNotThrow(() => pose = Solve(null));
        Assert.That(Vector3.Distance(pose.Position, new Vector3(0f, 1.5f, Distance)), Is.LessThan(1e-4f));
        Assert.That(Vector3.Distance(pose.Rotation * Vector3.back, Vector3.forward), Is.LessThan(1e-4f));
    }

    static void AssertFiniteRotation(Quaternion q)
    {
        Assert.That(float.IsNaN(q.x) || float.IsNaN(q.y) || float.IsNaN(q.z) || float.IsNaN(q.w), Is.False);
        Assert.That(Mathf.Abs(Quaternion.Dot(q, q) - 1f), Is.LessThan(1e-3f));
    }

    [Test]
    public void CameraDirectlyAbove_CoversFaceWithFiniteRotation()
    {
        var cam = new Vector3(0f, 3f, 0f);
        AssertFiniteRotation(Solve(cam).Rotation);
        Assert.That(Covers(cam), Is.True);
    }

    [Test]
    public void CameraDirectlyBelow_CoversFaceWithFiniteRotation()
    {
        var cam = new Vector3(0f, 0f, 0f);
        AssertFiniteRotation(Solve(cam).Rotation);
        Assert.That(Covers(cam), Is.True);
    }

    [Test]
    public void CameraHalfDegreeOffVertical_CoversFace()
    {
        var offs = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
        foreach (var o in offs)
        {
            var cam = Head + Quaternion.AngleAxis(0.5f, Vector3.Cross(Vector3.up, o)) * (Vector3.up * 1.5f);
            var pose = Solve(cam);
            AssertFiniteRotation(pose.Rotation);
            if (Mathf.Abs(o.z) > 0.5f)
            {
                Assert.That(Covers(cam), Is.True, "offset " + o);
                continue;
            }
            // From straight above, a hair to one side, the board's long axis runs front to back (its roll follows
            // the camera round the vertical). The 12 cm board is then narrower than the eye line (13 cm between the
            // outer corners), which only the crown of a real head would see; the centre line stays covered.
            var centreLine = new[] { Head + new Vector3(0f, -0.015f, 0.03f), Head + new Vector3(0f, -0.045f, 0.02f) };
            Assert.That(CensorBoxSolver.CoversFace(cam, centreLine, pose, BoxSize), Is.True, "centre line, offset " + o);
        }
    }

    static void AssertSweep(Vector3 horizontal, float vertSign)
    {
        var angles = new[] { 20f, 14f, 10f, 5f, 0.5f };
        Quaternion? prev = null;
        foreach (var a in angles)
        {
            Vector3 dir = Quaternion.AngleAxis(a, Vector3.Cross(Vector3.up * vertSign, horizontal)) * (Vector3.up * vertSign);
            var cam = Head + dir * 2f;
            var pose = Solve(cam);
            AssertFiniteRotation(pose.Rotation);
            Assert.That(Covers(cam), Is.True, "angle " + a);
            if (prev.HasValue)
            {
                float ang = Vector3.Angle(prev.Value * Vector3.up, pose.Rotation * Vector3.up);
                Assert.That(ang, Is.LessThan(30f), "roll jump before angle " + a);
            }
            prev = pose.Rotation;
        }
    }

    [Test] public void SweepAboveFront_RollIsContinuous() { AssertSweep(Vector3.forward, 1f); }
    [Test] public void SweepBelowFront_RollIsContinuous() { AssertSweep(Vector3.forward, -1f); }
    [Test] public void SweepAboveBack_RollIsContinuous() { AssertSweep(Vector3.back, 1f); }

    [Test]
    public void Scale28_DistancesScale()
    {
        const float s = 28f;
        var head = Head * s;
        var cam = head + Vector3.forward * s;
        var pose = CensorBoxSolver.Solve(head, Vector3.forward, Vector3.up, cam, Distance * s, MaxAngle);
        var pts = CensorBoxSolver.FacePoints(head, Vector3.forward, Vector3.up, s);
        Assert.That(CensorBoxSolver.CoversFace(cam, pts, pose, BoxSize * s), Is.True);
        Assert.That(Vector3.Distance(pose.Position, head), Is.EqualTo(Distance * s).Within(1e-3f));
    }

    // ---- FitHeld: the held board rolls only as far as it must and slides toward the hand ----
    static readonly Vector3 FeatureHalf = new Vector3(0.07f, 0.055f, 0.045f);
    const float Margin = 0.005f;
    static readonly Vector3 GripL = new Vector3(-0.24f, -0.075f, -0.03f);
    // Dealer faces +Z, so +X is her right: the hand beside her face on the right.
    static readonly Vector3 Anchor = Head + new Vector3(0.325f, -0.075f, 0.105f);

    static Vector3 CamAt(float azDeg, float elDeg)
    {
        float a = azDeg * Mathf.Deg2Rad, e = elDeg * Mathf.Deg2Rad;
        return Head + new Vector3(Mathf.Cos(e) * Mathf.Sin(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Cos(a));
    }

    static BoxPose Upright(Vector3 cam)
    {
        return CensorBoxSolver.Solve(Head, Vector3.forward, Vector3.up, cam, Distance, MaxAngle, 0f, 0.13f);
    }

    static BoxPose Fit(Vector3 cam, Vector3 anchor)
    {
        return CensorBoxSolver.FitHeld(Upright(cam), cam, Features(), BoxSize, Margin, GripL, anchor);
    }

    static Vector3[] Features()
    {
        return CensorBoxSolver.FeaturePoints(Head, Vector3.right, Vector3.up, Vector3.forward, FeatureHalf);
    }

    static float Roll(BoxPose fitted, BoxPose upright)
    {
        return Vector3.SignedAngle(upright.Rotation * Vector3.up, fitted.Rotation * Vector3.up, upright.Rotation * Vector3.forward);
    }

    static Vector3 GripOf(BoxPose p) { return p.Position + p.Rotation * GripL; }

    [Test]
    public void FitHeld_FromFront_StaysUpright_SlidesTowardTheHand_ChinAndCrownShow()
    {
        var cam = CamAt(0f, 0f);
        var up = Upright(cam);
        var fit = Fit(cam, Anchor);
        Assert.That(Mathf.Abs(Roll(fit, up)), Is.LessThan(0.5f), "upright");
        Assert.That(Vector3.Angle(fit.Rotation * Vector3.forward, up.Rotation * Vector3.forward), Is.LessThan(0.01f), "still faces the camera");
        Assert.That(Mathf.Abs(Vector3.Dot(fit.Position - up.Position, up.Rotation * Vector3.forward)), Is.LessThan(1e-5f), "slides in its own plane");
        Assert.That(fit.Position.x, Is.GreaterThan(0.06f), "board reaches out to her right");
        Assert.That(Vector3.Distance(GripOf(fit), Anchor), Is.LessThan(0.01f), "grip on the hand");
        Assert.That(CensorBoxSolver.CoversFace(cam, Features(), fit, BoxSize), Is.True, "features");
        Assert.That(CensorBoxSolver.CoversFace(cam, new[] { Head + new Vector3(0f, -0.08f, 0f) }, fit, BoxSize), Is.False, "chin shows");
        Assert.That(CensorBoxSolver.CoversFace(cam, new[] { Head + new Vector3(0f, 0.16f, -0.05f) }, fit, BoxSize), Is.False, "crown shows");
    }

    [Test]
    public void FitHeld_SlideNeverPushesTheFaceOffTheBoard()
    {
        var cam = CamAt(0f, 0f);
        var fit = Fit(cam, Head + new Vector3(2f, 0f, 0f));   // hand anchor far out to her right
        Assert.That(CensorBoxSolver.CoversFace(cam, Features(), fit, BoxSize), Is.True);
        fit = Fit(cam, Head + new Vector3(-2f, 0f, 0f));      // ... and far out to her left
        Assert.That(CensorBoxSolver.CoversFace(cam, Features(), fit, BoxSize), Is.True);
    }

    // From high on her left the upright board is too short for the slanted face; it rolls just enough, never past 90 deg.
    [Test]
    public void FitHeld_HighSideView_RollsJustEnoughToCoverTheFeatures()
    {
        var cam = CamAt(-70f, 45f);
        var up = Upright(cam);
        Assert.That(CensorBoxSolver.CoversFace(cam, Features(), up, BoxSize), Is.False, "upright board too short");
        var fit = Fit(cam, Anchor);
        Assert.That(CensorBoxSolver.CoversFace(cam, Features(), fit, BoxSize), Is.True, "fitted board covers");
        float roll = Mathf.Abs(Roll(fit, up));
        Assert.That(roll, Is.InRange(1f, 90.01f), "roll " + roll);
    }

    [Test]
    public void FitHeld_CoversTheFeatures_FromAroundTheFront()
    {
        var views = new[] { new Vector2(0f, 0f), new Vector2(45f, 0f), new Vector2(-45f, 0f), new Vector2(-70f, 45f),
            new Vector2(70f, 45f), new Vector2(83f, -20f), new Vector2(-60f, 20f), new Vector2(-76f, 45f) };
        foreach (var v in views)
        {
            var cam = CamAt(v.x, v.y);
            Assert.That(CensorBoxSolver.CoversFace(cam, Features(), Fit(cam, Anchor), BoxSize), Is.True, "view " + v);
        }
    }

    // Seen from her left the board's end slides back toward her right hand instead of sticking out in front of her.
    [Test]
    public void FitHeld_FromHerLeft_GripComesTowardTheHand()
    {
        var cam = CamAt(-70f, 45f);
        var fit = Fit(cam, Anchor);
        Assert.That(Vector3.Distance(GripOf(fit), Anchor), Is.LessThan(Vector3.Distance(GripOf(Upright(cam)), Anchor)));
    }

    [Test]
    public void FitHeld_NoCamera_StaysUpright()
    {
        var up = CensorBoxSolver.Solve(Head, Vector3.forward, Vector3.up, null, Distance, MaxAngle);
        var fit = CensorBoxSolver.FitHeld(up, null, Features(), BoxSize, Margin, GripL, Anchor);
        Assert.That(Mathf.Abs(Roll(fit, up)), Is.LessThan(0.5f));
        Assert.That(fit.Position.x, Is.GreaterThan(0.06f));
    }
}
