using DieDiceDie;
using DieDiceDie.Characters;
using DieDiceDie.PlayLoop;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class TitleScreenTests
{
    GameObject _root;
    GameObject _stageHost;
    GameObject _cameraHost;
    string _language;

    [SetUp]
    public void SetUp()
    {
        _language = Localization.Language;
        Localization.Unload();
        Localization.Language = "ko";
        _root = new GameObject("Canvas", typeof(Canvas));
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
        if (_stageHost != null) Object.DestroyImmediate(_stageHost);
        if (_cameraHost != null) Object.DestroyImmediate(_cameraHost);
        NullCameraTarget.Override = null;
        Localization.Language = _language;
        Localization.Unload();
    }

    // ---- the table view behind the title ----

    DialogueStage Stage(out Camera camera)
    {
        _cameraHost = new GameObject("Presentation Camera", typeof(Camera));
        camera = _cameraHost.GetComponent<Camera>();
        camera.transform.position = new Vector3(10f, 8f, -31f);
        _cameraHost.SetActive(false); // as in the scene: off until a dialogue beat
        _stageHost = new GameObject("Dialogue Stage", typeof(DialogueStage));
        var stage = _stageHost.GetComponent<DialogueStage>();
        var so = new SerializedObject(stage);
        so.FindProperty("dialogueCamera").objectReferenceValue = camera;
        so.ApplyModifiedPropertiesWithoutUndo();
        return stage;
    }

    [Test]
    public void Title_ShowsNullThroughTheDialogueCamera_MovedAsideForTheMenu()
    {
        DialogueStage stage = Stage(out Camera camera);

        Assert.IsTrue(stage.EnterTitle());

        Assert.IsTrue(stage.IsTitle);
        Assert.IsTrue(camera.gameObject.activeSelf);
        Assert.IsTrue(camera.enabled);
        Assert.AreEqual(new Vector3(10f, 8f, -31f) + DialogueStage.TitleOffset, camera.transform.position);
        Assert.Less(DialogueStage.TitleOffset.x, 0f, "the camera steps left, so Null stands right of the menu");
        Assert.AreSame(camera, NullCameraTarget.Override, "the censor box faces this camera");
        Assert.IsFalse(stage.IsActive, "no dialogue beat is running");
    }

    [Test]
    public void LeavingTheTitle_PutsTheCameraBack()
    {
        DialogueStage stage = Stage(out Camera camera);
        stage.EnterTitle();
        stage.EnterTitle(); // twice must not shift twice

        stage.ExitTitle();

        Assert.IsFalse(stage.IsTitle);
        Assert.IsFalse(camera.gameObject.activeSelf);
        Assert.AreEqual(new Vector3(10f, 8f, -31f), camera.transform.position);
        Assert.IsNull(NullCameraTarget.Override);
        stage.ExitTitle(); // harmless
        Assert.AreEqual(new Vector3(10f, 8f, -31f), camera.transform.position);
    }

    // Starting the run from the title goes straight into a dialogue beat: it must find the camera at its own pose.
    [Test]
    public void ADialogueBeat_TakesOverFromTheTitle()
    {
        DialogueStage stage = Stage(out Camera camera);
        stage.EnterTitle();
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; // no PanelRoot in an edit-mode test

        stage.Enter();
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;

        Assert.IsFalse(stage.IsTitle);
        Assert.IsTrue(stage.IsActive);
        Assert.IsTrue(camera.gameObject.activeSelf);
        Assert.AreEqual(new Vector3(10f, 8f, -31f), camera.transform.position);

        stage.Exit();
        Assert.IsFalse(camera.gameObject.activeSelf, "back to how the scene had it");
    }

    // ---- the opening: start button to Null's first line ----

    // The opening beat must not cut: it starts where the title left the camera and glides to the dialogue pose.
    [Test]
    public void TheOpeningBeat_StartsAtTheTitlePose_AndGlidesToTheDialoguePose()
    {
        DialogueStage stage = Stage(out Camera camera);
        stage.EnterTitle();
        stage.ExitTitle(); // the title panel closes first, in the same frame, when start is pressed
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; // no PanelRoot in an edit-mode test

        stage.Enter(keepTitlePose: true);
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;

        Assert.IsTrue(stage.IsActive);
        Assert.IsFalse(stage.IsTitle);
        Assert.AreEqual(new Vector3(10f, 8f, -31f) + DialogueStage.TitleOffset, camera.transform.position);

        Drain(stage.GlideHome(0f));
        Assert.AreEqual(new Vector3(10f, 8f, -31f), camera.transform.position);
        stage.Exit();
    }

    [Test]
    public void ABeatWithoutATitleBeforeIt_StartsAtTheDialoguePose()
    {
        DialogueStage stage = Stage(out Camera camera);
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;

        stage.Enter(keepTitlePose: true);
        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;

        Assert.AreEqual(new Vector3(10f, 8f, -31f), camera.transform.position);
        stage.Exit();
    }

    [Test]
    public void Spotlights_SwitchAllTheirLightsTogether()
    {
        var host = new GameObject("Spotlights", typeof(StageSpotlights));
        var a = new GameObject("A", typeof(Light)).GetComponent<Light>();
        var b = new GameObject("B", typeof(Light)).GetComponent<Light>();
        try
        {
            var spotlights = host.GetComponent<StageSpotlights>();
            var so = new SerializedObject(spotlights);
            var lights = so.FindProperty("lights");
            lights.arraySize = 2;
            lights.GetArrayElementAtIndex(0).objectReferenceValue = a;
            lights.GetArrayElementAtIndex(1).objectReferenceValue = b;
            so.ApplyModifiedPropertiesWithoutUndo();

            spotlights.TurnOff();
            Assert.IsFalse(spotlights.IsLit);
            Assert.IsFalse(a.enabled || b.enabled);

            spotlights.TurnOn();
            Assert.IsTrue(spotlights.IsLit);
            Assert.IsTrue(a.enabled && b.enabled);
        }
        finally
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(a.gameObject);
            Object.DestroyImmediate(b.gameObject);
        }
    }

    // Runs a coroutine to its end without a player loop (0-second glides finish in one step).
    static void Drain(System.Collections.IEnumerator routine)
    {
        while (routine.MoveNext())
            if (routine.Current is System.Collections.IEnumerator inner)
                Drain(inner);
    }

    [Test]
    public void WithoutACamera_TheTitleKeepsItsBlackBackdrop()
    {
        _stageHost = new GameObject("Dialogue Stage", typeof(DialogueStage));
        Assert.IsFalse(_stageHost.GetComponent<DialogueStage>().EnterTitle());
    }

    // ---- the menu ----

    GameObject SpawnTitle()
    {
        var title = Object.Instantiate(Resources.Load<GameObject>("UI/LogoPanel"), _root.transform);
        CasinoTheme.Apply(Find(title.transform, "Title Menu"));
        return title;
    }

    [Test]
    public void Menu_IsAColumnOnTheLeft_LogoThenFourButtons()
    {
        GameObject title = SpawnTitle();
        var menu = (RectTransform)Find(title.transform, "Title Menu");
        Assert.AreEqual(new Vector2(0f, 1f), menu.anchorMin);
        Assert.AreEqual(new Vector2(0f, 1f), menu.anchorMax);
        Assert.AreEqual(new Vector2(96f, -84f), menu.anchoredPosition);
        Assert.AreEqual(420f, menu.sizeDelta.x);

        var logo = Find(title.transform, "Logo").GetComponent<Image>();
        Assert.AreEqual("logo-stacked", logo.sprite.name);
        Assert.IsTrue(logo.preserveAspect);
        Assert.AreEqual(400f, logo.rectTransform.sizeDelta.y);
        Assert.IsNull(Find(title.transform, "Game Title"), "the logo image replaces the text title");

        string[] names = { "Start Game", "Start Tutorial", "Open Settings", "Quit Game" };
        float y = 400f + 44f;
        for (int i = 0; i < names.Length; i++)
        {
            var button = (RectTransform)Find(title.transform, names[i]);
            Assert.AreSame(menu, button.parent, names[i]);
            float height = i == 0 ? 84f : 64f;
            Assert.AreEqual(height, button.sizeDelta.y, names[i]);
            Assert.AreEqual(-y, button.anchoredPosition.y, 0.01f, names[i] + " top");
            Assert.AreEqual(i == 0 ? "pill" : "pill-ghost", button.GetComponent<Image>().sprite.name, names[i]);
            y += height + 16f;
        }
        Assert.AreEqual(40f, Label(Find(title.transform, "Start Game"), "Label").fontSizeMax);
    }

    [Test]
    public void Shade_DarkensTheLeftHalfBehindTheMenu()
    {
        GameObject title = SpawnTitle();
        var shade = Find(title.transform, "Title Shade").GetComponent<Image>();
        Assert.AreEqual("shade-left", shade.sprite.name);
        Assert.AreEqual(960f, shade.rectTransform.sizeDelta.x);
        Assert.AreEqual(0f, shade.rectTransform.anchorMin.x);
        Assert.AreEqual(0f, shade.rectTransform.anchorMax.x);
        Assert.IsFalse(shade.raycastTarget);
        Assert.Less(Find(title.transform, "Title Shade").GetSiblingIndex(), Find(title.transform, "Title Menu").GetSiblingIndex());
    }

    // The panel is fitted to a 16:9 box; on a taller or wider screen the shade must still reach the screen's edges.
    [Test]
    public void Shade_ReachesPastThe16By9Box()
    {
        GameObject title = SpawnTitle();
        var shade = (RectTransform)Find(title.transform, "Title Shade");
        Assert.GreaterOrEqual(shade.sizeDelta.y, 4000f, "taller screens");
        var fill = (RectTransform)Find(title.transform, "Title Shade Fill");
        Assert.IsNotNull(fill, "wider screens: solid dark left of the gradient");
        Assert.AreEqual(1f, fill.pivot.x);
        Assert.AreEqual(0f, fill.anchorMax.x);
        Assert.AreEqual(0f, fill.anchoredPosition.x);
        Assert.GreaterOrEqual(fill.sizeDelta.x, 4000f);
        Assert.GreaterOrEqual(fill.sizeDelta.y, 4000f);
        var image = fill.GetComponent<Image>();
        Assert.AreEqual(0.96f, image.color.a, 0.01f);
        Assert.IsFalse(image.raycastTarget);
    }

    // With settings open over the title, arrow keys must not walk the menu behind it (Quit would fire on Enter).
    [Test]
    public void MenuButtons_AreNotReachableByKeyboardNavigation()
    {
        GameObject title = SpawnTitle();
        foreach (var button in title.GetComponentsInChildren<Button>(true))
            Assert.AreEqual(Navigation.Mode.None, button.navigation.mode, button.name);
    }

    [TestCase("ko")]
    [TestCase("en")]
    public void ButtonLabels_FitInBothLanguages(string language)
    {
        Localization.Language = language;
        GameObject title = SpawnTitle();
        foreach (var localized in title.GetComponentsInChildren<LocalizedText>(true))
            localized.Refresh();
        Canvas.ForceUpdateCanvases();
        foreach (string name in new[] { "Start Game", "Start Tutorial", "Open Settings", "Quit Game" })
        {
            TMP_Text label = Label(Find(title.transform, name), "Label");
            label.ForceMeshUpdate();
            Assert.IsNotEmpty(label.text, name);
            Assert.LessOrEqual(label.textBounds.size.x, label.rectTransform.rect.width + 3f, name + ": " + label.text);
        }
    }

    [Test]
    public void SettingsButton_HasItsWords()
    {
        Localization.Language = "ko";
        Assert.AreEqual("설정", Localization.Get("ui.logo.settings"));
        Localization.Language = "en";
        Assert.AreEqual("SETTINGS", Localization.Get("ui.logo.settings"));
    }

    // Settings open from the title too (before a run has started); only another open menu stops them.
    [TestCase(false, true, true)]
    [TestCase(true, true, false)]
    [TestCase(false, false, false)]
    public void Settings_CanOpenBeforeTheRunStarts(bool menuOpen, bool gameExists, bool expected)
        => Assert.AreEqual(expected, CasinoShell.CanOpenSettings(menuOpen, gameExists));

    static Transform Find(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name)
                return t;
        return null;
    }

    static TMP_Text Label(Transform root, string name)
    {
        foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            if (label.name == name)
                return label;
        Assert.Fail("no label named " + name);
        return null;
    }
}
