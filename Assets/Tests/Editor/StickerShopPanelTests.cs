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
            _host = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/StickerShopPanel"));
            _host.GetComponent<StickerShopPanel>().OnEnter();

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

        // ---- the label printer look ----

        [TestCase(Localization.Korean)]
        [TestCase(Localization.English)]
        public void ApplyLabel_NamesTheStickerWhenThereIsOne(string language)
        {
            Localization.Language = language;
            StickerId id = StickerId.Mult(YachtPointEnum.NUM9);

            Assert.That(StickerShopPanel.ApplyLabel(null), Is.EqualTo(Localization.Get("ui.shop.stick")));
            Assert.That(StickerShopPanel.ApplyLabel(id), Is.EqualTo(Localization.Get("ui.shop.apply_named", StickerText.Name(id))));
            Assert.That(StickerShopPanel.ApplyLabel(id), Does.Contain(StickerText.Name(id)));
            Assert.That(StickerShopPanel.ApplyLabel(id), Does.Not.Contain("{"));
        }

        [TestCase("풀 하우스 ×1.5", "풀 하우스 <b><color=#73050D>×1.5</color></b>")]
        [TestCase("Full House +5", "Full House <b><color=#73050D>+5</color></b>")]
        [TestCase("상점 값 10% 할인", "상점 값 <b><color=#73050D>10%</color></b> 할인")]
        [TestCase("×2 그리고 +3", "<b><color=#73050D>×2</color></b> 그리고 <b><color=#73050D>+3</color></b>")]
        [TestCase("상점 가격 \u221210%", "상점 가격 <b><color=#73050D>\u221210%</color></b>")]
        [TestCase("숫자 없는 설명", "숫자 없는 설명")]
        [TestCase("", "")]
        public void Emphasize_MarksMultipliersAndBonusesInCrimson(string text, string expected)
            => Assert.That(StickerShopPanel.Emphasize(text), Is.EqualTo(expected));

        [Test]
        public void Emphasize_UsesTheThemeCrimson()
            => Assert.That("#" + ColorUtility.ToHtmlStringRGB(DieDiceDie.UI.CasinoTheme.Crimson), Is.EqualTo("#73050D"));

        [Test]
        public void Window_IsALabelPrinter()
        {
            _host = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/StickerShopPanel"));
            DieDiceDie.UI.CasinoTheme.Apply(_host.transform);

            Assert.That(_host.GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("frame"));
            var art = Find("Sheet Art").GetComponent<UnityEngine.UI.Image>();
            Assert.That(art.sprite.name, Is.EqualTo("bg-gloss"));
            Assert.That(art.type, Is.EqualTo(UnityEngine.UI.Image.Type.Tiled));

            // The printer's mouth along the top edge, 120 in from both sides, and the torn edge of the label roll below it.
            var mouth = (RectTransform)Find("Printer Slot");
            Assert.That(mouth.GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("printer-slot"));
            Assert.That(mouth.anchoredPosition.x, Is.EqualTo(120f));
            Assert.That(mouth.sizeDelta, Is.EqualTo(new Vector2(1200f, 22f)));
            var tear = Find("Tear Edge").GetComponent<UnityEngine.UI.Image>();
            Assert.That(tear.sprite.name, Is.EqualTo("tear-edge"));
            Assert.That(tear.type, Is.EqualTo(UnityEngine.UI.Image.Type.Tiled));
            Assert.That(((RectTransform)Find("Header")).anchoredPosition.y, Is.EqualTo(-44f), "the content starts below the printer");

            Assert.That(Find("Shop Credits"), Is.Null, "the credits are on the plate above the window");
            Assert.That(FindLabel("ShopHeading").color, Is.EqualTo(DieDiceDie.UI.CasinoTheme.Ink));
            Assert.That(Find("ReprintStickers").GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("pill-quiet"));
            Assert.That(Find("BackToShop").GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("pill-quiet"));
        }

        [Test]
        public void Cards_AreKissCutLabelsTiltedByHand()
        {
            _host = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/StickerShopPanel"));
            DieDiceDie.UI.CasinoTheme.Apply(_host.transform);

            float[] tilt = { 1.2f, 0f, 359f };
            for (int i = 0; i < 3; i++)
            {
                Transform card = Find("StickerSlot" + i);
                Assert.That(card.GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("sticker-card"));
                Assert.That(card.localEulerAngles.z, Is.EqualTo(tilt[i]).Within(0.01f), "card " + i);
                Assert.That(Child(card, "StickerArtFrame").localEulerAngles.z, Is.EqualTo(5f).Within(0.01f), "the sticker itself leans");
                // Picking sticks the sticker at once, so the card's own button is the main action.
                Assert.That(Child(card, "PickSticker" + i).GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("pill"));
                Assert.That(Child(card, "Picked Tab").gameObject.activeSelf, Is.False);
                Assert.That(FindLabel("StickerName" + i).fontSizeMax, Is.EqualTo(30f));
                Assert.That(FindLabel("StickerText" + i).fontSizeMax, Is.EqualTo(24f));
                Assert.That(FindLabel("StickerText" + i).richText, Is.True);
            }
        }

        [Test]
        public void PickedCard_TurnsYellowAndTheOthersFade()
        {
            _host = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/StickerShopPanel"));
            var panel = _host.GetComponent<StickerShopPanel>();

            panel.PaintSlot(1, picked: true, chosen: true);
            panel.PaintSlot(0, picked: true, chosen: false);
            panel.PaintSlot(2, picked: false, chosen: false);

            Assert.That(Find("StickerSlot1").GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("sticker-card-selected"));
            Assert.That(Child(Find("StickerSlot1"), "Picked Tab").gameObject.activeSelf, Is.True);
            Assert.That(Find("StickerSlot1").GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
            Assert.That(Find("StickerSlot0").GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("sticker-card"));
            Assert.That(Find("StickerSlot0").GetComponent<CanvasGroup>().alpha, Is.EqualTo(0.55f).Within(0.001f));
            Assert.That(Child(Find("StickerSlot0"), "Picked Tab").gameObject.activeSelf, Is.False);
            Assert.That(Find("StickerSlot2").GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
            // The sticker is already on: the chosen card has nothing left to press.
            Assert.That(Child(Find("StickerSlot1"), "PickSticker1").gameObject.activeSelf, Is.False);
            Assert.That(Child(Find("StickerSlot0"), "PickSticker0").gameObject.activeSelf, Is.True);
            Assert.That(Child(Find("StickerSlot2"), "PickSticker2").gameObject.activeSelf, Is.True);
        }

        [Test]
        public void OwnedStickers_SitOnALabelStripWithRoomForOneMore()
        {
            _host = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/StickerShopPanel"));
            DieDiceDie.UI.CasinoTheme.Apply(_host.transform);

            var strip = (RectTransform)Find("Owned Strip");
            Assert.That(strip.GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("label-strip"));
            Assert.That(strip.sizeDelta.y, Is.EqualTo(88f), "84 high plus its 4px shadow");
            Assert.That(strip.GetComponentInChildren<DieDiceDie.UI.StickerStripView>(true), Is.Not.Null);
            Assert.That(Child(strip, "Next Sticker").GetComponent<UnityEngine.UI.Image>().sprite.name, Is.EqualTo("circle-dashed"));
            Assert.That(FindLabel("Owned Hint").GetComponent<LocalizedText>(), Is.Not.Null);
        }

        [Test]
        public void Strings_ForTheStickerPrinter()
        {
            Localization.Language = Localization.Korean;
            Assert.That(Localization.Get("ui.shop.panel.sticker.hint"), Is.EqualTo("이번 방문에 붙일 스티커를 골라주세요."));
            Assert.That(Localization.Get("ui.shop.apply_named", "금지된 열쇠"), Is.EqualTo("금지된 열쇠 붙이기"));
            Assert.That(Localization.Get("ui.shop.stickers.added_here"), Is.EqualTo("붙이면 여기에 추가됩니다"));
            Localization.Language = Localization.English;
            Assert.That(Localization.Get("ui.shop.apply_named", "Forbidden Key"), Is.EqualTo("Apply Forbidden Key"));
            Assert.That(Localization.Get("ui.shop.stickers.added_here"), Is.EqualTo("Applied stickers appear here"));
            Assert.That(Localization.Get("ui.shop.panel.sticker.hint"), Is.EqualTo("Choose one sticker to apply this visit."));
        }

        // Review Focus 1: the longest sticker name still fits its card and its "Apply …" button, in both languages.
        [TestCase(Localization.Korean)]
        [TestCase(Localization.English)]
        public void LongestStickerName_FitsTheCard(string language)
        {
            Localization.Language = language;
            _host = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/StickerShopPanel"), new GameObject("Canvas", typeof(Canvas)).transform);
            DieDiceDie.UI.CasinoTheme.Apply(_host.transform);
            string longest = "";
            foreach (StickerId id in StickerCatalog.All)
                if (StickerText.Name(id).Length > longest.Length)
                    longest = StickerText.Name(id);
            Assert.That(longest, Is.Not.Empty);

            TMP_Text name = FindLabel("StickerName0");
            name.text = longest;
            TMP_Text pick = Child(Find("PickSticker0"), "Pick Label").GetComponent<TMP_Text>();
            pick.text = Localization.Get("ui.shop.apply_named", longest);
            Canvas.ForceUpdateCanvases();
            foreach (TMP_Text label in new[] { name, pick })
            {
                label.ForceMeshUpdate();
                Assert.That(label.textBounds.size.x, Is.LessThanOrEqualTo(label.rectTransform.rect.width + 3f), label.text);
            }
            Object.DestroyImmediate(_host.transform.parent.gameObject);
            _host = null;
        }

        Transform Find(string objectName)
        {
            foreach (var t in _host.GetComponentsInChildren<Transform>(true))
                if (t.name == objectName)
                    return t;
            return null;
        }

        static Transform Child(Transform root, string objectName)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == objectName)
                    return t;
            return null;
        }

        TMP_Text FindLabel(string labelName)
        {
            foreach (var label in _host.GetComponentsInChildren<TMP_Text>(true))
                if (label.name == labelName)
                    return label;
            Assert.Fail(labelName + " is not in the prefab.");
            return null;
        }
    }
}
