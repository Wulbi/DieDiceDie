using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class DealerNullSceneTests
{
    public const string StandInPrefab = "Assets/Art/Characters/StandIn/Seed-san.vrm";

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
}
