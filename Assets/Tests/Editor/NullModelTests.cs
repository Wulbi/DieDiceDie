using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>The Tripo-generated dealer Null model: the things a wrong export would break silently.</summary>
public class NullModelTests
{
    public const string ModelPath = "Assets/Art/Characters/Null/Model/Null.fbx";

    GameObject instance;

    [TearDown]
    public void DestroyInstance()
    {
        if (instance != null) Object.DestroyImmediate(instance);
    }

    static GameObject Prefab()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        Assert.That(prefab, Is.Not.Null, "missing model: " + ModelPath);
        return prefab;
    }

    Animator Spawn()
    {
        instance = Object.Instantiate(Prefab());
        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var animator = instance.GetComponent<Animator>();
        Assert.That(animator, Is.Not.Null, "no Animator on the model root");
        return animator;
    }

    [Test]
    public void NullModel_IsValidHumanoid()
    {
        var prefab = Prefab();
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.Human));
        var avatar = prefab.GetComponent<Animator>().avatar;
        Assert.That(avatar, Is.Not.Null, "no Avatar");
        Assert.That(avatar.isValid, "Avatar is not valid");
        Assert.That(avatar.isHuman, "Avatar is not Humanoid");
    }

    // A Humanoid avatar is valid without fingers, and the dealer's hands are what the game shows.
    [Test]
    public void NullModel_HasFingerBonesOnBothHands()
    {
        var animator = Spawn();
        var bones = new[]
        {
            HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftMiddleProximal,
            HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftLittleProximal,
            HumanBodyBones.RightThumbProximal, HumanBodyBones.RightIndexProximal, HumanBodyBones.RightMiddleProximal,
            HumanBodyBones.RightRingProximal, HumanBodyBones.RightLittleProximal,
        };
        foreach (var b in bones)
            Assert.That(animator.GetBoneTransform(b), Is.Not.Null, "finger bone not mapped: " + b);
    }

    // CensorBoxAim reads the model's lossyScale, so the height has to come from the importer, not the transform.
    [Test]
    public void NullModel_Is165cmAtUnitScale()
    {
        Spawn();
        Assert.That(instance.transform.localScale, Is.EqualTo(Vector3.one));
        // Measured on the vertices: SkinnedMeshRenderer.bounds is a padded bone-space box (about 8% too tall here).
        float minY = float.MaxValue, maxY = float.MinValue;
        foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (smr.sharedMesh == null) continue;
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var localToWorld = smr.transform.localToWorldMatrix;
            foreach (var v in baked.vertices)
            {
                float y = localToWorld.MultiplyPoint3x4(v).y;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            Object.DestroyImmediate(baked);
        }
        Assert.That(maxY, Is.GreaterThan(minY), "no skinned mesh vertices");
        Assert.That(maxY - minY, Is.EqualTo(1.65f).Within(0.03f), "height");
        Assert.That(minY, Is.EqualTo(0f).Within(0.02f), "feet on the ground");
    }

    // Facing +Z in Unity puts the right hand on +X; a model imported backwards flips the sign.
    [Test]
    public void NullModel_FacesPlusZ()
    {
        var animator = Spawn();
        var right = animator.GetBoneTransform(HumanBodyBones.RightHand);
        var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        Assert.That(right, Is.Not.Null, "RightHand");
        Assert.That(left, Is.Not.Null, "LeftHand");
        Assert.That(right.position.x, Is.GreaterThan(left.position.x + 0.5f),
            "right hand x " + right.position.x + " vs left hand x " + left.position.x);
    }

    [Test]
    public void NullModel_TriangleBudget()
    {
        Spawn();
        long triangles = 0;
        foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            if (smr.sharedMesh != null) triangles += smr.sharedMesh.triangles.Length / 3;
        foreach (var mf in instance.GetComponentsInChildren<MeshFilter>())
            if (mf.sharedMesh != null) triangles += mf.sharedMesh.triangles.Length / 3;
        Assert.That(triangles, Is.GreaterThan(0), "no meshes");
        Assert.That(triangles, Is.LessThanOrEqualTo(80000), "triangle count");
    }
}
