using DieDiceDie.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>CensorBoxAim behaviour on a minimal dealer rig (stand-in avatar + bare box/IK transforms).</summary>
public class CensorBoxAimTests
{
    static readonly Vector3 GripLocal = new Vector3(-0.17f, -0.07f, 0.045f);

    GameObject root;
    readonly System.Collections.Generic.List<GameObject> extra = new System.Collections.Generic.List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        NullCameraTarget.Override = null;
        if (root != null) Object.DestroyImmediate(root);
        foreach (var go in extra) if (go != null) Object.DestroyImmediate(go);
        extra.Clear();
    }

    CensorBoxAim BuildDealer(float rootScale, float modelScale, bool withGrip)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(DealerNullSceneTests.StandInPrefab);
        Assert.That(src, Is.Not.Null, DealerNullSceneTests.StandInPrefab);
        root = new GameObject("AimTestDealer");
        root.transform.SetPositionAndRotation(new Vector3(10.1f, -22.01f, 21f), Quaternion.Euler(0f, 180f, 0f));
        root.transform.localScale = Vector3.one * rootScale;
        var model = (GameObject)Object.Instantiate(src, root.transform, false);
        model.transform.localScale = Vector3.one * modelScale;
        var box = new GameObject("CensorBox");
        box.transform.SetParent(root.transform, false);
        if (withGrip)
        {
            var grip = new GameObject("Grip");
            grip.transform.SetParent(box.transform, false);
            grip.transform.localPosition = GripLocal;
        }
        var target = new GameObject("IKTarget");
        target.transform.SetParent(root.transform, false);
        var hint = new GameObject("IKHint");
        hint.transform.SetParent(root.transform, false);

        var aim = root.AddComponent<CensorBoxAim>();
        aim.animator = model.GetComponent<Animator>();
        aim.box = box.transform;
        aim.ikTarget = target.transform;
        aim.ikHint = hint.transform;
        aim.Calibrate();
        return aim;
    }

    Camera MakeCamera(string name, Vector3 pos, Vector3 lookAt)
    {
        var go = new GameObject(name);
        extra.Add(go);
        var cam = go.AddComponent<Camera>();
        go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(lookAt - pos, Vector3.up));
        return cam;
    }

    // Camera 1 m (scaled) from the face origin, yawDeg around the head's up (+ = toward the dealer's right).
    Camera CameraAround(CensorBoxAim aim, string name, float yawDeg, float scale)
    {
        Vector3 dir = Quaternion.AngleAxis(yawDeg, aim.HeadUp) * aim.HeadForward;
        return MakeCamera(name, aim.FaceOrigin + dir * scale, aim.FaceOrigin);
    }

    static float FrontFacing(Transform box, Vector3 camPos)
    {
        return Vector3.Dot(box.rotation * Vector3.back, (camPos - box.position).normalized);
    }

    [Test]
    public void NullCamera_NoException_BoxInFrontOfFace()
    {
        var aim = BuildDealer(28f, 1f, true);
        Assert.DoesNotThrow(() => aim.AimFor(null));
        float s = 28f;
        Vector3 expected = aim.FaceOrigin + aim.HeadForward * aim.distanceMeters * s;
        Assert.That(Vector3.Distance(aim.box.position, expected), Is.LessThan(1e-3f * s), "box " + aim.box.position);
        Assert.That(Vector3.Dot(aim.box.rotation * Vector3.back, aim.HeadForward), Is.GreaterThan(0.999f),
            "front face points away from the face");
    }

    [Test]
    public void MissingGrip_NoException_BoxStillAims()
    {
        var aim = BuildDealer(28f, 1f, false);
        var cam = CameraAround(aim, "CamFront", 0f, 28f);
        NullCameraTarget.Override = cam;
        Vector3 targetBefore = aim.ikTarget.position;
        Assert.DoesNotThrow(() => aim.AimAndDriveHand());
        Assert.That(aim.CoversFaceFor(cam), Is.True);
        Assert.That(aim.ikTarget.position, Is.EqualTo(targetBefore), "no Grip: IK target untouched");
    }

    [Test]
    public void ScaleComesFromAvatar_NotTheRoot()
    {
        // Root scale 2, Model scale 14: the avatar is at scale 28, Dealer_Null at 2.
        var aim = BuildDealer(2f, 14f, true);
        const float s = 28f;
        Transform head = aim.animator.GetBoneTransform(HumanBodyBones.Head);
        Assert.That(Vector3.Distance(aim.FaceOrigin, head.position),
            Is.EqualTo(aim.faceOffsetMeters.magnitude * s).Within(1e-3f * s), "face offset scaled by the avatar");

        var cam = CameraAround(aim, "CamFar", 0f, 3f * s);
        aim.AimFor(cam);
        Assert.That(Vector3.Distance(aim.box.position, aim.FaceOrigin),
            Is.EqualTo(aim.distanceMeters * s).Within(1e-3f * s), "box distance scaled by the avatar");
    }

    [Test]
    public void VeryCloseCamera_BoxKeepsMinimumDistanceFromFace()
    {
        var aim = BuildDealer(28f, 1f, true);
        const float s = 28f;
        // 0.15 m in front of the face origin: 0.6 x 0.15 = 0.09 m would put the box into the nose.
        var cam = MakeCamera("CamClose", aim.FaceOrigin + aim.HeadForward * 0.15f * s, aim.FaceOrigin);
        aim.AimFor(cam);
        Assert.That(Vector3.Distance(aim.box.position, aim.FaceOrigin),
            Is.GreaterThanOrEqualTo(aim.minDistanceMeters * s - 1e-3f * s));
    }

    [Test]
    public void RenderingCamera_ReaimsImmediately_IgnoresSceneViewCameras()
    {
        var aim = BuildDealer(28f, 1f, true);
        var camA = CameraAround(aim, "CamA", 40f, 28f);
        var camB = CameraAround(aim, "CamB", -40f, 28f);

        aim.AimForRenderingCamera(camA);
        Assert.That(FrontFacing(aim.box, camA.transform.position), Is.GreaterThan(0.999f), "faces A");
        Assert.That(aim.CoversFaceFor(camA), Is.True);
        Assert.That(FrontFacing(aim.box, camB.transform.position), Is.LessThan(0.99f), "A and B need different poses");

        aim.AimForRenderingCamera(camB);
        Assert.That(FrontFacing(aim.box, camB.transform.position), Is.GreaterThan(0.999f), "re-aimed to B at once");
        Assert.That(aim.CoversFaceFor(camB), Is.True);

        var sceneCam = CameraAround(aim, "SceneViewCam", 0f, 28f);
        sceneCam.cameraType = CameraType.SceneView;
        Vector3 pos = aim.box.position;
        Quaternion rot = aim.box.rotation;
        aim.AimForRenderingCamera(sceneCam);
        Assert.That(aim.box.position, Is.EqualTo(pos), "SceneView camera ignored");
        Assert.That(Quaternion.Angle(aim.box.rotation, rot), Is.LessThan(1e-3f));
    }

    [Test]
    public void AimAndDriveHand_HandTargetsGripOfCurrentCamera()
    {
        var aim = BuildDealer(28f, 1f, true);
        var cam = CameraAround(aim, "CamRight", 30f, 28f);
        NullCameraTarget.Override = cam;
        aim.AimAndDriveHand();
        Transform grip = aim.box.Find("Grip");
        Assert.That(FrontFacing(aim.box, cam.transform.position), Is.GreaterThan(0.999f));
        Assert.That(Vector3.Distance(aim.ikTarget.position, grip.position), Is.LessThan(1e-4f));
        Assert.That(Quaternion.Angle(aim.ikTarget.rotation, grip.rotation * aim.GripToHand), Is.LessThan(1e-2f));
        Vector3 hint = grip.position + aim.animator.transform.rotation * (aim.hintOffsetMeters * 28f);
        Assert.That(Vector3.Distance(aim.ikHint.position, hint), Is.LessThan(1e-3f));
    }
}
