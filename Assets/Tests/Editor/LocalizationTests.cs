using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DieDiceDie.Tests
{
    public sealed class LocalizationTests
    {
        static LocalizationTable.Entry E(string key, string ko, string en)
            => new LocalizationTable.Entry { key = key, ko = ko, en = en };

        static LocalizationTable Table(params LocalizationTable.Entry[] entries)
            => new LocalizationTable { entries = entries };

        int _changed;
        Action _counter;

        [SetUp]
        public void SetUp()
        {
            _changed = 0;
            _counter = () => _changed++;
            Localization.Language = "ko";
            Localization.Load(Table(
                E("ui.a", "가", "A"),
                E("ui.b", "나", ""),
                E("ui.c", "도달한 판 {0} / {1}", "Duel {0}/{1}"),
                E("ui.d", "{0} {1}", "")));
        }

        [TearDown]
        public void TearDown()
        {
            Localization.Changed -= _counter;
            Localization.ResourcePath = "Localization/Strings";
            Localization.Unload();
            Localization.Language = "ko";
        }

        [Test]
        public void Get_ReturnsKoreanByDefault() => Assert.AreEqual("가", Localization.Get("ui.a"));

        [Test]
        public void Get_ReturnsEnglishWhenSelected()
        {
            Localization.Language = "en";
            Assert.AreEqual("A", Localization.Get("ui.a"));
        }

        [Test]
        public void Get_EmptyEnglish_FallsBackToKorean()
        {
            Localization.Language = "en";
            Assert.AreEqual("나", Localization.Get("ui.b"));
        }

        [Test]
        public void Get_MissingKey_ReturnsKeyAndWarnsOnce()
        {
            LogAssert.Expect(LogType.Warning, new Regex("ui.none"));
            Assert.AreEqual("ui.none", Localization.Get("ui.none"));
            Assert.AreEqual("ui.none", Localization.Get("ui.none"));
        }

        [Test]
        public void Get_FormatsArgs() => Assert.AreEqual("도달한 판 3 / 5", Localization.Get("ui.c", "3", "5"));

        [Test]
        public void Get_BadFormat_ReturnsRawAndWarns()
        {
            LogAssert.Expect(LogType.Warning, new Regex("ui.d"));
            Assert.AreEqual("{0} {1}", Localization.Get("ui.d", "x"));
        }

        [Test]
        public void Language_InvalidValue_BecomesKorean()
        {
            Localization.Language = "fr";
            Assert.AreEqual("ko", Localization.Language);
            Localization.Language = "EN";
            Assert.AreEqual("en", Localization.Language);
        }

        [Test]
        public void Changed_FiresOnlyOnRealChange()
        {
            Localization.Changed += _counter;
            Localization.Language = "en";
            Localization.Language = "en";
            Localization.Language = "ko";
            Assert.AreEqual(2, _changed);
        }

        [Test]
        public void Has_ReportsKeys()
        {
            Assert.IsTrue(Localization.Has("ui.a"));
            Assert.IsFalse(Localization.Has("ui.zzz"));
        }

        [Test]
        public void Get_WithoutTable_ReturnsKeyAndLogsOnce()
        {
            Localization.ResourcePath = "Localization/__missing__";
            Localization.Unload();
            LogAssert.Expect(LogType.Error, new Regex("__missing__"));
            Assert.AreEqual("ui.a", Localization.Get("ui.a"));
            Assert.AreEqual("ui.a", Localization.Get("ui.a"));
        }

        [Test]
        public void BuildIndex_RejectsEmptyKey()
            => Assert.Throws<FormatException>(() => Table(E("", "가", "A")).BuildIndex());

        [Test]
        public void BuildIndex_RejectsDuplicateKey()
        {
            var ex = Assert.Throws<FormatException>(() => Table(E("ui.a", "가", ""), E("ui.a", "나", "")).BuildIndex());
            StringAssert.Contains("ui.a", ex.Message);
        }

        [Test]
        public void BuildIndex_RejectsEmptyKorean()
        {
            var ex = Assert.Throws<FormatException>(() => Table(E("ui.a", " ", "A")).BuildIndex());
            StringAssert.Contains("ui.a", ex.Message);
        }

        [Test]
        public void BuildIndex_RejectsDialogueWithoutFirstLine()
        {
            var ex = Assert.Throws<FormatException>(() => Table(E("dlg.x.2", "가", "")).BuildIndex());
            StringAssert.Contains("dlg.x", ex.Message);
        }

        [Test]
        public void BuildIndex_RejectsLeadingZeroDialogueIndex()
        {
            var ex = Assert.Throws<FormatException>(() => Table(E("dlg.x.01", "가", "")).BuildIndex());
            StringAssert.Contains("dlg.x.01", ex.Message);
        }

        [Test]
        public void BuildIndex_RejectsEmptyDialogueEvent()
        {
            var ex = Assert.Throws<FormatException>(() => Table(E("dlg..1", "가", "")).BuildIndex());
            StringAssert.Contains("dlg..1", ex.Message);
        }

        [Test]
        public void BuildIndex_RejectsSignedDialogueIndex()
        {
            var ex = Assert.Throws<FormatException>(() => Table(E("dlg.x.+1", "가", "")).BuildIndex());
            StringAssert.Contains("dlg.x.+1", ex.Message);
        }

        [Test]
        public void BuildIndex_RejectsEmptyTable()
            => Assert.Throws<FormatException>(() => Table().BuildIndex());

        [Test]
        public void BuildIndex_AcceptsConsecutiveDialogue()
            => Assert.DoesNotThrow(() => Table(E("dlg.x.1", "가", ""), E("dlg.x.2", "나", ""), E("dlg.y.1", "다", "")).BuildIndex());
    }
}
