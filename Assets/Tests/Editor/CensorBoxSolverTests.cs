using DieDiceDie.Characters;
using NUnit.Framework;
using UnityEngine;

public class CensorBoxSolverTests
{
    static readonly Vector3 Head = new Vector3(0f, 1.5f, 0f);
    static readonly Vector2 BoxSize = new Vector2(0.5f, 0.22f);
    const float Distance = 0.28f;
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
        Assert.That(Vector3.Distance(pose.Position, new Vector3(0f, 1.5f, 0.28f)), Is.LessThan(1e-4f));
        Assert.That(Vector3.Dot(pose.Rotation * Vector3.back, Vector3.forward), Is.GreaterThan(0.999f));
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
        var pose = CensorBoxSolver.Solve(Head, Vector3.forward, Vector3.up, cam, Distance, MaxAngle, 0.14f);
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
            Distance * s, MaxAngle, 0.14f * s);
        Assert.That(Vector3.Distance(close.Position, head), Is.EqualTo(0.14f * s).Within(1e-3f));
    }

    [Test]
    public void NoCamera_UsesHeadForward()
    {
        BoxPose pose = default(BoxPose);
        Assert.DoesNotThrow(() => pose = Solve(null));
        Assert.That(Vector3.Distance(pose.Position, new Vector3(0f, 1.5f, 0.28f)), Is.LessThan(1e-4f));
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
            AssertFiniteRotation(Solve(cam).Rotation);
            Assert.That(Covers(cam), Is.True, "offset " + o);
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
        Assert.That(Vector3.Distance(pose.Position, head), Is.EqualTo(7.84f).Within(1e-3f));
    }
}
