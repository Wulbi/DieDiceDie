using System;
using System.Collections.Generic;
using System.Reflection;
using DieDiceDie.Dialogue;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DieDiceDie.Tests
{
    public sealed class DialogueLineEndTests
    {
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
        GameObject host;
        GameObject gameHost;
        GameMasterDialogue panel;
        GameManager game;
        object previousGame;
        object previousUi;
        object previousView;
        string previousLanguage;
        string previousResourcePath;
        Dictionary<UIPanelType, BasePanel> openPanels;

        [SetUp]
        public void SetUp()
        {
            previousGame = typeof(GameManager).GetField("instance", PrivateStatic).GetValue(null);
            previousUi = typeof(UIManager).GetField("_instance", PrivateStatic).GetValue(null);
            previousView = typeof(GameMasterDialogue).GetField("_view", PrivateStatic).GetValue(null);
            previousLanguage = Localization.Language;
            previousResourcePath = Localization.ResourcePath;
            Localization.Load(new LocalizationTable
            {
                entries = new[]
                {
                    new LocalizationTable.Entry { key = "dlg.passive_test.1", ko = "첫 번째 줄", en = "First line" },
                    new LocalizationTable.Entry { key = "dlg.passive_test.2", ko = "두 번째 줄", en = "Second line" }
                }
            });
            Localization.Language = Localization.Korean;

            gameHost = new GameObject("Dialogue pause fixture");
            gameHost.SetActive(false);
            game = gameHost.AddComponent<GameManager>();
            typeof(GameManager).GetField("instance", PrivateStatic).SetValue(null, game);

            var manager = (UIManager)Activator.CreateInstance(typeof(UIManager), true);
            openPanels = new Dictionary<UIPanelType, BasePanel>();
            typeof(UIManager).GetField("panelDict", PrivateInstance).SetValue(manager, openPanels);
            typeof(UIManager).GetField("_instance", PrivateStatic).SetValue(null, manager);

            host = new GameObject("Dialogue line-end fixture");
            host.SetActive(false);
            panel = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/DialoguePanel"), host.transform)
                .GetComponent<GameMasterDialogue>();
            host.SetActive(true);
            panel.gameObject.SetActive(true);
            Field<RectTransform>("_card").gameObject.SetActive(true);
            // Edit Mode does not run the gameplay lifecycle; exercise its real button wiring explicitly.
            Invoke("Awake");
            Set("_blocking", true);
            Set("_tutorial", false);
            Set("_eventId", "passive_test");
            Set("_lineCount", 2);
            Set("_lineIndex", 0);
            Invoke("ConfigureAdvance");
            Invoke("ShowLine");
            Set("_lineShownFrame", Time.frameCount - 1);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(gameHost);
            typeof(GameManager).GetField("instance", PrivateStatic).SetValue(null, previousGame);
            typeof(UIManager).GetField("_instance", PrivateStatic).SetValue(null, previousUi);
            typeof(GameMasterDialogue).GetField("_view", PrivateStatic).SetValue(null, previousView);
            Localization.ResourcePath = previousResourcePath;
            Localization.Unload();
            Localization.Language = previousLanguage;
        }

        [Test]
        public void PrefabBindsAPassiveBlinkingDie()
        {
            var indicator = Field<CanvasGroup>("_lineEndIndicator");
            Assert.That(indicator, Is.Not.Null);
            Assert.That(indicator.GetComponent<Button>(), Is.Null);
            Assert.That(indicator.interactable, Is.False);
            Assert.That(indicator.blocksRaycasts, Is.False);
            foreach (var graphic in indicator.GetComponentsInChildren<Graphic>(true))
                Assert.That(graphic.raycastTarget, Is.False, graphic.name);
            var animator = indicator.GetComponent<Animator>();
            Assert.That(animator, Is.Not.Null);
            Assert.That(animator.updateMode, Is.EqualTo(AnimatorUpdateMode.UnscaledTime));
            Assert.That(animator.runtimeAnimatorController, Is.Not.Null);
            Assert.That(animator.runtimeAnimatorController.animationClips, Is.Not.Empty);
            Assert.That(animator.runtimeAnimatorController.animationClips[0].isLooping, Is.True);
        }

        [Test]
        public void TheCardsOnlyButtonIsTheTutorialAction()
        {
            // Lines advance on any key or a click; the language switch lives in the settings panel.
            var buttons = Field<RectTransform>("_card").GetComponentsInChildren<Button>(true);
            Assert.That(buttons, Is.EqualTo(new[] { Field<Button>("_advance") }));
        }

        [Test]
        public void BlockingLineShowsIndicatorWhileTheTutorialActionButtonIsHidden()
        {
            Assert.That(Field<CanvasGroup>("_lineEndIndicator").gameObject.activeSelf, Is.True);
            Assert.That(Field<Button>("_advance").gameObject.activeSelf, Is.False);
        }

        [Test]
        public void AdvanceStepsOnlyOnceAndCannotReuseTheSameFrame()
        {
            Invoke("Advance");
            Assert.That(Field<int>("_lineIndex"), Is.EqualTo(1));
            Invoke("Advance");
            Assert.That(Field<int>("_lineIndex"), Is.EqualTo(1));
        }

        [Test]
        public void ShowingALineBlocksInputFromItsOpeningFrame()
        {
            Invoke("ShowLine");
            Invoke("Advance");
            Assert.That(Field<int>("_lineIndex"), Is.Zero);
        }

        [Test]
        public void UiPauseBlocksAdvance()
        {
            game.SetUiPaused(true);
            Invoke("Advance");
            Assert.That(Field<int>("_lineIndex"), Is.Zero);
        }

        [TestCase(UIPanelType.SETTINGS_PANEL)]
        [TestCase(UIPanelType.RETURN_TO_MENU_PANEL)]
        public void OpenMenuModalBlocksAdvanceEvenBeforeTheGamePauseFlagUpdates(UIPanelType modal)
        {
            // UIManager's query is keyed by its registry; the test only needs an active registered panel.
            openPanels.Add(modal, panel);
            Assert.That(game.IsUiPaused, Is.False);
            Invoke("Advance");
            Assert.That(Field<int>("_lineIndex"), Is.Zero);
        }

        [Test]
        public void DismissingAModalCannotReuseItsSubmitKeyOnTheFirstResumedFrame()
        {
            game.SetUiPaused(true);
            Invoke("Update");
            game.SetUiPaused(false);
            Invoke("Update");
            Invoke("Advance");
            Assert.That(Field<int>("_lineIndex"), Is.Zero);
        }

        [Test]
        public void ReactionLinesNeverShowTheIndicator()
        {
            Set("_blocking", false);
            Invoke("ShowLine");
            Assert.That(Field<CanvasGroup>("_lineEndIndicator").gameObject.activeSelf, Is.False);
        }

        [Test]
        public void TutorialKeepsItsOriginalSkipOrStartAction()
        {
            Set("_tutorial", true);
            Invoke("SetLinePresentation", false);
            Invoke("ConfigureAdvance");
            Assert.That(Field<Button>("_advance").gameObject.activeSelf, Is.True);
            Assert.That(Field<CanvasGroup>("_lineEndIndicator").gameObject.activeSelf, Is.False);
        }

        [Test]
        public void ClosingThePanelHidesTheIndicator()
        {
            panel.OnExit();
            Assert.That(Field<CanvasGroup>("_lineEndIndicator").gameObject.activeSelf, Is.False);
        }

        T Field<T>(string name) => (T)typeof(GameMasterDialogue).GetField(name, PrivateInstance).GetValue(panel);
        void Set(string name, object value) => typeof(GameMasterDialogue).GetField(name, PrivateInstance).SetValue(panel, value);
        void Invoke(string method, params object[] args)
            => typeof(GameMasterDialogue).GetMethod(method, PrivateInstance).Invoke(panel, args);
    }
}
