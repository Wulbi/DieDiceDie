using System.Linq;
using DieDiceDie.Decision;
using DieDiceDie.Score;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class ExpectedValueEngineTests
    {
        static int[] D6 => new[] { 1, 2, 3, 4, 5, 6 };
        static int[][] FiveD6 => new[] { D6, D6, D6, D6, D6 };
        static YachtPointEnum[] Only(YachtPointEnum c) => new[] { c };

        [Test] public void CategoryExpectation_SixesTwoHeldOneReroll_Is15()
        {
            var e = new ExpectedValueEngine(ScoreFunctions.Plain());
            double v = e.CategoryExpectation(YachtPointEnum.SIXES, FiveD6, new int?[] { 6, 6, null, null, null }, 0);
            Assert.AreEqual(15.0, v, 0.25); // 6×(2+3/6)
        }

        [Test] public void CategoryExpectation_SixesTwoHeldTwoRolls_Is17_5()
        {
            var e = new ExpectedValueEngine(ScoreFunctions.Plain());
            double v = e.CategoryExpectation(YachtPointEnum.SIXES, FiveD6, new int?[] { 6, 6, null, null, null }, 1);
            Assert.AreEqual(17.5, v, 0.25); // 6×(2+3×11/36)
        }

        [Test] public void EvaluateKeeps_IncludesStopAndBestKeepsSixes()
        {
            var e = new ExpectedValueEngine(ScoreFunctions.Plain());
            var keeps = e.EvaluateKeeps(FiveD6, new[] { 6, 6, 1, 2, 3 }, 1, Only(YachtPointEnum.SIXES));
            Assert.AreEqual(32, keeps.Count);
            var best = keeps.OrderByDescending(k => k.Expected).First();
            CollectionAssert.AreEqual(new[] { true, true, false, false, false }, best.Keep);
            Assert.AreEqual(e.BestFinal(FiveD6, new[] { 6, 6, 1, 2, 3 }, 1, Only(YachtPointEnum.SIXES)), best.Expected, 1e-9);
        }

        [Test] public void Engine_SameInputSameOutput()
        {
            var a = new ExpectedValueEngine(ScoreFunctions.Plain()).BestFinal(FiveD6, new[] { 1, 3, 4, 5, 5 }, 2, new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.FIVES });
            var b = new ExpectedValueEngine(ScoreFunctions.Plain()).BestFinal(FiveD6, new[] { 1, 3, 4, 5, 5 }, 2, new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.FIVES });
            Assert.AreEqual(a, b);
        }

        [Test] public void ChooseSlot_SkipsRecordedSlots()
        {
            var sheet = new ScorecardState(); sheet.TryRecord(5, 18);
            var cats = new[] { YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES, YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES };
            var choice = new ExpectedValueEngine(ScoreFunctions.Plain()).ChooseSlot(cats, sheet, new[] { 6, 6, 6, 5, 5 });
            Assert.AreNotEqual(5, choice.Slot);
        }

        [Test] public void Engine_SevenMixedDice_WithinBudget()   // Review Focus 2
        {
            var faces = new[] { D6, D6, D6, D6, D6, Enumerable.Range(1, 20).ToArray(), Enumerable.Range(1, 8).ToArray() };
            var e = new ExpectedValueEngine(ScoreFunctions.Plain());
            var sw = System.Diagnostics.Stopwatch.StartNew();
            e.EvaluateKeeps(faces, new[] { 1, 2, 3, 4, 5, 17, 8 }, 2, new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.CHOICE, YachtPointEnum.NUM8 });
            Assert.Less(sw.ElapsedMilliseconds, 500);
        }
    }
}
