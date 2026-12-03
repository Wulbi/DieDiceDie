using NUnit.Framework;
using UnityEngine;
using DieDiceDie.UI;

namespace DieDiceDie.Tests
{
    public class RerollDiceIconsTests
    {
        [Test]
        public void SetCount_ShowsOneIconPerRemainingReroll()
        {
            var root = new GameObject("root", typeof(RectTransform));
            var icons = RerollDiceIcons.Create((RectTransform)root.transform);
            icons.SetCount(3); Assert.AreEqual(3, icons.VisibleCount);
            icons.SetCount(0); Assert.AreEqual(0, icons.VisibleCount);
            icons.SetCount(5); Assert.AreEqual(5, icons.VisibleCount);
            icons.SetCount(-1); Assert.AreEqual(0, icons.VisibleCount);
            Object.DestroyImmediate(root);
        }
    }
}
