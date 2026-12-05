using System.Collections.Generic;
using System.IO;
using DieDiceDie.Stickers;
using NUnit.Framework;

public class StickerHitCurveTests
{
    const int Trials = 20000;
    const int Seed = 12345;
    const int MaxPrints = 10;

    static double[] Curve(StickerModules modules, int startPity)
    {
        var t = new StickerTuning { modules = modules };
        var profile = StickerTestProfiles.PencilTwoSlots();
        return StickerHitCurve.Compute(profile, startPity, t, MaxPrints, Trials, Seed);
    }

    [Test]
    public void None_FirstPrint_MatchesAnalytic()
    {
        // Top tier = 4 stickers of 28; P(at least one in 3 draws) = 1 - C(24,3)/C(28,3).
        double expected = 1.0 - (24.0 * 23 * 22) / (28.0 * 27 * 26);
        Assert.That(Curve(StickerModules.None, 0)[0], Is.EqualTo(expected).Within(0.015));
    }

    [Test]
    public void Curves_AreNonDecreasing()
    {
        foreach (var m in new[] { StickerModules.None, StickerModules.Strategy, StickerModules.Pity,
                     StickerModules.Reject, StickerModules.All })
        {
            var c = Curve(m, 0);
            for (int i = 1; i < c.Length; i++)
                Assert.That(c[i], Is.GreaterThanOrEqualTo(c[i - 1]), $"{m} k={i + 1}");
        }
    }

    [Test]
    public void All_BeatsNone_FromSecondPrint()
    {
        var none = Curve(StickerModules.None, 0);
        var all = Curve(StickerModules.All, 0);
        for (int k = 2; k <= 10; k++)
            Assert.That(all[k - 1], Is.GreaterThan(none[k - 1]), $"k={k}");
    }

    [Test]
    public void Pity_StartPityRaisesFirstPrint()
    {
        Assert.That(Curve(StickerModules.Pity, 4)[0], Is.GreaterThan(Curve(StickerModules.Pity, 0)[0]));
    }

    [Test]
    public void Compute_IsReproducible()
    {
        Assert.That(Curve(StickerModules.All, 2), Is.EqualTo(Curve(StickerModules.All, 2)));
    }

    [Test]
    public void WriteCsv_UsesHeaderInvariantFormatAndLf()
    {
        var sw = new StringWriter();
        StickerHitCurve.WriteCsv(sw, new[] { ("card", "all", 2, new[] { 0.5, 0.25 }) });
        Assert.That(sw.ToString(), Is.EqualTo(
            "scorecard,condition,start_pity,k,hit_rate\ncard,all,2,1,0.5000\ncard,all,2,2,0.2500\n"));
    }

    [Test]
    public void FirstPrint_SharesRandomStreamsAcrossConditions()
    {
        double none = Curve(StickerModules.None, 0)[0];
        Assert.That(Curve(StickerModules.Pity, 0)[0], Is.EqualTo(none));
        Assert.That(Curve(StickerModules.Reject, 0)[0], Is.EqualTo(none));
        Assert.That(Curve(StickerModules.All, 0)[0], Is.EqualTo(Curve(StickerModules.Strategy, 0)[0]));
    }

    [Test]
    public void WriteThesisCsv_Smoke_HasAllKeysAndRows()
    {
        var sw = new StringWriter();
        StickerHitCurve.WriteThesisCsv(sw, 10, Seed);
        var lines = sw.ToString().Split(new[] { '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        Assert.That(lines.Length, Is.EqualTo(451));
        Assert.That(lines[0], Is.EqualTo(StickerHitCurve.CsvHeader));
        var ks = new Dictionary<string, HashSet<int>>();
        for (int i = 1; i < lines.Length; i++)
        {
            var f = lines[i].Split(',');
            string key = f[0] + "|" + f[1] + "|" + f[2];
            if (!ks.ContainsKey(key)) ks[key] = new HashSet<int>();
            ks[key].Add(int.Parse(f[3]));
        }
        Assert.That(ks.Count, Is.EqualTo(45));
        foreach (var kv in ks) Assert.That(kv.Value.Count, Is.EqualTo(10), kv.Key);
    }

    [Test, Explicit("Regenerates docs/thesis/data/sticker_hit_curves.csv (20000 trials, seed 12345).")]
    public void RegenerateThesisCsv()
    {
        string root = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
        string path = Path.Combine(root, "docs", "thesis", "data", "sticker_hit_curves.csv");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var sw = new StringWriter();
        StickerHitCurve.WriteThesisCsv(sw, Trials, Seed);
        File.WriteAllText(path, sw.ToString().Replace("
", "
"), new System.Text.UTF8Encoding(false));
    }
}
