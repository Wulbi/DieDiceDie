using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>The Tripo-generated dealer Null model: the things a wrong export would break silently.</summary>
public class NullModelTests
{
    public const string ModelPath = "Assets/Art/Characters/Null/Model/Null.fbx";
    const string ScenePath = "Assets/Scenes/CasinoBackdrop.unity";
    const string ToonDir = "Assets/Art/Characters/Null/ToonMaterials";
    const string ToonShader = "DieDiceDie/Toon";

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

    // Opens CasinoBackdrop additively when it is not loaded (same pattern as DealerNullSceneTests) and hands over
    // Dealer_Null/Model.
    static void WithDealerModel(System.Action<GameObject> check)
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            GameObject dealer = null;
            foreach (var r in scene.GetRootGameObjects())
                if (r.name == "Dealer_Null") dealer = r;
            Assert.That(dealer, Is.Not.Null, "Dealer_Null root missing in " + ScenePath);
            var model = dealer.transform.Find("Model");
            Assert.That(model, Is.Not.Null, "Model child");
            check(model.gameObject);
        }
        finally
        {
            if (openedHere && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void Dealer_UsesNullModel()
    {
        WithDealerModel(model =>
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(model);
            Assert.That(AssetDatabase.GetAssetPath(source), Is.EqualTo(ModelPath));
            Assert.That(model.transform.localScale, Is.EqualTo(Vector3.one));
        });
    }

    [Test]
    public void Dealer_NullRenderersUseToonShader()
    {
        WithDealerModel(model =>
        {
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers.Length, Is.GreaterThan(0), "no renderers");
            foreach (var r in renderers)
                foreach (var m in r.sharedMaterials)
                {
                    Assert.That(m, Is.Not.Null, r.name + " has an empty material slot");
                    Assert.That(m.shader.name, Is.EqualTo(ToonShader), r.name + " / " + m.name);
                    Assert.That(AssetDatabase.GetAssetPath(m), Does.StartWith(ToonDir + "/"), r.name + " / " + m.name);
                }
        });
    }

    static float Luma(Color c)
    {
        return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
    }

    [Test]
    public void NullToonMaterials_UseCasinoShadeDepth()
    {
        var guids = AssetDatabase.FindAssets("t:Material", new[] { ToonDir });
        Assert.That(guids.Length, Is.GreaterThan(0), ToonDir);
        float casinoLuma = Luma(DieDiceDie.Characters.Editor.VrmToonConverter.CasinoShadeTint);
        foreach (var g in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.That(mat.shader.name, Is.EqualTo(ToonShader), path);
            Assert.That(Luma(mat.GetColor("_ShadeColor")), Is.EqualTo(casinoLuma).Within(0.01f),
                path + " _ShadeColor " + mat.GetColor("_ShadeColor"));
        }
    }
}
