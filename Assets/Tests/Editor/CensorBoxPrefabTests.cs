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
}
