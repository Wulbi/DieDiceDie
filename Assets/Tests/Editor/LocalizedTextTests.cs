using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace DieDiceDie.Tests
{
    public sealed class LocalizedTextTests
    {
        GameObject _go;
        TextMeshProUGUI _text;
        LocalizedText _loc;

        [SetUp]
        public void SetUp()
        {
            Localization.Language = "ko";
            Localization.Load(new LocalizationTable
            {
                entries = new[]
                {
                    new LocalizationTable.Entry { key = "ui.a", ko = "가", en = "A" },
                    new LocalizationTable.Entry { key = "ui.c", ko = "도달한 판 {0} / {1}", en = "Duel {0}/{1}" },
                }
            });
            _go = new GameObject("LocalizedTextTest");
            _text = _go.AddComponent<TextMeshProUGUI>();
            _loc = _go.AddComponent<LocalizedText>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            Localization.Unload();
            Localization.Language = "ko";
        }

        [Test]
        public void SetKey_ShowsTranslation()
        {
            _loc.SetKey("ui.a");
            Assert.AreEqual("가", _text.text);
            Assert.AreEqual("ui.a", _loc.Key);
        }

        [Test]
        public void Refresh_FollowsLanguage()
        {
            _loc.SetKey("ui.a");
            Localization.Language = "en";
            _loc.Refresh();
            Assert.AreEqual("A", _text.text);
        }

        [Test]
        public void SetArgs_ReformatsText()
        {
            _loc.SetKey("ui.c", "3", "5");
            _loc.SetArgs("4", "5");
            Assert.AreEqual("도달한 판 4 / 5", _text.text);
        }

        [Test]
        public void EmptyKey_LeavesTextAlone()
        {
            _text.text = "원래";
            _loc.SetKey("");
            _loc.Refresh();
            Assert.AreEqual("원래", _text.text);
        }
    }
}
