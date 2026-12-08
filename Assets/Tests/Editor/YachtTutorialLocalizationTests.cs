using DieDiceDie.Tutorial;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public sealed class YachtTutorialLocalizationTests
    {
        [SetUp]
        public void SetUp()
        {
            Localization.Language = "ko";
            Localization.Load(new LocalizationTable
            {
                entries = new[]
                {
                    new LocalizationTable.Entry { key = "tutorial.first_roll", ko = "굴려 보세요", en = "Roll the dice" },
                    new LocalizationTable.Entry { key = "tutorial.rolling", ko = "기다려요", en = "Wait" },
                    new LocalizationTable.Entry { key = "tutorial.keep", ko = "고정", en = "Keep" },
                    new LocalizationTable.Entry { key = "tutorial.reroll", ko = "다시", en = "Again" },
                    new LocalizationTable.Entry { key = "tutorial.score", ko = "{0}에 기록", en = "Record {0}" },
                    new LocalizationTable.Entry { key = "tutorial.complete", ko = "완료", en = "Done" },
                }
            });
        }

        [TearDown]
        public void TearDown()
        {
            Localization.Unload();
            Localization.Language = "ko";
        }

        [Test]
        public void Instruction_FollowsLanguage()
        {
            var tutorial = new YachtTutorial();
            tutorial.Start();
            Assert.AreEqual("굴려 보세요", tutorial.Instruction);
            Localization.Language = "en";
            Assert.AreEqual("Roll the dice", tutorial.Instruction);
        }

        [Test]
        public void Instruction_Inactive_IsEmpty()
        {
            Assert.AreEqual(string.Empty, new YachtTutorial().Instruction);
        }

        static YachtTutorial At(YachtTutorial.Step step)
        {
            var tutorial = new YachtTutorial();
            typeof(YachtTutorial).GetProperty("Current").GetSetMethod(true).Invoke(tutorial, new object[] { step });
            return tutorial;
        }

        [Test]
        public void ScoreStep_FillsPlaceholder()
        {
            string ko = At(YachtTutorial.Step.Score).Instruction;
            Assert.That(ko, Does.Not.Contain("{0}"));
            Assert.That(ko, Does.EndWith("에 기록"));
            Localization.Language = "en";
            Assert.That(At(YachtTutorial.Step.Score).Instruction, Does.StartWith("Record ").And.Not.Contain("{0}"));
        }

        [TestCase("RollingFirst", "기다려요")]
        [TestCase("RollingAgain", "기다려요")]
        [TestCase("Keep", "고정")]
        [TestCase("Reroll", "다시")]
        [TestCase("Complete", "완료")]
        public void EachStep_UsesItsKey(string step, string expectedKo)
        {
            Assert.AreEqual(expectedKo, At((YachtTutorial.Step)System.Enum.Parse(typeof(YachtTutorial.Step), step)).Instruction);
        }
    }
}
