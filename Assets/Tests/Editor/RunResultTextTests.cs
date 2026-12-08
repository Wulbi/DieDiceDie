using DieDiceDie.PlayLoop;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public sealed class RunResultTextTests
    {
        [SetUp]
        public void SetUp()
        {
            Localization.Load(new LocalizationTable
            {
                entries = new[]
                {
                    Row("ui.run_result.title.loss", "패배", "DEFEAT"),
                    Row("ui.run_result.title.clear", "승리", "VICTORY"),
                    Row("ui.run_result.reached", "도달한 판  {0} / {1}", "Duel reached  {0} / {1}"),
                    Row("ui.run_result.this_duel", "이번 판  내 점수 {0} · Null {1}", "This duel  You {0} · Null {1}"),
                    Row("ui.run_result.total", "총 점수  {0}", "Total score  {0}"),
                    Row("ui.run_result.null_says", "Null: \"{0}\"", "Null: \"{0}\""),
                    Row("dlg.run_end.loss.1", "첫 줄", "First line"),
                    Row("dlg.run_end.loss.2", "둘째 줄", "Second line"),
                }
            });
        }

        [TearDown]
        public void TearDown()
        {
            Localization.Unload();
            Localization.Language = "ko";
        }

        static LocalizationTable.Entry Row(string key, string ko, string en) =>
            new LocalizationTable.Entry { key = key, ko = ko, en = en };

        static RunResultSummary Loss(string nullEventId = "run_end.loss") =>
            new RunResultSummary(false, 3, 5, 142, 168, 412, nullEventId);

        static RunResultSummary Clear() => new RunResultSummary(true, 5, 5, 230, 190, 1100, "run_end.clear");

        [Test]
        public void Title_LossAndClear()
        {
            Assert.AreEqual("패배", RunResultText.Title(Loss()));
            Assert.AreEqual("승리", RunResultText.Title(Clear()));
            Localization.Language = "en";
            Assert.AreEqual("DEFEAT", RunResultText.Title(Loss()));
            Assert.AreEqual("VICTORY", RunResultText.Title(Clear()));
        }

        [Test]
        public void Reached_FormatsDuelOfCount() =>
            Assert.AreEqual("도달한 판  3 / 5", RunResultText.Reached(Loss()));

        [Test]
        public void ThisDuel_FormatsScores() =>
            Assert.AreEqual("이번 판  내 점수 142 · Null 168", RunResultText.ThisDuel(Loss()));

        [Test]
        public void Total_FormatsTotal() =>
            Assert.AreEqual("총 점수  1100", RunResultText.Total(Clear()));

        [Test]
        public void NullLine_WrapsEventText() =>
            Assert.AreEqual("Null: \"첫 줄\n둘째 줄\"", RunResultText.NullLine(Loss()));

        [Test]
        public void NullLine_EmptyWhenEventMissing()
        {
            Assert.AreEqual(string.Empty, RunResultText.NullLine(Loss(null)));
            Assert.AreEqual(string.Empty, RunResultText.NullLine(Loss("run_end.nothing")));
        }

        [Test]
        public void Texts_FollowLanguage()
        {
            var summary = Loss();
            Localization.Language = "en";
            Assert.AreEqual("DEFEAT", RunResultText.Title(summary));
            Assert.AreEqual("Duel reached  3 / 5", RunResultText.Reached(summary));
            Assert.AreEqual("This duel  You 142 · Null 168", RunResultText.ThisDuel(summary));
            Assert.AreEqual("Total score  412", RunResultText.Total(summary));
            Assert.AreEqual("Null: \"First line\nSecond line\"", RunResultText.NullLine(summary));
        }
    }
}
