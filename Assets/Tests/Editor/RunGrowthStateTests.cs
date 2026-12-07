using DieDiceDie.Growth;
using DieDiceDie.Score;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;
using UnityEngine;

public class RunGrowthStateTests
{
    static RunGrowthState WithCredits(int credits)
    {
        var growth = new RunGrowthState();
        growth.AwardCredits(credits);
        return growth;
    }

    [Test]
    public void TrySpendCredits_DeductsWhenAffordable()
    {
        var growth = WithCredits(10);
        int changed = 0;
        growth.Changed += () => changed++;

        Assert.IsTrue(growth.TrySpendCredits(4));
        Assert.AreEqual(6, growth.Credits);
        Assert.AreEqual(1, changed);
    }

    [Test]
    public void TrySpendCredits_RejectsMoreThanBalance()
    {
        var growth = WithCredits(10);
        Assert.IsTrue(growth.TrySpendCredits(4));
        int changed = 0;
        growth.Changed += () => changed++;

        Assert.IsFalse(growth.TrySpendCredits(7));
        Assert.AreEqual(6, growth.Credits);
        Assert.AreEqual(0, changed);
    }

    static int Score(StickerBoard board, YachtPointEnum category, params int[] dice)
    {
        var evaluator = new YachtScoreEvaluator(() => board.Modifiers);
        return evaluator.Evaluate(new ScoreContext(category, dice)).CategoryScore;
    }

    [Test]
    public void BuyingScorePerkAppliesOneAllFlat()
    {
        var go = new GameObject("ScoreStickerTest");
        try
        {
            var board = go.AddComponent<StickerBoard>();
            var growth = WithCredits(RunGrowthState.ScorePerkCost);

            Assert.IsTrue(ScoreStickerPurchase.TryBuy(growth, board));
            Assert.AreEqual(1, board.Count(StickerEffect.AllFlat));
            Assert.IsTrue(growth.HasScorePerk);
            Assert.AreEqual(0, growth.Credits);
            // Choice 2+2+3+3+3 = 13 -> 15 exactly once; a base-0 record gets nothing.
            Assert.AreEqual(15, Score(board, YachtPointEnum.CHOICE, 2, 2, 3, 3, 3));
            Assert.AreEqual(0, Score(board, YachtPointEnum.YACHT, 1, 2, 3, 4, 5));

            // One-time only: no side effects on a second attempt.
            growth.AwardCredits(RunGrowthState.ScorePerkCost);
            Assert.IsFalse(ScoreStickerPurchase.TryBuy(growth, board));
            Assert.AreEqual(1, board.Count(StickerEffect.AllFlat));
            Assert.AreEqual(RunGrowthState.ScorePerkCost, growth.Credits);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void BuyingScorePerk_WithoutCreditsHasNoSideEffects()
    {
        var go = new GameObject("ScoreStickerTest");
        try
        {
            var board = go.AddComponent<StickerBoard>();
            var growth = WithCredits(RunGrowthState.ScorePerkCost - 1);
            Assert.IsFalse(ScoreStickerPurchase.TryBuy(growth, board));
            Assert.AreEqual(0, board.Count(StickerEffect.AllFlat));
            Assert.IsFalse(growth.HasScorePerk);
            Assert.AreEqual(RunGrowthState.ScorePerkCost - 1, growth.Credits);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void RunResetClearsScoreSticker()
    {
        var go = new GameObject("ScoreStickerTest");
        try
        {
            var board = go.AddComponent<StickerBoard>();
            var growth = WithCredits(RunGrowthState.ScorePerkCost);
            Assert.IsTrue(ScoreStickerPurchase.TryBuy(growth, board));

            growth.Reset();
            board.Reset();

            Assert.IsFalse(growth.HasScorePerk);
            Assert.AreEqual(0, board.Count(StickerEffect.AllFlat));
            Assert.AreEqual(13, Score(board, YachtPointEnum.CHOICE, 2, 2, 3, 3, 3));
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void TrySpendCredits_RejectsNegative()
    {
        var growth = WithCredits(10);
        int changed = 0;
        growth.Changed += () => changed++;

        Assert.IsFalse(growth.TrySpendCredits(-1));
        Assert.AreEqual(10, growth.Credits);
        Assert.AreEqual(0, changed);
    }
}
