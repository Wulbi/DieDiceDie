using DieDiceDie.Decision;
using DieDiceDie.Score;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class ScoreFunctionTests
    {
        [Test] public void Plain_SixesCountsSixes() =>
            Assert.AreEqual(12, ScoreFunctions.Plain()(YachtPointEnum.SIXES, new[] { 6, 6, 1, 2, 3 }));

        [Test] public void Plain_MissedYachtIsZero() =>
            Assert.AreEqual(0, ScoreFunctions.Plain()(YachtPointEnum.YACHT, new[] { 6, 6, 1, 2, 3 }));

        [Test]
        public void FromEvaluator_AppliesStickerFlatThenMult()
        {
            var t = new StickerTuning();
            var mods = StickerModifiers.Build(new[] { StickerId.Flat(YachtPointEnum.SIXES), StickerId.Mult(YachtPointEnum.SIXES) }, t);
            var f = ScoreFunctions.From(new YachtScoreEvaluator(() => mods));
            Assert.AreEqual(26, f(YachtPointEnum.SIXES, new[] { 6, 6, 1, 2, 3 })); // (12+5)x1.5=25.5 -> 26
        }

        [Test]
        public void FromEvaluator_ZeroBaseGetsNoBonus()
        {
            var mods = StickerModifiers.Build(new[] { StickerId.Flat(YachtPointEnum.YACHT) }, new StickerTuning());
            Assert.AreEqual(0, ScoreFunctions.From(new YachtScoreEvaluator(() => mods))(YachtPointEnum.YACHT, new[] { 1, 2, 3, 4, 6 }));
        }
    }
}
