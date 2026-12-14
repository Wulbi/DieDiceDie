using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;
using NUnit.Framework;

public class ScoreContextTests
{
    sealed class RecordingModifier : ICategoryScoreModifier
    {
        public int SeenRerolls = -1;
        public bool SeenLast;
        public IReadOnlyList<YachtPointEnum> SeenCard;
        public YachtPointEnum SeenCategory;

        public int Order => 0;
        public bool AppliesTo(YachtPointEnum category, in ScoreContext context) => true;

        public void Apply(in ScoreContext context, ref ScoreEvaluation evaluation)
        {
            SeenRerolls = context.RerollsRemaining;
            SeenLast = context.IsLastEmptySlot;
            SeenCard = context.Scorecard;
            SeenCategory = context.Category;
        }
    }

    [Test]
    public void TwoArgContext_DefaultsToNoRerollsNotLastNoScorecard()
    {
        var context = new ScoreContext(YachtPointEnum.ONES, new[] { 1, 1, 2, 3, 4 });
        Assert.That(context.RerollsRemaining, Is.Zero);
        Assert.That(context.IsLastEmptySlot, Is.False);
        Assert.That(context.Scorecard, Is.Null);
    }

    [Test]
    public void ScorecardState_IsLastEmptySlot()
    {
        var card = new ScorecardState(3);
        Assert.That(card.IsLastEmptySlot(2), Is.False);
        card.TryRecord(0, 1);
        card.TryRecord(1, 1);
        Assert.That(card.IsLastEmptySlot(2), Is.True);
        Assert.That(card.IsLastEmptySlot(0), Is.False);
        Assert.That(card.IsLastEmptySlot(1), Is.False);
        Assert.That(card.IsLastEmptySlot(3), Is.False);
        Assert.That(card.IsLastEmptySlot(-1), Is.False);
    }

    [Test]
    public void LastEmptySlot_OnlyTheRemainingSlotOfDuplicateCategories()
    {
        var card = new ScorecardState(3); // [ONES, ONES, SIXES]
        card.TryRecord(0, 1);
        card.TryRecord(2, 6);
        Assert.That(card.IsLastEmptySlot(1), Is.True);
        Assert.That(card.IsLastEmptySlot(0), Is.False);

        var other = new ScorecardState(3);
        other.TryRecord(2, 6);
        Assert.That(other.IsLastEmptySlot(0), Is.False);
        Assert.That(other.IsLastEmptySlot(1), Is.False);
    }

    [Test]
    public void Evaluator_PassesContextToModifiers()
    {
        var modifier = new RecordingModifier();
        var evaluator = new YachtScoreEvaluator(() => new ICategoryScoreModifier[] { modifier });
        var card = new[] { YachtPointEnum.ONES, YachtPointEnum.TWOS };

        evaluator.Evaluate(new ScoreContext(YachtPointEnum.ONES, new[] { 1, 1, 2, 3, 4 }, 2, true, card));

        Assert.That(modifier.SeenRerolls, Is.EqualTo(2));
        Assert.That(modifier.SeenLast, Is.True);
        Assert.That(modifier.SeenCard, Is.SameAs(card));
        Assert.That(modifier.SeenCategory, Is.EqualTo(YachtPointEnum.ONES));
    }
}
