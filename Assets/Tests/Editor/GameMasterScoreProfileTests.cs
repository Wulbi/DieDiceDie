using DieDiceDie.Score;
using NUnit.Framework;
using UnityEngine;

public class GameMasterScoreProfileTests
{
    const int Slots = 6;

    static GameMasterScoreProfile Load()
    {
        var profile = Resources.Load<GameMasterScoreProfile>("GameMasterScoreProfile");
        Assert.That(profile, Is.Not.Null);
        return profile;
    }

    [TestCase(1, "Standard")]
    [TestCase(3, "Standard")]
    [TestCase(4, "Tactical")]
    [TestCase(7, "Tactical")]
    [TestCase(8, "Veteran")]
    [TestCase(10, "Veteran")]
    public void DuelNumberSelectsItsBand(int duel, string expected)
    {
        var profile = Load();
        for (int seed = 0; seed < 50; seed++)
        {
            Assert.That(profile.TrySelectBand(new System.Random(seed), Slots, duel, out var band), Is.True);
            Assert.That(band.DisplayName, Is.EqualTo(expected));
            Assert.That(duel, Is.InRange(band.MinDuel, band.MaxDuel));
        }
    }

    [TestCase(0)]
    [TestCase(11)]
    public void DuelBeyondConfiguredRangeSelectsNothing(int duel)
    {
        Assert.That(Load().TrySelectBand(new System.Random(1), Slots, duel, out var band), Is.False);
        Assert.That(band, Is.Null);
    }

    [Test]
    public void SameSeedSelectsSameBands()
    {
        var profile = Load();
        var first = new System.Random(1234);
        var second = new System.Random(1234);
        for (int duel = 1; duel <= 10; duel++)
        {
            profile.TrySelectBand(first, Slots, duel, out var a);
            profile.TrySelectBand(second, Slots, duel, out var b);
            Assert.That(a, Is.SameAs(b));
        }
    }
}
