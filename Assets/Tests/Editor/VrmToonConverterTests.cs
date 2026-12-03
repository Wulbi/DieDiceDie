using DieDiceDie.Characters.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class VrmToonConverterTests
{
    const string MToonUrp = "VRM10/Universal Render Pipeline/MToon10";

    static Material MakeMToon()
    {
        var shader = Shader.Find(MToonUrp);
        Assert.That(shader, Is.Not.Null, "MToon10 URP shader missing");
        return new Material(shader);
    }

    [Test]
    public void Map_Cutout_MToon10_CopiesColorsAndCutoff()
    {
        var m = MakeMToon();
        m.SetColor("_Color", new Color(0.9f, 0.85f, 0.95f, 1f));
        m.SetColor("_ShadeColor", new Color(0.6f, 0.5f, 0.7f, 1f));
        m.SetInt("_AlphaMode", 1);
        m.SetFloat("_Cutoff", 0.4f);

        var v = VrmToonConverter.Map(m);

        Assert.That(v.BaseColor, Is.EqualTo(new Color(0.9f, 0.85f, 0.95f, 1f)));
        // Shade follows the casino standard (spec 7; supersedes the plan's Task 5 "copy the MToon shade" expectation):
        // casino tint (0.52,0.40,0.50) re-hued by MToon shade/base = (0.667,0.588,0.737), rescaled to the casino
        // shade luminance 0.4327.
        AssertColor(v.ShadeColor, new Color(0.5585f, 0.3791f, 0.5936f, 1f));
        Assert.That(Luma(v.ShadeColor), Is.EqualTo(CasinoLuma).Within(1e-3f));
        Assert.That(v.AlphaClip, Is.True);
        Assert.That(v.Cutoff, Is.EqualTo(0.4f).Within(1e-4f));
        Object.DestroyImmediate(m);
    }

    [Test]
    public void Map_Opaque_MToon10_NoAlphaClip()
    {
        var m = MakeMToon();
        m.SetInt("_AlphaMode", 0);
        var v = VrmToonConverter.Map(m);
        Assert.That(v.AlphaClip, Is.False);
        Object.DestroyImmediate(m);
    }

    [Test]
    public void Map_Transparent_MToon10_ClipsWithDefaultCutoff()
    {
        var m = MakeMToon();
        m.SetInt("_AlphaMode", 2);
        var v = VrmToonConverter.Map(m);
        Assert.That(v.AlphaClip, Is.True);
        Assert.That(v.Cutoff, Is.EqualTo(0.5f));
        Object.DestroyImmediate(m);
    }

    [Test]
    public void Map_Standard_Cutout_UsesColorAndCutoff()
    {
        var m = new Material(Shader.Find("Standard"));
        m.SetColor("_Color", new Color(0.2f, 0.4f, 0.6f, 1f));
        m.SetFloat("_Mode", 1f);
        m.SetFloat("_Cutoff", 0.3f);

        var v = VrmToonConverter.Map(m);

        Assert.That(v.BaseColor.r, Is.EqualTo(0.2f).Within(1e-4f));
        Assert.That(v.BaseColor.b, Is.EqualTo(0.6f).Within(1e-4f));
        // Was BaseColor x 0.7 (0.14). The shader already multiplies the albedo (incl. _BaseColor) by _ShadeColor,
        // so the shade tint is the casino standard itself, independent of the base colour.
        AssertColor(v.ShadeColor, Casino);
        Assert.That(v.AlphaClip, Is.True);
        Assert.That(v.Cutoff, Is.EqualTo(0.3f).Within(1e-4f));
        Object.DestroyImmediate(m);
    }

    // Casino toon standard: 29 of 37 DieDiceDie/Toon materials under Assets (Casino_*, Dice_*, Tray_*) use this
    // _ShadeColor; the tinted exceptions (Tray_Gold, Casino_Chrome) keep the same luminance.
    static readonly Color Casino = new Color(0.52f, 0.40f, 0.50f, 1f);
    const float CasinoLuma = 0.4327f;

    static float Luma(Color c) { return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b; }

    static void AssertColor(Color actual, Color expected)
    {
        Assert.That(actual.r, Is.EqualTo(expected.r).Within(1e-3f), "r of " + actual);
        Assert.That(actual.g, Is.EqualTo(expected.g).Within(1e-3f), "g of " + actual);
        Assert.That(actual.b, Is.EqualTo(expected.b).Within(1e-3f), "b of " + actual);
        Assert.That(actual.a, Is.EqualTo(1f).Within(1e-3f), "a of " + actual);
    }

    [Test]
    public void Map_MToonNeutralOrBlackShade_UsesCasinoShade()
    {
        // robo_face / eye_trans style: shade == base means "no shading band" in MToon; here it gets the casino band.
        var m = MakeMToon();
        m.SetColor("_Color", new Color(0.8f, 0.8f, 0.8f, 1f));
        m.SetColor("_ShadeColor", new Color(0.8f, 0.8f, 0.8f, 1f));
        AssertColor(VrmToonConverter.Map(m).ShadeColor, Casino);
        m.SetColor("_ShadeColor", Color.black);
        AssertColor(VrmToonConverter.Map(m).ShadeColor, Casino);
        Object.DestroyImmediate(m);
    }

    [Test]
    public void Map_MToonWarmShade_KeepsHueAtCasinoDepth()
    {
        // body_bake style skin: white base, warm shade (1, 0.81, 0.74) -> warmer than the casino tint, same depth.
        var m = MakeMToon();
        m.SetColor("_Color", Color.white);
        m.SetColor("_ShadeColor", new Color(1f, 0.81f, 0.74f, 1f));
        var c = VrmToonConverter.Map(m).ShadeColor;
        AssertColor(c, new Color(0.6098f, 0.3800f, 0.4339f, 1f));
        Assert.That(Luma(c), Is.EqualTo(CasinoLuma).Within(1e-3f));
        Assert.That(c.r / c.b, Is.GreaterThan(Casino.r / Casino.b), "warmer than the casino tint");
        Object.DestroyImmediate(m);
    }

    [Test]
    public void StandInToonMaterials_UseCasinoShadeDepth()
    {
        const string dir = "Assets/Art/Characters/StandIn/ToonMaterials";
        var guids = AssetDatabase.FindAssets("t:Material", new[] { dir });
        Assert.That(guids.Length, Is.GreaterThan(0), dir);
        foreach (var g in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.That(mat.shader.name, Is.EqualTo("DieDiceDie/Toon"), path);
            Assert.That(Luma(mat.GetColor("_ShadeColor")), Is.EqualTo(CasinoLuma).Within(0.01f),
                path + " _ShadeColor " + mat.GetColor("_ShadeColor"));
        }
    }

    const string TempFolder = "Assets/__ToonConvTest";

    [TearDown]
    public void TearDown()
    {
        if (AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.DeleteAsset(TempFolder);
    }

    [Test]
    public void ConvertAll_SameNames_DistinctAssets_DoubleSided_ReusedOnRerun()
    {
        var a = MakeMToon(); a.name = "Hair"; a.SetInt("_DoubleSided", 1);
        var b = new Material(Shader.Find("Standard")); b.name = "Hair";
        var root = new GameObject("root");
        var ra = GameObject.CreatePrimitive(PrimitiveType.Cube); ra.transform.SetParent(root.transform);
        var rb = GameObject.CreatePrimitive(PrimitiveType.Cube); rb.transform.SetParent(root.transform);
        ra.GetComponent<Renderer>().sharedMaterial = a;
        rb.GetComponent<Renderer>().sharedMaterial = b;
        var srcShaderA = a.shader; var srcShaderB = b.shader;

        int n = VrmToonConverter.ConvertAll(root, TempFolder);

        Assert.That(n, Is.EqualTo(2));
        var ma = ra.GetComponent<Renderer>().sharedMaterial;
        var mb = rb.GetComponent<Renderer>().sharedMaterial;
        Assert.That(ma, Is.Not.SameAs(mb));
        Assert.That(ma.shader.name, Is.EqualTo("DieDiceDie/Toon"));
        Assert.That(ma.GetFloat("_Cull"), Is.EqualTo(0f));
        Assert.That(mb.GetFloat("_Cull"), Is.EqualTo(2f));
        AssertColor(mb.GetColor("_ShadeColor"), Casino);
        string pa = AssetDatabase.GetAssetPath(ma), pb = AssetDatabase.GetAssetPath(mb);
        Assert.That(pa, Is.Not.EqualTo(pb));
        Assert.That(a.shader, Is.SameAs(srcShaderA));
        Assert.That(b.shader, Is.SameAs(srcShaderB));
        int files = AssetDatabase.FindAssets("t:Material", new[] { TempFolder }).Length;
        Assert.That(files, Is.EqualTo(2));

        // re-run on a fresh instance with the same sources: same paths, no new files
        ra.GetComponent<Renderer>().sharedMaterial = a;
        rb.GetComponent<Renderer>().sharedMaterial = b;
        VrmToonConverter.ConvertAll(root, TempFolder);
        Assert.That(AssetDatabase.GetAssetPath(ra.GetComponent<Renderer>().sharedMaterial), Is.EqualTo(pa));
        Assert.That(AssetDatabase.GetAssetPath(rb.GetComponent<Renderer>().sharedMaterial), Is.EqualTo(pb));
        Assert.That(AssetDatabase.FindAssets("t:Material", new[] { TempFolder }).Length, Is.EqualTo(2));

        Object.DestroyImmediate(root); Object.DestroyImmediate(a); Object.DestroyImmediate(b);
    }

    [Test]
    public void ConvertAll_SourceAssetInOutFolder_IsNotModified()
    {
        AssetDatabase.CreateFolder("Assets", "__ToonConvTest");
        var src = new Material(Shader.Find("Standard")) { name = "Skin" };
        AssetDatabase.CreateAsset(src, TempFolder + "/Skin.mat");
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.GetComponent<Renderer>().sharedMaterial = src;

        VrmToonConverter.ConvertAll(go, TempFolder);

        Assert.That(src.shader.name, Is.EqualTo("Standard"));
        var dst = go.GetComponent<Renderer>().sharedMaterial;
        Assert.That(dst, Is.Not.SameAs(src));
        Assert.That(AssetDatabase.GetAssetPath(dst), Is.Not.EqualTo(TempFolder + "/Skin.mat"));
        Object.DestroyImmediate(go);
    }
}
