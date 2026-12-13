using System.Reflection;
using DieDiceDie.Dialogue;
using DieDiceDie.LocalizationTools;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.Tests
{
    public sealed class SettingsLocalizationTests
    {
        const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject host;
        SettingsPanel panel;
        string previousLanguage;
        string previousResourcePath;
        bool previousReactions;
        bool listening;

        [SetUp]
        public void SetUp()
        {
            previousLanguage = Localization.Language;
            previousResourcePath = Localization.ResourcePath;
            previousReactions = GameMasterDialogue.ReactionsEnabled;
            Localization.Load(LocalizationImporter.Read("Assets/Data/Localization/Strings.xlsx"));
            Localization.Language = Localization.Korean;
            host = new GameObject("Settings localization test");
            host.SetActive(false);
            panel = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/SettingsPanel"), host.transform)
                .GetComponent<SettingsPanel>();
        }

        [TearDown]
        public void TearDown()
        {
            if (listening)
            {
                Invoke(panel, "OnDisable");
                foreach (var text in panel.GetComponentsInChildren<LocalizedText>(true))
                    Invoke(text, "OnDisable");
            }
            Object.DestroyImmediate(host);
            GameMasterDialogue.ReactionsEnabled = previousReactions;
            Localization.ResourcePath = previousResourcePath;
            Localization.Unload();
            Localization.Language = previousLanguage;
        }

        [Test]
        public void EverySettingsTextUsesAnExistingLocalizationKey()
        {
            foreach (var text in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                var localized = text.GetComponent<LocalizedText>();
                Assert.That(localized, Is.Not.Null, text.name);
                Assert.That(Localization.Has(localized.Key), Is.True, $"{text.name}: {localized.Key}");
            }
        }

        [Test]
        public void OpenSettingsLabelsFollowLanguageChangesIncludingSelectedOptions()
        {
            // The hierarchy stays inactive so the test never pauses a game or writes preferences.
            // Subscribe only the localization lifecycle used by an open settings panel.
            foreach (var text in panel.GetComponentsInChildren<LocalizedText>(true))
                Invoke(text, "OnEnable");
            Invoke(panel, "OnEnable");
            listening = true;
            GameMasterDialogue.ReactionsEnabled = true;
            Invoke(panel, "RefreshControlLabels");
            // Both values of each two-way setting are on screen; the toggle marks the current one.
            Assert.That(Options("languageToggle"), Is.EqualTo(new[] { "한국어", "English" }));
            Assert.That(Options("reactionsToggle"), Is.EqualTo(new[] { "표시", "숨김" }));
            Assert.That(Options("fullscreenToggle"), Is.EqualTo(new[] { "창 모드", "전체 화면" }));
            Assert.That(Field<SegmentedToggle>("languageToggle").RightOn, Is.False);
            Assert.That(Field<SegmentedToggle>("reactionsToggle").RightOn, Is.False);

            GameMasterDialogue.ReactionsEnabled = false;
            Localization.Language = Localization.English;

            Assert.That(Options("languageToggle"), Is.EqualTo(new[] { "한국어", "English" }));
            Assert.That(Options("reactionsToggle"), Is.EqualTo(new[] { "Shown", "Hidden" }));
            Assert.That(Options("fullscreenToggle"), Is.EqualTo(new[] { "Windowed", "Fullscreen" }));
            Assert.That(Field<SegmentedToggle>("languageToggle").RightOn, Is.True);
            Assert.That(Field<SegmentedToggle>("reactionsToggle").RightOn, Is.True);
            foreach (var text in panel.GetComponentsInChildren<LocalizedText>(true))
                if (text.Key == "ui.settings.title")
                    Assert.That(text.GetComponent<TMP_Text>().text, Is.EqualTo("Settings"));
        }

        [TestCase("masterVolume", "masterVolumeValue")]
        [TestCase("musicVolume", "musicVolumeValue")]
        [TestCase("sfxVolume", "sfxVolumeValue")]
        [TestCase("textSize", "textSizeValue")]
        public void SliderValuesUseTheLocalizedFormatAndRetainTheirNumber(string sliderField, string labelField)
        {
            Localization.Load(new LocalizationTable
            {
                entries = new[]
                {
                    new LocalizationTable.Entry { key = "ui.settings.percent", ko = "{0}퍼센트", en = "{0} percent" }
                }
            });
            var amount = Field<TMP_Text>(labelField);
            typeof(SettingsPanel).GetMethod("ShowValue", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { Field<Slider>(sliderField), amount, 0.87f });
            Assert.That(amount.text, Is.EqualTo("87퍼센트"));

            Localization.Language = Localization.English;
            amount.GetComponent<LocalizedText>().Refresh();
            Assert.That(amount.text, Is.EqualTo("87 percent"));
        }

        [TestCase("ui.return_menu.question", "메인메뉴로 돌아가시겠습니까?", "Return to the main menu?")]
        [TestCase("ui.return_menu.yes", "네", "Yes")]
        [TestCase("ui.return_menu.no", "아니요", "No")]
        public void ReturnConfirmationHasBothTranslations(string key, string korean, string english)
        {
            Assert.That(Localization.Get(key), Is.EqualTo(korean));
            Localization.Language = Localization.English;
            Assert.That(Localization.Get(key), Is.EqualTo(english));
        }

        string[] Options(string toggleField)
        {
            var labels = Field<SegmentedToggle>(toggleField).GetComponentsInChildren<TMP_Text>(true);
            return new[] { labels[0].text, labels[1].text };
        }

        T Field<T>(string name) => (T)typeof(SettingsPanel).GetField(name, InstancePrivate).GetValue(panel);

        static void Invoke(object target, string method)
            => target.GetType().GetMethod(method, InstancePrivate).Invoke(target, null);
    }
}
