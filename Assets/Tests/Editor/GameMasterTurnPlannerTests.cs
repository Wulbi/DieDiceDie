using System;
using System.Collections.Generic;
using DieDiceDie;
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

    const bool T = true, F = false;

    [TestCase(YachtPointEnum.ONES, new[] { 1, 3, 1, 6, 2 }, new[] { T, F, T, F, F })]
    [TestCase(YachtPointEnum.CHOICE, new[] { 1, 4, 6, 3, 5 }, new[] { F, T, T, F, T })]
    [TestCase(YachtPointEnum.FOURKIND, new[] { 2, 5, 5, 2, 5 }, new[] { F, T, T, F, T })]
    [TestCase(YachtPointEnum.YACHT, new[] { 2, 2, 5, 5, 1 }, new[] { F, F, T, T, F })]
    [TestCase(YachtPointEnum.FULLHOUSE, new[] { 3, 3, 3, 3, 6 }, new[] { T, T, T, F, T })]
    [TestCase(YachtPointEnum.FULLHOUSE, new[] { 2, 2, 5, 5, 5 }, new[] { T, T, T, T, T })]
    [TestCase(YachtPointEnum.SSTRAIGHT, new[] { 1, 2, 2, 4, 6 }, new[] { T, T, F, T, F })]
    [TestCase(YachtPointEnum.SSTRAIGHT, new[] { 3, 4, 6, 6, 1 }, new[] { T, T, T, F, F })]
    [TestCase(YachtPointEnum.LSTRAIGHT, new[] { 1, 2, 3, 4, 5 }, new[] { T, T, T, T, T })]
    [TestCase(YachtPointEnum.FULLHOUSE, new[] { 5, 5, 5, 5, 5 }, new[] { T, T, T, T, T })]
    [TestCase(YachtPointEnum.SSTRAIGHT, new[] { 1, 2, 3, 4, 5 }, new[] { T, T, T, T, T })]
    [TestCase(YachtPointEnum.LSTRAIGHT, new[] { 6, 6, 2, 4, 1 }, new[] { T, F, T, T, F })]
    public void ChooseKeep_KeepsDiceTowardCategory(YachtPointEnum category, int[] values, bool[] expected)
    {
        CollectionAssert.AreEqual(expected, GameMasterTurnPlanner.ChooseKeep(category, values));
    }

    [Test]
    public void PlanFaces_RerollsTowardSpecialCategory()
    {
        var categories = new[] { YachtPointEnum.YACHT };
        var rolls = new List<RollResolution>();
        GameMasterTurnPlanner.PlanFaces(FiveD6(), categories, new ScorecardState(1), 1000, 3,
            RollResolver.Uniform(), new RollState(1, 1, 3, 0, 0), new Random(5), rolls, out int rerollsUsed);
        Assert.That(rerollsUsed, Is.GreaterThan(0));
        Assert.That(rolls.Count, Is.EqualTo(rerollsUsed + 1));
    }

    [Test]
    public void PlanFaces_StopsRerollingWhenBonusReachesTarget()
    {
        // Choice with five D6 scores 5..30: short of the 40 target on its own, past it with the 35 bonus.
        var categories = new[] { YachtPointEnum.CHOICE };
        var card = new ScorecardState(1);
        card.SetBonus(5, 35);
        var rolls = new List<RollResolution>();
        GameMasterTurnPlanner.PlanFaces(FiveD6(), categories, card, 40, 3,
            RollResolver.Uniform(), new RollState(1, 1, 3, 0, 0), new Random(5), rolls, out int rerollsUsed);
        Assert.That(rerollsUsed, Is.Zero);
    }

    [Test]
    public void PlansSevenMixedDice()
    {
        var dice = new List<int[]>();
        for (int i = 0; i < 5; i++)
            dice.Add(new[] { 1, 2, 3, 4, 5, 6 });
        for (int i = 0; i < 2; i++)
            dice.Add(new[] { 1, 2, 3, 4, 5, 6, 7, 8 });
        var categories = new[] { YachtScoreRules.NumberCategory(8), YachtPointEnum.YACHT, YachtPointEnum.CHOICE };
        var rolls = new List<RollResolution>();
        int[] faces = null;
        int rerollsUsed = 0;
        Assert.DoesNotThrow(() => faces = GameMasterTurnPlanner.PlanFaces(dice, categories,
            new ScorecardState(categories.Length), 1000, 2, RollResolver.Uniform(), new RollState(1, 1, 2, 0, 0),
            new Random(3), rolls, out rerollsUsed));
        Assert.That(faces.Length, Is.EqualTo(7));
        Assert.That(rolls.Count, Is.EqualTo(rerollsUsed + 1), "one logical roll per reroll plus the first");

        // Every planned face is a real face of its own die: D6 values 1..6, D8 values 1..8.
        var values = new int[faces.Length];
        for (int i = 0; i < faces.Length; i++)
        {
            Assert.That(faces[i], Is.InRange(0, dice[i].Length - 1), $"die {i}");
            values[i] = dice[i][faces[i]];
        }

        for (int i = 0; i < 5; i++)
            Assert.That(values[i], Is.InRange(1, 6), $"D6 {i}");
        for (int i = 5; i < 7; i++)
            Assert.That(values[i], Is.InRange(1, 8), $"D8 {i}");

        // The final seven values can be recorded somewhere on the card (Choice always scores).
        int slot = GameMasterTurnPlanner.ChooseSlot(categories, new ScorecardState(categories.Length), values,
            out int score);
        Assert.That(slot, Is.GreaterThanOrEqualTo(0));
        Assert.That(score, Is.GreaterThanOrEqualTo(7));
    }
}
