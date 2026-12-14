using System;
using DieDiceDie.Decision;
using DieDiceDie.Rolls;
using DieDiceDie.Rolls.Adjust;
using DieDiceDie.Score;
using DieDiceDie.Sim;
using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public class TotalMultiplierTests
    {
        static readonly YachtPointEnum[] Numbers =
        {
            YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
            YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES,
        };

        static StickerSpec AllNumberMult(double factor) =>
            new StickerSpec("t.total", new StickerCondition[] { new ScorecardAllNumberCondition() },
                new TotalMultReward(factor), null, null, null);

        static ScorecardState NumberCard(int perSlot)
        {
            var card = new ScorecardState(6);
            card.SetBonus(63, 35);
            for (int i = 0; i < 6; i++)
                card.TryRecord(i, perSlot * (i + 1));
            return card;
        }

        [Test]
        public void DefaultMultiplier_KeepsTotal()
        {
            ScorecardState card = NumberCard(3);
            Assert.AreEqual(1.0, card.TotalMultiplier);
            Assert.AreEqual(63 + 35, card.Total);
            Assert.AreEqual(card.Total, card.TotalBeforeMultiplier);
        }

        [Test]
        public void Multiplier_AppliesToScoresAndBonus()
        {
            ScorecardState card = NumberCard(3);
            card.SetTotalMultiplier(1.5);
            Assert.AreEqual(98, card.TotalBeforeMultiplier);
            Assert.AreEqual((int)Math.Round(98 * 1.5, MidpointRounding.AwayFromZero), card.Total);
            Assert.AreEqual(147, card.Total);
        }

        [Test]
        public void Multiplier_SurvivesReset()
        {
            ScorecardState card = NumberCard(3);
            card.SetTotalMultiplier(1.5);
            card.Reset();
            card.TryRecord(0, 4);
            Assert.AreEqual(1.5, card.TotalMultiplier);
            Assert.AreEqual(6, card.Total);
        }

        [Test]
        public void Multiplier_RejectsNonPositive()
        {
            var card = new ScorecardState(2);
            Assert.Throws<ArgumentOutOfRangeException>(() => card.SetTotalMultiplier(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => card.SetTotalMultiplier(-1));
        }

        [Test]
        public void TotalMultiplierFor_AllNumberOnly()
        {
            StickerTotals one = StickerTotals.Of(new[] { AllNumberMult(1.5) });
            Assert.AreEqual(1.5, one.TotalMultiplierFor(Numbers));
            var withChoice = new[]
            {
                YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES,
                YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.CHOICE,
            };
            Assert.AreEqual(1.0, one.TotalMultiplierFor(withChoice));

            StickerTotals two = StickerTotals.Of(new[] { AllNumberMult(1.5), AllNumberMult(1.5) });
            Assert.AreEqual(2.25, two.TotalMultiplierFor(Numbers));
        }

        [Test]
        public void OpponentCard_KeepsMultiplierOne()
        {
            var dda = new DdaTuning();
            var player = PlayerLoadout.Start();
            player.Categories.Clear();
            player.Categories.AddRange(Numbers);
            DuelRecord record = DuelSimulator.Play(new DuelSetup
            {
                Player = player,
                Band = SimBands.Default()[0],
                Condition = RollConditions.Create("none", dda),
                Dda = dda,
                Bot = new EvBot(),
                Duel = 1,
                PlayerRolls = new Random(1),
                NullRolls = new Random(2),
                Profile = new Random(3),
                PlayerStickersOverride = StickerTotals.Of(new[] { AllNumberMult(1.5) }),
            });
            Assert.AreEqual(1.5, record.PlayerSheet.TotalMultiplier);
            Assert.AreEqual(1.0, record.NullSheet.TotalMultiplier);
            Assert.AreEqual(record.PlayerSheet.Total, record.PlayerTotal);
        }
    }
}
