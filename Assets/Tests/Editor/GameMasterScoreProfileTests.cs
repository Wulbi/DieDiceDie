using System.Collections.Generic;
using DieDiceDie.Dice;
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
    [TestCase(2, "Skilled")]
    [TestCase(3, "Tactical")]
    [TestCase(4, "Expert")]
    [TestCase(5, "Veteran")]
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
    [TestCase(6)]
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
        for (int duel = 1; duel <= 5; duel++)
        {
            profile.TrySelectBand(first, Slots, duel, out var a);
            profile.TrySelectBand(second, Slots, duel, out var b);
            Assert.That(a, Is.SameAs(b));
        }
    }

    static GameMasterScoreProfile BuildProfile(int diceCount, int groups, int perGroup)
    {
        var shipped = new List<Die>();
        Assert.That(Load().TrySelectBand(new System.Random(0), Slots, 1, out var band), Is.True);
        band.CopyDiceTo(shipped);
        int id = shipped[0].GetInstanceID();

        var sb = new System.Text.StringBuilder();
        sb.Append("{\"bands\":[{\"displayName\":\"Six\",\"selectionWeight\":1,\"minTargetScore\":1,")
          .Append("\"maxTargetScore\":2,\"minDuel\":1,\"maxDuel\":10,\"diceCount\":").Append(diceCount)
          .Append(",\"categories\":[0,1,2,3,4,5],\"dice\":[");
        for (int i = 0; i < groups; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append("{\"prefab\":{\"instanceID\":").Append(id).Append("},\"count\":").Append(perGroup).Append('}');
        }
        sb.Append("]}]}");

        var profile = ScriptableObject.CreateInstance<GameMasterScoreProfile>();
        JsonUtility.FromJsonOverwrite(sb.ToString(), profile);
        return profile;
    }

    [Test]
    public void SixDiceBandValidWhenCountSix()
    {
        var profile = BuildProfile(6, 6, 1);
        Assert.That(profile.TrySelectBand(new System.Random(1), Slots, 1, out var band), Is.True);
        Assert.That(band.DiceCount, Is.EqualTo(6));
        Object.DestroyImmediate(profile);
    }

    [Test]
    public void SixDiceBandInvalidWhenCountFive()
    {
        var profile = BuildProfile(5, 6, 1);
        Assert.That(profile.TrySelectBand(new System.Random(1), Slots, 1, out _), Is.False);
        Object.DestroyImmediate(profile);
    }

    // One band per duel (SimBands.Default): duels 1, 3 and 5 roll six dice, duels 2 and 4 roll five.
    [TestCase(1, 6)]
    [TestCase(2, 5)]
    [TestCase(3, 6)]
    [TestCase(4, 5)]
    [TestCase(5, 6)]
    public void ShippedProfileDiceCount(int duel, int expected)
    {
        Assert.That(Load().TrySelectBand(new System.Random(duel), Slots, duel, out var band), Is.True);
        Assert.That(band.DiceCount, Is.EqualTo(expected), band.DisplayName);
    }
}
