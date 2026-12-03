using System;
using System.Collections.Generic;
using DieDiceDie.Rolls;
using DieDiceDie.Score;
using GameLogic.Enum;
using NUnit.Framework;

public class GameMasterTurnPlannerTests
{
    static readonly YachtPointEnum[] Categories =
    {
        YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
        YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES
    };

    static List<int[]> FiveD6()
    {
        var dice = new List<int[]>();
        for (int i = 0; i < 5; i++)
            dice.Add(new[] { 1, 2, 3, 4, 5, 6 });
        return dice;
    }

    static int[] Plan(int seed, int targetScore, int rerollLimit, List<RollResolution> rolls, out int rerollsUsed)
    {
        return GameMasterTurnPlanner.PlanFaces(FiveD6(), Categories, new ScorecardState(Categories.Length),
            targetScore, rerollLimit, RollResolver.Uniform(), new RollState(1, 1, rerollLimit, 0, 0),
            new Random(seed), rolls, out rerollsUsed);
    }

    [Test]
    public void PlanFaces_SameSeedSameFacesAndRolls()
    {
        var rollsA = new List<RollResolution>();
        var rollsB = new List<RollResolution>();
        int[] a = Plan(42, 1000, 2, rollsA, out int usedA);
        int[] b = Plan(42, 1000, 2, rollsB, out int usedB);
        CollectionAssert.AreEqual(a, b);
        Assert.That(rollsB.Count, Is.EqualTo(rollsA.Count));
        Assert.That(usedB, Is.EqualTo(usedA));
        for (int i = 0; i < rollsA.Count; i++)
            CollectionAssert.AreEqual(rollsA[i].FaceIndices, rollsB[i].FaceIndices, $"roll {i}");
    }

    [Test]
    public void PlanFaces_RecordsOneResolutionPerLogicalRoll()
    {
        var rolls = new List<RollResolution>();
        Plan(7, 1000, 2, rolls, out int rerollsUsed);
        Assert.That(rolls.Count, Is.EqualTo(rerollsUsed + 1));
        Assert.That(rolls.Count, Is.GreaterThan(1));
        RollRequest second = rolls[1].Request;
        Assert.That(second.RollingFaceValues.Count + second.FixedValues.Count, Is.EqualTo(5));
        Assert.That(rolls[0].Request.State.RerollsRemaining, Is.EqualTo(3));
        Assert.That(second.State.RerollsRemaining, Is.EqualTo(2));
    }

    [Test]
    public void PlanFaces_NoRerollBandRollsOnce()
    {
        var rolls = new List<RollResolution>();
        Plan(7, 1000, 0, rolls, out int rerollsUsed);
        Assert.That(rolls.Count, Is.EqualTo(1));
        Assert.That(rerollsUsed, Is.Zero);
    }
}
