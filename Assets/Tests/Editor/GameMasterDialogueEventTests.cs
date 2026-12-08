using DieDiceDie.Dialogue;
using NUnit.Framework;

namespace DieDiceDie.Tests
{
    public sealed class GameMasterDialogueEventTests
    {
        [SetUp]
        public void SetUp()
        {
            Localization.Load(new LocalizationTable
            {
                entries = new[]
                {
                    new LocalizationTable.Entry { key = "dlg.demo.1", ko = "가", en = "A" },
                    new LocalizationTable.Entry { key = "dlg.demo.2", ko = "나", en = "B" },
                    new LocalizationTable.Entry { key = "dlg.solo.1", ko = "하나", en = "One" },
                }
            });
        }

        [TearDown]
        public void TearDown()
        {
            Localization.Unload();
            Localization.Language = "ko";
        }

        [Test] public void HasEvent_TrueWhenFirstLineExists() => Assert.IsTrue(GameMasterDialogue.HasEvent("demo"));

        [Test]
        public void HasEvent_FalseForMissingOrEmpty()
        {
            Assert.IsFalse(GameMasterDialogue.HasEvent("nothing"));
            Assert.IsFalse(GameMasterDialogue.HasEvent(""));
            Assert.IsFalse(GameMasterDialogue.HasEvent(null));
        }

        [Test]
        public void GetEventText_JoinsLinesInCurrentLanguage()
        {
            Assert.AreEqual("가\n나", GameMasterDialogue.GetEventText("demo"));
            Localization.Language = "en";
            Assert.AreEqual("A\nB", GameMasterDialogue.GetEventText("demo"));
        }

        [Test]
        public void GetEventText_MissingIsEmpty()
        {
            Assert.AreEqual(string.Empty, GameMasterDialogue.GetEventText("nothing"));
            Assert.AreEqual(string.Empty, GameMasterDialogue.GetEventText(null));
        }
    }
}

