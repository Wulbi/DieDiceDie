using System.Reflection;
using DieDiceDie.UI;
using NUnit.Framework;
using UnityEngine;

namespace DieDiceDie.Tests
{
    public sealed class ReturnToMenuPanelTests
    {
        GameObject view;
        ReturnToMenuPanel panel;
        float originalTimeScale;

        [SetUp]
        public void SetUp()
        {
            originalTimeScale = Time.timeScale;
            var prefab = Resources.Load<GameObject>("UI/Panel/ReturnToMenuPanel");
            Assert.That(prefab, Is.Not.Null);
            view = Object.Instantiate(prefab);
            panel = view.GetComponent<ReturnToMenuPanel>();
            Assert.That(panel, Is.Not.Null);
            view.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            if (panel != null)
                panel.OnExit();
            if (view != null)
                Object.DestroyImmediate(view);
            Time.timeScale = originalTimeScale;
        }

        [TestCase(0f)]
        [TestCase(0.37f)]
        [TestCase(1f)]
        public void CancelRestoresTheExactPreviousTimeScale(float before)
        {
            Time.timeScale = before;
            panel.OnEnter();
            Assert.That(Time.timeScale, Is.Zero);

            panel.OnExit();

            Assert.That(Time.timeScale, Is.EqualTo(before));
            Assert.That(view.activeSelf, Is.False);
        }

        [Test]
        public void RepeatedOpenDoesNotReplaceTheSavedPauseState()
        {
            Time.timeScale = 0.5f;
            panel.OnEnter();
            panel.OnEnter();

            panel.OnExit();

            Assert.That(Time.timeScale, Is.EqualTo(0.5f));
        }

        [Test]
        public void ClosingAnUnopenedPanelDoesNotChangeTimeScale()
        {
            Time.timeScale = 0.4f;

            panel.OnExit();

            Assert.That(Time.timeScale, Is.EqualTo(0.4f));
        }

        [Test]
        public void ConfirmingAClosedPanelCannotReloadTheGame()
        {
            Time.timeScale = 0.4f;

            panel.ConfirmReturn();

            Assert.That(Time.timeScale, Is.EqualTo(0.4f));
            Assert.That(view.activeSelf, Is.False);
        }

        [Test]
        public void DisablingAnOpenPanelRestoresItsPauseState()
        {
            Time.timeScale = 0.6f;
            panel.OnEnter();

            // Edit Mode does not run the normal Play Mode MonoBehaviour lifecycle.
            typeof(ReturnToMenuPanel).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(panel, null);

            Assert.That(Time.timeScale, Is.EqualTo(0.6f));
        }

        [Test]
        public void ConfirmationLivesAboveTheGamePanels()
        {
            Assert.That(panel.TypeOfPanel, Is.EqualTo(UIPanelType.RETURN_TO_MENU_PANEL));
            Assert.That(panel.TypeOfPanelStyle, Is.EqualTo(UIPanelStyleType.WINDOW));
            Assert.That(panel.Layer, Is.EqualTo(UIPanelLayer.Overlay));
        }
    }
}
