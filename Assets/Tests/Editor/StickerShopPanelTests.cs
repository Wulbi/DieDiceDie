using DieDiceDie.Stickers;
using GameLogic.Enum;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace DieDiceDie.Tests
{
    public sealed class StickerShopPanelTests
    {
        string _language;
        GameObject _host;

        [SetUp]
        public void SetUp()
        {
            _language = Localization.Language;
            Localization.Unload();
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
                Object.DestroyImmediate(_host);
            Localization.Language = _language;
            Localization.Unload();
        }

        [TestCase(Localization.Korean)]
        [TestCase(Localization.English)]
        public void CardShowsTheStickersNameAboveItsDescription(string language)
        {
            Localization.Language = language;
            var tuning = new StickerTuning();
            StickerId id = StickerId.Mult(YachtPointEnum.NUM9);

            StickerShopPanel.SlotTexts(id, tuning, out string name, out string description);

            Assert.That(name, Is.EqualTo(StickerText.Name(id)));
            Assert.That(name, Is.Not.Empty);
            Assert.That(description, Is.EqualTo(StickerText.Describe(id, tuning)));
        }

        [TestCase(Localization.Korean)]
        [TestCase(Localization.English)]
        public void PickedLineNamesTheStickerAndItsEffect(string language)
        {
            Localization.Language = language;
            var tuning = new StickerTuning();
            StickerId id = StickerId.Common(StickerEffect.CreditGain);

            string line = StickerShopPanel.PickedDetail(id, tuning);

            Assert.That(line, Does.Contain(StickerText.Name(id)));
            Assert.That(line, Does.Contain(StickerText.Describe(id, tuning)));
            Assert.That(line, Does.Not.Contain("{"));
        }

        [Test]
        public void EachSlotHasASingleLineNameLabelAboveTheDescription()
        {
            _host = new GameObject("Sticker shop panel test", typeof(RectTransform));
            var panel = _host.AddComponent<StickerShopPanel>();
            panel.OnEnter();

            for (int i = 0; i < 3; i++)
            {
                var name = FindLabel("StickerName" + i);
                var description = FindLabel("StickerText" + i);
                Assert.That(name.transform.parent, Is.SameAs(description.transform.parent), "same card");
                Assert.That(name.rectTransform.anchorMin.y, Is.GreaterThanOrEqualTo(description.rectTransform.anchorMax.y),
                    "the name sits above the description");
                Assert.That(name.textWrappingMode, Is.EqualTo(TextWrappingModes.NoWrap));
                Assert.That(name.enableAutoSizing, Is.True, "long names shrink instead of overflowing");
                Assert.That(name.fontStyle & FontStyles.Bold, Is.EqualTo(FontStyles.Bold));
            }
        }

        TMP_Text FindLabel(string labelName)
        {
            foreach (var label in _host.GetComponentsInChildren<TMP_Text>(true))
                if (label.name == labelName)
                    return label;
            Assert.Fail(labelName + " was not built.");
            return null;
        }
    }
}
