using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class CensorBoxPrefabTests
{
    const string PrefabPath = "Assets/Art/Characters/Null/Props/CensorBox.prefab";
    /// <summary>Right-hand wrist point on the box (box-local meters); shared with CensorBoxAimTests.</summary>
    public static readonly Vector3 GripLocal = new Vector3(-0.24f, -0.075f, -0.03f);
    static readonly Vector3 Size = new Vector3(0.36f, 0.12f, 0.02f);

    [Test] public void CensorBoxHasPartsAndSize()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Assert.That(go, Is.Not.Null);
        Assert.That(go.transform.Find("Grip"), Is.Not.Null);
        Assert.That(go.transform.Find("Frame"), Is.Not.Null);
        Assert.That(go.transform.Find("Label").GetComponent<TMPro.TextMeshPro>().text, Is.EqualTo("CENSORED"));
        var size = go.transform.Find("Body").GetComponent<MeshFilter>().sharedMesh.bounds.size;
        Assert.That(size.x, Is.EqualTo(Size.x).Within(0.005f));
        Assert.That(size.y, Is.EqualTo(Size.y).Within(0.005f));
        Assert.That(size.z, Is.EqualTo(Size.z).Within(0.003f));
    }

    // The box prefab and CensorBoxAim's defaults describe the same board.
    [Test] public void CensorBoxSizeMatchesAimDefaults()
    {
        var host = new GameObject("AimDefaults");
        try
        {
            var aim = host.AddComponent<DieDiceDie.Characters.CensorBoxAim>();
            Assert.That(aim.boxSizeMeters.x, Is.EqualTo(Size.x).Within(1e-4f));
            Assert.That(aim.boxSizeMeters.y, Is.EqualTo(Size.y).Within(1e-4f));
        }
        finally { Object.DestroyImmediate(host); }
    }

    // Cross-task contract with CensorBoxAim / assemble_dealer.cs: the Grip is the dealer's right-hand wrist point.
    // Box +X is the camera's right = the dealer's LEFT, so her right hand takes the -X end: the wrist sits just
    // outside that end, the fingers reach in over the front (-Z) face and the thumb goes behind. The text faces
    // local -Z and the box renders with the casino toon shader.
    [Test] public void CensorBoxContract_GripLabelShader()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Assert.That(go, Is.Not.Null);
        var grip = go.transform.Find("Grip").localPosition;
        Assert.That(Vector3.Distance(grip, GripLocal), Is.LessThan(1e-3f), "Grip " + grip);
        Assert.That(grip.x, Is.LessThan(-Size.x * 0.5f), "wrist outside the -X end");
        Assert.That(grip.x, Is.GreaterThan(-Size.x * 0.5f - 0.076f), "knuckles reach the board (wrist to knuckle 0.076)");
        Assert.That(grip.z, Is.LessThan(-Size.z * 0.5f), "Grip in front of the board");
        Assert.That(go.transform.Find("Label").localPosition.z, Is.LessThan(0f), "Label on the front (-Z) face");
        var body = go.transform.Find("Body").GetComponent<MeshRenderer>();
        Assert.That(body.sharedMaterial, Is.Not.Null);
        Assert.That(body.sharedMaterial.shader.name, Is.EqualTo("DieDiceDie/Toon"));
    }
}
