using System;
using System.Collections.Generic;
using DieDiceDie.UI;
using GameLogic.Enum;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace DieDiceDie.Tests
{
    public sealed class UIArtTests
    {
        [Test]
        public void EveryScoringCategoryLoadsDistinctCroppedArtwork()
        {
            var textures = new HashSet<Texture2D>();
            foreach (YachtPointEnum category in Enum.GetValues(typeof(YachtPointEnum)))
            {
                if (category == YachtPointEnum.NONE)
                    continue;

                Sprite sprite = CasinoArt.ScoreRow(category);
                Assert.That(sprite, Is.Not.Null, category.ToString());
                Assert.That(textures.Add(sprite.texture), Is.True, category + " reused another category's artwork.");
                Assert.That(sprite.rect.height, Is.LessThan(sprite.texture.height * 0.8f),
                    category + " still includes the source canvas's transparent top and bottom padding.");
                Assert.That(sprite.rect.width / sprite.rect.height, Is.InRange(4f, 5.5f), category.ToString());
            }
            Assert.That(textures.Count, Is.EqualTo(26));
            Assert.That(CasinoArt.ScoreRow(YachtPointEnum.NONE), Is.Null);
        }

        [TestCase(YachtPointEnum.FULLHOUSE, "full-house")]
        [TestCase(YachtPointEnum.FOURKIND, "four-of-a-kind")]
        [TestCase(YachtPointEnum.NUM20, "number-20")]
        public void SpecialAndExtendedCategoriesUseTheirOwnImage(YachtPointEnum category, string name)
        {
            Assert.That(CasinoArt.ScoreRow(category).name, Is.EqualTo(name));
        }

        [Test]
        public void SelectedDialoguePanelAndAdvanceDieLoadWithoutOuterCanvasPadding()
        {
            Sprite panel = CasinoArt.DialoguePanel;
            Sprite advance = CasinoArt.DialogueAdvance;
            Assert.That(panel, Is.Not.Null);
            Assert.That(advance, Is.Not.Null);
            Assert.That(panel.rect.width / panel.rect.height, Is.InRange(3.5f, 4.2f));
            Assert.That(panel.rect.height, Is.LessThan(panel.texture.height));
            Assert.That(advance.rect.width / advance.rect.height, Is.InRange(0.9f, 1.1f));
            Assert.That(advance.rect.width, Is.LessThan(advance.texture.width));
            Assert.That(advance.border, Is.EqualTo(Vector4.zero));
        }

        [TestCase("Category 1")]
        [TestCase("Heading")]
        public void OpponentLabelsReceiveThemedFontBeforeAnotherThemePass(string objectName)
        {
            var host = new GameObject("Opponent Label Font Test", typeof(RectTransform));
            host.SetActive(false);
            try
            {
                var panel = host.AddComponent<GameMasterScorePanel>();
                var addLabel = typeof(GameMasterScorePanel).GetMethod("AddLabel",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var label = (TMP_Text)addLabel.Invoke(panel, new object[]
                {
                    objectName, "풀하우스", 26f, 0f, 0f, 1f, 1f, TextAlignmentOptions.Left
                });

                Assert.That(label.font, Is.SameAs(CasinoTheme.FontFor(objectName)));
                Assert.That(label.font.fallbackFontAssetTable, Is.Not.Empty,
                    "Dynamically created opponent labels need the Korean font fallback immediately.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
    }
}
