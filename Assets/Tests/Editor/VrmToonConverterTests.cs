using DieDiceDie.Characters.Editor;
using NUnit.Framework;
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
        Assert.That(v.ShadeColor, Is.EqualTo(new Color(0.6f, 0.5f, 0.7f, 1f)));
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
        Assert.That(v.ShadeColor.r, Is.EqualTo(0.14f).Within(1e-4f));
        Assert.That(v.AlphaClip, Is.True);
        Assert.That(v.Cutoff, Is.EqualTo(0.3f).Within(1e-4f));
        Object.DestroyImmediate(m);
    }
}
