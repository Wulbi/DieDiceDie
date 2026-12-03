using DieDiceDie.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.SceneManagement;

public class DealerNullSceneTests
{
    public const string StandInPrefab = "Assets/Art/Characters/StandIn/Seed-san.vrm";
    const string ScenePath = "Assets/Scenes/CasinoBackdrop.unity";
    const string EnvPrefab = "Assets/Art/Casino/Prefabs/Casino_Environment.prefab";
    const string ControllerPath = "Assets/Art/Characters/Null/Null.controller";

    Scene scene;
    bool openedHere;

    [SetUp]
    public void OpenCasino()
    {
        scene = SceneManager.GetSceneByPath(ScenePath);
        openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
    }

    [TearDown]
    public void CloseCasino()
    {
        if (openedHere && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
    }

    GameObject Dealer()
    {
        foreach (var r in scene.GetRootGameObjects())
            if (r.name == "Dealer_Null") return r;
        return null;
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t)
        {
            var f = FindDeep(c, name);
            if (f != null) return f;
        }
        return null;
    }

    static T Named<T>(GameObject root, string name) where T : Component
    {
        foreach (var c in root.GetComponentsInChildren<T>(true))
            if (c.name == name) return c;
        return null;
    }

    [Test]
    public void StandInIsValidHumanoidWithFingers()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(StandInPrefab);
        Assert.That(go, Is.Not.Null, "stand-in asset missing: " + StandInPrefab);
        var anim = go.GetComponentInChildren<Animator>();
        Assert.That(anim, Is.Not.Null);
        Assert.That(anim.avatar.isValid && anim.avatar.isHuman);
        var inst = (GameObject)Object.Instantiate(go);
        var a = inst.GetComponentInChildren<Animator>();
        Assert.That(a.GetBoneTransform(HumanBodyBones.Head), Is.Not.Null);
        Assert.That(a.GetBoneTransform(HumanBodyBones.RightIndexProximal), Is.Not.Null);
        Object.DestroyImmediate(inst);
    }

    [Test]
    public void DealerNullStandsBehindTable()
    {
        var d = Dealer();
        Assert.That(d, Is.Not.Null, "Dealer_Null root missing in " + ScenePath);
        var t = d.transform;
        Assert.That(Vector3.Distance(t.position, new Vector3(10.1f, -22.01f, 21.0f)), Is.LessThan(0.1f),
            "position " + t.position);
        Assert.That(Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y, 180f)), Is.LessThan(0.5f));
        Assert.That(t.lossyScale.x, Is.EqualTo(28f).Within(0.01f));
        Assert.That(t.Find("Model"), Is.Not.Null, "Model child");
        Assert.That(t.Find("CensorBox"), Is.Not.Null, "CensorBox must be a direct child of Dealer_Null");
    }

    [Test]
    public void ArmchairRemovedFromEnvironment()
    {
        var envAsset = AssetDatabase.LoadAssetAtPath<GameObject>(EnvPrefab);
        Assert.That(envAsset, Is.Not.Null);
        Assert.That(FindDeep(envAsset.transform, "DealerArmchair"), Is.Null, "DealerArmchair still in prefab");
        Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Casino/Prefabs/Props/Casino_Armchair.prefab"),
            Is.Not.Null, "keep the Casino_Armchair prop prefab");

        Transform env = null;
        foreach (var r in scene.GetRootGameObjects())
            if (env == null) env = FindDeep(r.transform, "Casino_Environment");
        Assert.That(env, Is.Not.Null, "Casino_Environment in scene");
        Assert.That(FindDeep(env, "DealerArmchair"), Is.Null, "DealerArmchair still in scene");
    }

    [Test]
    public void RigTargetsRightArm()
    {
        var d = Dealer();
        Assert.That(d, Is.Not.Null);
        var animator = d.GetComponentInChildren<Animator>();
        Assert.That(animator, Is.Not.Null);
        var ik = Named<TwoBoneIKConstraint>(d, "RightArmIK");
        Assert.That(ik, Is.Not.Null, "RightArmIK");
        Assert.That(ik.data.root, Is.EqualTo(animator.GetBoneTransform(HumanBodyBones.RightUpperArm)));
        Assert.That(ik.data.mid, Is.EqualTo(animator.GetBoneTransform(HumanBodyBones.RightLowerArm)));
        Assert.That(ik.data.tip, Is.EqualTo(animator.GetBoneTransform(HumanBodyBones.RightHand)));
        Assert.That(ik.data.target, Is.Not.Null);
        Assert.That(ik.data.target.name, Is.EqualTo("IKTarget"));
        Assert.That(ik.data.hint, Is.Not.Null);
        Assert.That(ik.data.hint.name, Is.EqualTo("IKHint"));
        Assert.That(ik.weight, Is.EqualTo(1f));

        var builder = animator.GetComponent<RigBuilder>();
        Assert.That(builder, Is.Not.Null, "RigBuilder must sit on the Animator's GameObject");
        var rig = ik.GetComponentInParent<Rig>();
        Assert.That(rig, Is.Not.Null);
        Assert.That(rig.transform.IsChildOf(animator.transform), "Rig must be inside the Animator hierarchy");
        Assert.That(builder.layers.Exists(l => l.rig == rig && l.active), "Rig registered as an active layer");

        var aim = d.GetComponent<CensorBoxAim>();
        Assert.That(aim, Is.Not.Null, "CensorBoxAim on Dealer_Null");
        Assert.That(aim.animator, Is.EqualTo(animator));
        Assert.That(aim.box, Is.EqualTo(d.transform.Find("CensorBox")));
        Assert.That(aim.ikTarget, Is.EqualTo(ik.data.target));
        Assert.That(aim.ikHint, Is.EqualTo(ik.data.hint));
    }

    [Test]
    public void LeftArmIKReadyButOff()
    {
        var d = Dealer();
        Assert.That(d, Is.Not.Null);
        var animator = d.GetComponentInChildren<Animator>();
        var ik = Named<TwoBoneIKConstraint>(d, "LeftArmIK");
        Assert.That(ik, Is.Not.Null, "LeftArmIK");
        Assert.That(ik.data.root, Is.EqualTo(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm)));
        Assert.That(ik.data.tip, Is.EqualTo(animator.GetBoneTransform(HumanBodyBones.LeftHand)));
        Assert.That(ik.weight, Is.EqualTo(0f));
    }

    [Test]
    public void AnimatorUsesNullControllerWithRightArmLayer()
    {
        var d = Dealer();
        Assert.That(d, Is.Not.Null);
        var animator = d.GetComponentInChildren<Animator>();
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        Assert.That(ctrl, Is.Not.Null, ControllerPath);
        Assert.That(ctrl.name, Is.EqualTo("Null"));
        Assert.That(animator.runtimeAnimatorController, Is.EqualTo(ctrl));
        Assert.That(ctrl.layers.Length, Is.GreaterThanOrEqualTo(2));

        var arm = System.Array.Find(ctrl.layers, l => l.name == "RightArm");
        Assert.That(arm, Is.Not.Null, "RightArm layer");
        Assert.That(arm.defaultWeight, Is.EqualTo(1f));
        Assert.That(arm.avatarMask, Is.Not.Null);
        Assert.That(arm.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm));
        Assert.That(arm.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Head), Is.False);
        Assert.That(arm.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm), Is.False);
        var clip = arm.stateMachine.defaultState != null ? arm.stateMachine.defaultState.motion as AnimationClip : null;
        Assert.That(clip, Is.Not.Null, "RightArm default state plays a clip");
        Assert.That(clip.name, Is.EqualTo("Null_RightArm_HoldBox"));
        Assert.That(clip.humanMotion, "clip is built from Humanoid muscle curves");
    }

    [Test]
    public void SceneModelHasNoBoneTransformOverrides()
    {
        var d = Dealer();
        Assert.That(d, Is.Not.Null);
        var model = d.transform.Find("Model").gameObject;
        var bones = new System.Collections.Generic.List<string>();
        foreach (var m in PrefabUtility.GetPropertyModifications(model))
        {
            var t = m.target as Transform;
            if (t == null || t.parent == null) continue; // the instance root's placement is expected
            if (m.propertyPath.StartsWith("m_Local") && !bones.Contains(t.name)) bones.Add(t.name);
        }
        Assert.That(bones, Is.Empty, "bone overrides on Model: " + string.Join(", ", bones));
    }

    [Test]
    public void CalibrationIgnoresCurrentBonePose()
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(StandInPrefab);
        var root = new GameObject("CalibrationDealer");
        try
        {
            root.transform.SetPositionAndRotation(new Vector3(10.1f, -22.01f, 21f), Quaternion.Euler(0f, 180f, 0f));
            root.transform.localScale = Vector3.one * 28f;
            var model = (GameObject)Object.Instantiate(src, root.transform, false);
            var box = new GameObject("CensorBox");
            box.transform.SetParent(root.transform, false);
            new GameObject("Grip").transform.SetParent(box.transform, false);
            var aim = root.AddComponent<CensorBoxAim>();
            aim.animator = model.GetComponent<Animator>();
            aim.box = box.transform;

            aim.Calibrate();
            Vector3 f0 = aim.HeadLocalForward, u0 = aim.HeadLocalUp;
            Quaternion g0 = aim.GripToHand;
            // Seed-san's head rest rotation is ~identity in body space.
            Assert.That(Vector3.Angle(f0, Vector3.forward), Is.LessThan(5f));

            HumanBodyBones[] disturbed =
            {
                HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Neck,
                HumanBodyBones.Head, HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm,
                HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.RightIndexProximal,
                HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightLittleProximal,
            };
            foreach (var b in disturbed)
            {
                var t = aim.animator.GetBoneTransform(b);
                if (t != null) t.localRotation *= Quaternion.Euler(25f, -40f, 15f);
            }
            aim.Calibrate();

            Assert.That(Vector3.Angle(aim.HeadLocalForward, f0), Is.LessThan(0.01f), "head forward moved");
            Assert.That(Vector3.Angle(aim.HeadLocalUp, u0), Is.LessThan(0.01f), "head up moved");
            Assert.That(Quaternion.Angle(aim.GripToHand, g0), Is.LessThan(0.01f), "gripToHand moved");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
