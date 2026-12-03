using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class CensorBoxPrefabTests
{
    [Test] public void CensorBoxHasPartsAndSize()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/Null/Props/CensorBox.prefab");
        Assert.That(go, Is.Not.Null);
        Assert.That(go.transform.Find("Grip"), Is.Not.Null);
        Assert.That(go.transform.Find("Frame"), Is.Not.Null);
        Assert.That(go.transform.Find("Label").GetComponent<TMPro.TextMeshPro>().text, Is.EqualTo("CENSORED"));
        var size = go.transform.Find("Body").GetComponent<MeshFilter>().sharedMesh.bounds.size;
        Assert.That(size.x, Is.EqualTo(0.5f).Within(0.01f));
        Assert.That(size.y, Is.EqualTo(0.22f).Within(0.01f));
        Assert.That(size.z, Is.EqualTo(0.04f).Within(0.005f));
    }

    // Cross-task contract with CensorBoxAim / assemble_dealer.cs: the Grip is the dealer's right-hand wrist point
    // (box +X is the camera's right = the dealer's LEFT, so the right hand sits at -X), the text faces local -Z,
    // and the box renders with the casino toon shader.
    [Test] public void CensorBoxContract_GripLabelShader()
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/Null/Props/CensorBox.prefab");
        Assert.That(go, Is.Not.Null);
        var grip = go.transform.Find("Grip").localPosition;
        Assert.That(Vector3.Distance(grip, new Vector3(-0.17f, -0.07f, 0.045f)), Is.LessThan(1e-3f), "Grip " + grip);
        Assert.That(go.transform.Find("Label").localPosition.z, Is.LessThan(0f), "Label on the front (-Z) face");
        var body = go.transform.Find("Body").GetComponent<MeshRenderer>();
        Assert.That(body.sharedMaterial, Is.Not.Null);
        Assert.That(body.sharedMaterial.shader.name, Is.EqualTo("DieDiceDie/Toon"));
    }
}
