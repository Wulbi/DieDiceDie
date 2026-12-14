using System.Collections.Generic;
using System.Linq;
using DieDiceDie.Decision;
using DieDiceDie.Score;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    /// <summary>
    /// The expected-value engine with stickers whose reward depends on the moment of recording (rerolls left, last
    /// open slot). The engine reports slot values (score − baseline), so absolute scores are checked by adding the
    /// baseline back or by comparing with a non-situational engine on the same evaluator.
    /// </summary>
    public class SituationalEngineTests
    {
        static int[] D6 => new[] { 1, 2, 3, 4, 5, 6 };
        static int[][] FiveD6 => new[] { D6, D6, D6, D6, D6 };

        static YachtScoreEvaluator Evaluator(params StickerSpec[] specs)
        {
            List<ICategoryScoreModifier> modifiers = StickerSlotModifiers.Build(specs);
            return new YachtScoreEvaluator(() => modifiers);
        }

        static StickerSpec Spec(StickerReward reward, params StickerCondition[] conditions) =>
            new StickerSpec("test.situational", conditions, reward, null, null, null);

        static ExpectedValueEngine Engine(YachtScoreEvaluator evaluator, IReadOnlyList<YachtPointEnum> card, bool situational) =>
            new ExpectedValueEngine(ScoreFunctions.Situational(evaluator, card), situational);

        static readonly int[][] Hands =
        {
            new[] { 1, 2, 3, 4, 5 }, new[] { 6, 6, 6, 6, 5 }, new[] { 1, 1, 2, 2, 3 }, new[] { 3, 3, 3, 5, 5 },
            new[] { 2, 3, 4, 5, 6 }, new[] { 1, 1, 1, 1, 1 }, new[] { 4, 4, 6, 1, 2 }, new[] { 5, 5, 5, 2, 2 },
            new[] { 6, 1, 6, 1, 3 }, new[] { 2, 2, 2, 2, 6 },
        };

        static readonly YachtPointEnum[] Open =
            { YachtPointEnum.CHOICE, YachtPointEnum.SIXES, YachtPointEnum.FULLHOUSE, YachtPointEnum.ONES };

        static void AssertSameKeeps(IReadOnlyList<KeepOption> expected, IReadOnlyList<KeepOption> actual, string where)
        {
            Assert.That(actual.Count, Is.EqualTo(expected.Count), where);
            for (int i = 0; i < expected.Count; i++)
            {
                CollectionAssert.AreEqual(expected[i].Keep, actual[i].Keep, where);
                Assert.That(actual[i].Expected, Is.EqualTo(expected[i].Expected), $"{where}, option {i}");
            }
        }

        [Test] public void NonSituational_MatchesLegacyEngine()
        {
            YachtScoreEvaluator evaluator = Evaluator(
                Spec(new SlotFlatReward(5), new CategoryIsCondition(YachtPointEnum.SIXES)),
                Spec(new SlotMultReward(1.5), new CategoryIsCondition(YachtPointEnum.FULLHOUSE)));
            ScoreFunction plain = ScoreFunctions.From(evaluator);
            var legacy = new ExpectedValueEngine(plain);
            var wrapped = new ExpectedValueEngine((c, d, _) => plain(c, d), situational: false);

            foreach (int[] hand in Hands)
            {
                for (int rerolls = 0; rerolls <= 2; rerolls++)
                {
                    string where = $"hand {string.Join(",", hand)}, rerolls {rerolls}";
                    AssertSameKeeps(legacy.EvaluateKeeps(FiveD6, hand, rerolls, Open),
                        wrapped.EvaluateKeeps(FiveD6, hand, rerolls, Open), where);
                }
            }
        }

        [Test] public void Situational_WithScoreBlindToSituation_MatchesLegacyEngine()
        {
            // The per-level search must give the same values when the score does not depend on the situation.
            ScoreFunction plain = ScoreFunctions.Plain();
            var legacy = new ExpectedValueEngine(plain);
            var situational = new ExpectedValueEngine((c, d, _) => plain(c, d), situational: true);

            foreach (int[] hand in Hands)
            {
                for (int rerolls = 0; rerolls <= 2; rerolls++)
                {
                    string where = $"hand {string.Join(",", hand)}, rerolls {rerolls}";
                    AssertSameKeeps(legacy.EvaluateKeeps(FiveD6, hand, rerolls, Open),
                        situational.EvaluateKeeps(FiveD6, hand, rerolls, Open), where);
                    AssertSameKeeps(legacy.EvaluateKeeps(FiveD6, hand, rerolls, new[] { YachtPointEnum.CHOICE }),
                        situational.EvaluateKeeps(FiveD6, hand, rerolls, new[] { YachtPointEnum.CHOICE }), where + ", last");
                }
            }
        }

        [Test] public void RerollMultiplier_MakesStoppingBest()
        {
            YachtScoreEvaluator evaluator = Evaluator(Spec(new SlotMultReward(2.0), new RerollsRemainingAtLeastCondition(1)));
            var open = new[] { YachtPointEnum.CHOICE };
            var card = new[] { YachtPointEnum.CHOICE };
            int[] hand = { 6, 6, 6, 6, 5 };
            ExpectedValueEngine situational = Engine(evaluator, card, true);
            ExpectedValueEngine plain = Engine(evaluator, card, false);

            IReadOnlyList<KeepOption> options = situational.EvaluateKeeps(FiveD6, hand, 2, open);
            KeepOption stop = options.Single(o => o.Keep.All(k => k));
            foreach (KeepOption o in options)
            {
                if (!o.Keep.All(k => k))
                    Assert.That(o.Expected, Is.LessThan(stop.Expected), $"keep {string.Join(",", o.Keep)}");
            }

            double plainStop = plain.EvaluateKeeps(FiveD6, hand, 2, open).Single(o => o.Keep.All(k => k)).Expected;
            Assert.That(stop.Expected - plainStop, Is.EqualTo(29).Within(1e-9));
            // A one-slot search reports score − baseline, so the raw scores are 58 and 29.
            Assert.That(stop.Expected + situational.SlotBaseline(YachtPointEnum.CHOICE), Is.EqualTo(58).Within(1e-9));
            Assert.That(plainStop + plain.SlotBaseline(YachtPointEnum.CHOICE), Is.EqualTo(29).Within(1e-9));
            Assert.That(situational.BestFinal(FiveD6, hand, 2, open), Is.EqualTo(stop.Expected).Within(1e-9));
        }

        [Test] public void LastOpenSlot_AppliesOnlyWithOneOpenSlot()
        {
            YachtScoreEvaluator evaluator = Evaluator(Spec(new SlotMultReward(2.0), new LastEmptySlotCondition()));
            var card = new[] { YachtPointEnum.CHOICE, YachtPointEnum.ONES };
            int[] hand = { 1, 2, 3, 4, 6 };
            ExpectedValueEngine situational = Engine(evaluator, card, true);
            ExpectedValueEngine plain = Engine(evaluator, card, false);

            var last = new[] { YachtPointEnum.CHOICE };
            double lastValue = situational.EvaluateKeeps(FiveD6, hand, 0, last).Single().Expected;
            double lastPlain = plain.EvaluateKeeps(FiveD6, hand, 0, last).Single().Expected;
            Assert.That(lastValue - lastPlain, Is.EqualTo(16).Within(1e-9));
            Assert.That(lastValue + situational.SlotBaseline(YachtPointEnum.CHOICE), Is.EqualTo(32).Within(1e-9));

            var two = new[] { YachtPointEnum.CHOICE, YachtPointEnum.ONES };
            Assert.That(situational.EvaluateKeeps(FiveD6, hand, 0, two).Single().Expected,
                Is.EqualTo(plain.EvaluateKeeps(FiveD6, hand, 0, two).Single().Expected));
            double unmultiplied = System.Math.Max(16 - situational.SlotBaseline(YachtPointEnum.CHOICE),
                1 - situational.SlotBaseline(YachtPointEnum.ONES));
            Assert.That(situational.EvaluateKeeps(FiveD6, hand, 0, two).Single().Expected,
                Is.EqualTo(unmultiplied).Within(1e-9), "CHOICE stays 16 while two slots are open");
        }

        [Test] public void LastOpenSlot_TwoOpenSlotsOfOneCategoryAreNotLast()
        {
            YachtScoreEvaluator evaluator = Evaluator(Spec(new SlotMultReward(2.0), new LastEmptySlotCondition()));
            var card = new[] { YachtPointEnum.CHOICE, YachtPointEnum.CHOICE };
            int[] hand = { 1, 2, 3, 4, 6 };
            ExpectedValueEngine situational = Engine(evaluator, card, true);

            // The one-slot search runs first, so a shared cache entry would leak its multiplier into the two-slot one.
            double last = situational.EvaluateKeeps(FiveD6, hand, 0, new[] { YachtPointEnum.CHOICE }).Single().Expected;
            double twoOpen = situational.EvaluateKeeps(FiveD6, hand, 0, card).Single().Expected;
            Assert.That(last + situational.SlotBaseline(YachtPointEnum.CHOICE), Is.EqualTo(32).Within(1e-9));
            Assert.That(twoOpen + situational.SlotBaseline(YachtPointEnum.CHOICE), Is.EqualTo(16).Within(1e-9));
        }

        [Test] public void ChooseSlot_UsesRerollsLeft()
        {
            YachtScoreEvaluator evaluator = Evaluator(Spec(new SlotFlatReward(50),
                new RerollsRemainingAtLeastCondition(2), new CategoryIsCondition(YachtPointEnum.ONES)));
            var card = new[] { YachtPointEnum.ONES, YachtPointEnum.CHOICE };
            ExpectedValueEngine engine = Engine(evaluator, card, true);
            var sheet = new ScorecardState(card.Length);
            int[] hand = { 1, 6, 6, 6, 6 };

            SlotChoice early = engine.ChooseSlot(card, sheet, hand, 2);
            Assert.That(early.Slot, Is.EqualTo(0));
            Assert.That(early.Score, Is.EqualTo(51));

            SlotChoice late = engine.ChooseSlot(card, sheet, hand, 0);
            Assert.That(late.Slot, Is.EqualTo(1));
            Assert.That(late.Score, Is.EqualTo(25));
            Assert.That(engine.ChooseSlot(card, sheet, hand).Slot, Is.EqualTo(1), "three arguments = no rerolls left");
        }

        [Test] public void ChooseSlot_LastEmptySlotScoresTheSituation()
        {
            YachtScoreEvaluator evaluator = Evaluator(Spec(new SlotMultReward(2.0), new LastEmptySlotCondition()));
            var card = new[] { YachtPointEnum.CHOICE, YachtPointEnum.ONES };
            ExpectedValueEngine engine = Engine(evaluator, card, true);
            var sheet = new ScorecardState(card.Length);
            int[] hand = { 1, 2, 3, 4, 6 };

            SlotChoice first = engine.ChooseSlot(card, sheet, hand, 0);
            Assert.That(first.Slot, Is.EqualTo(1), "ONES 1 beats an unmultiplied CHOICE 16 against the baselines");
            Assert.That(first.Score, Is.EqualTo(1));
            Assert.That(sheet.TryRecord(1, first.Score), Is.True);
            SlotChoice last = engine.ChooseSlot(card, sheet, hand, 0);
            Assert.That(last.Slot, Is.EqualTo(0));
            Assert.That(last.Score, Is.EqualTo(32));
        }

        [Test] public void Situational_CopiesTheScorecard()
        {
            YachtScoreEvaluator evaluator = Evaluator(Spec(new SlotMultReward(2.0), new ScorecardAllNumberCondition()));
            var card = new List<YachtPointEnum> { YachtPointEnum.ONES, YachtPointEnum.SIXES };
            SituationalScoreFunction score = ScoreFunctions.Situational(evaluator, card);
            int before = score(YachtPointEnum.SIXES, new[] { 6, 6, 1, 2, 3 }, ScoreSituation.None);
            Assert.That(before, Is.EqualTo(24), "every slot is a number slot");
            card[0] = YachtPointEnum.CHOICE;
            Assert.That(score(YachtPointEnum.SIXES, new[] { 6, 6, 1, 2, 3 }, ScoreSituation.None), Is.EqualTo(before));
        }
    }
}
