using System.Collections.Generic;
using DieDiceDie.Score;
using GameLogic.Enum;
using NUnit.Framework;
using UnityEngine;

namespace DieDiceDie.Tests
{
    public sealed class OpponentSummaryTests
    {
        [SetUp]
        public void SetUp()
        {
            Localization.Language = "ko";
            Localization.Load(new LocalizationTable
            {
                entries = new[]
                {
                    new LocalizationTable.Entry { key = "band.standard", ko = "스탠더드", en = "Standard" },
                    new LocalizationTable.Entry { key = "ui.opponent.summary", ko = "{0} · {1} · 턴당 리롤 {2}", en = "{0} · {1} · Rerolls: {2}/turn" },
                    new LocalizationTable.Entry { key = "ui.opponent.last_play", ko = "{0}   |   {1} +{2}", en = "{0}   |   {1} +{2}" },
                    new LocalizationTable.Entry { key = "ui.opponent.last_play_rerolls", ko = "{0}   |   {1} +{2}   |   리롤 {3}", en = "{0}   |   {1} +{2}   |   Rerolls: {3}" },
                    new LocalizationTable.Entry { key = "category.sixes", ko = "식스", en = "Sixes" },
                }
            });
        }

        [TearDown]
        public void TearDown()
        {
            Localization.Unload();
            Localization.Language = "ko";
        }

        static GameManager.OpponentProfileInfo Profile() => new GameManager.OpponentProfileInfo(
            "band.standard", new List<(int count, int faces)> { (5, 6) }, 2);

        [Test]
        public void Summary_UsesTranslatedBand()
        {
            string ko = OpponentText.Summary(Profile());
            StringAssert.Contains("스탠더드", ko);
            StringAssert.Contains("5×D6", ko);
            StringAssert.Contains("2", ko);
            Localization.Language = "en";
            string en = OpponentText.Summary(Profile());
            StringAssert.Contains("Standard", en);
            StringAssert.Contains("Rerolls: 2/turn", en);
        }

        [Test]
        public void Summary_EmptyWhenNoBand()
        {
            Assert.AreEqual(string.Empty, OpponentText.Summary(default));
        }

        static GameManager.OpponentPlayInfo Play(int rerolls) => new GameManager.OpponentPlayInfo(
            true, new List<int> { 6, 6, 6, 2, 1 }, YachtPointEnum.SIXES, 18, rerolls);

        [Test]
        public void LastPlay_OmitsRerollsWhenZero()
        {
            string text = OpponentText.LastPlay(Play(0));
            Assert.AreEqual("6 · 6 · 6 · 2 · 1   |   식스 +18", text);
        }

        [Test]
        public void LastPlay_IncludesRerolls()
        {
            Assert.AreEqual("6 · 6 · 6 · 2 · 1   |   식스 +18   |   리롤 2", OpponentText.LastPlay(Play(2)));
            Localization.Language = "en";
            Assert.AreEqual("6 · 6 · 6 · 2 · 1   |   Sixes +18   |   Rerolls: 2", OpponentText.LastPlay(Play(2)));
        }

        [Test]
        public void LastPlay_NoPlay_IsEmpty()
        {
            Assert.AreEqual(string.Empty, OpponentText.LastPlay(default));
        }

        [Test]
        public void BandLocalizationKey_FromDisplayName()
        {
            var profile = Resources.Load<GameMasterScoreProfile>("GameMasterScoreProfile");
            Assert.That(profile.TrySelectBand(new System.Random(1), 6, 3, out var band), Is.True);
            Assert.AreEqual("band.tactical", band.LocalizationKey);
        }

        [TestCase(1, "Standard")]
        [TestCase(2, "Skilled")]
        [TestCase(3, "Tactical")]
        [TestCase(4, "Expert")]
        [TestCase(5, "Veteran")]
        public void DuelLog_KeepsRawBandName(int duel, string expected)
        {
            var profile = Resources.Load<GameMasterScoreProfile>("GameMasterScoreProfile");
            Assert.That(profile.TrySelectBand(new System.Random(1), 6, duel, out var band), Is.True);
            Assert.AreEqual(expected, band.DisplayName);
        }
    }
}
