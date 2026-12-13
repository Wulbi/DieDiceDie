using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using DieDiceDie.UI;

namespace DieDiceDie.Tests
{
    public class RerollDiceIconsTests
    {
        RerollDiceIcons icons;
        GameObject root;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("root", typeof(RectTransform));
            icons = RerollDiceIcons.Create((RectTransform)root.transform);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void SetCount_KeepsSpentRerollsVisibleButInactive()
        {
            icons.SetCount(3, 3); Assert.AreEqual(3, icons.VisibleCount); Assert.AreEqual(3, icons.ActiveCount);
            icons.SetCount(1, 3); Assert.AreEqual(3, icons.VisibleCount); Assert.AreEqual(1, icons.ActiveCount);
            icons.SetCount(0, 3); Assert.AreEqual(3, icons.VisibleCount); Assert.AreEqual(0, icons.ActiveCount);
        }

        [Test]
        public void SetCount_ShowsAllAsActiveWhenTokensExceedMax()
        {
            icons.SetCount(5, 3);
            Assert.AreEqual(5, icons.VisibleCount);
            Assert.AreEqual(5, icons.ActiveCount);
            icons.SetCount(2, 3);
            Assert.AreEqual(3, icons.VisibleCount);
            Assert.AreEqual(2, icons.ActiveCount);
        }

        [Test]
        public void SetCount_ClampsNegativeValues()
        {
            icons.SetCount(-1, -1);
            Assert.AreEqual(0, icons.VisibleCount);
            Assert.AreEqual(0, icons.ActiveCount);
        }

        // A spent reroll is the same chip at 28% opacity (DESIGN.md), leftmost first.
        [Test]
        public void SpentIcons_AreTheSameChipAt28Percent_FromTheLeft()
        {
            icons.SetCount(1, 3);
            var images = icons.GetComponentsInChildren<Image>();
            Assert.AreEqual(3, images.Length);
            Assert.AreEqual(1f, images[2].color.a, 0.001f, "rightmost icon stays lit");
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(0.28f, images[i].color.a, 0.001f, "spent icon is faded");
                Assert.AreEqual(images[2].color.r, images[i].color.r, 0.001f, "same colour as a lit chip");
            }
        }

        [Test]
        public void Chips_Are28Wide()
        {
            icons.SetCount(3, 3);
            foreach (var image in icons.GetComponentsInChildren<Image>())
                Assert.AreEqual(new Vector2(28f, 28f), image.rectTransform.sizeDelta);
        }
    }
}
