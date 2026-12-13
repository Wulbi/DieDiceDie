using System.Collections.Generic;
using DieDiceDie;
using DieDiceDie.Dialogue;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SegmentedToggleTests
{
    GameObject _root;
    string _language;
    bool _reactions;
    bool _hadLanguagePref, _hadReactionsPref;
    string _languagePref;
    int _reactionsPref;

    [SetUp]
    public void SetUp()
    {
        _language = Localization.Language;
        _reactions = GameMasterDialogue.ReactionsEnabled;
        _hadLanguagePref = PlayerPrefs.HasKey(CasinoShell.LanguagePreferenceKey);
        _languagePref = PlayerPrefs.GetString(CasinoShell.LanguagePreferenceKey, "");
        _hadReactionsPref = PlayerPrefs.HasKey(CasinoShell.ReactionsKey);
        _reactionsPref = PlayerPrefs.GetInt(CasinoShell.ReactionsKey, 1);
        Localization.Unload();
        Localization.Language = Localization.Korean;
        _root = new GameObject("Canvas", typeof(Canvas));
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
        GameMasterDialogue.ReactionsEnabled = _reactions;
        if (_hadLanguagePref) PlayerPrefs.SetString(CasinoShell.LanguagePreferenceKey, _languagePref);
        else PlayerPrefs.DeleteKey(CasinoShell.LanguagePreferenceKey);
        if (_hadReactionsPref) PlayerPrefs.SetInt(CasinoShell.ReactionsKey, _reactionsPref);
        else PlayerPrefs.DeleteKey(CasinoShell.ReactionsKey);
        Localization.Language = _language;
        Localization.Unload();
    }

    SegmentedToggle Spawn()
    {
        var toggle = Object.Instantiate(Resources.Load<GameObject>(SegmentedToggle.PrefabPath), _root.transform)
            .GetComponent<SegmentedToggle>();
        toggle.Wire();
        return toggle;
    }

    static Button Side(SegmentedToggle toggle, string name)
    {
        foreach (var button in toggle.GetComponentsInChildren<Button>(true))
            if (button.name == name)
                return button;
        Assert.Fail("no side named " + name);
        return null;
    }

    [Test]
    public void ClickingTheOtherSide_ChangesOnce()
    {
        SegmentedToggle toggle = Spawn();
        var changes = new List<bool>();
        toggle.Changed += changes.Add;
        toggle.Set("창 모드", "전체 화면", false);
        Assert.IsFalse(toggle.RightOn);
        Assert.AreEqual(0, changes.Count, "Set is not a change");

        Side(toggle, "Right").onClick.Invoke();

        Assert.AreEqual(new[] { true }, changes.ToArray());
        Assert.IsTrue(toggle.RightOn);
    }

    [Test]
    public void ClickingTheSideThatIsOn_DoesNothing()
    {
        SegmentedToggle toggle = Spawn();
        int changes = 0;
        toggle.Changed += _ => changes++;
        toggle.Set("창 모드", "전체 화면", false);

        Side(toggle, "Left").onClick.Invoke();
        Assert.AreEqual(0, changes);

        Side(toggle, "Right").onClick.Invoke();
        Side(toggle, "Right").onClick.Invoke();
        Assert.AreEqual(1, changes);
    }

    [Test]
    public void BothOptionsShow_TheOneThatIsOnIsCrimsonAndBold()
    {
        SegmentedToggle toggle = Spawn();
        toggle.Set("창 모드", "전체 화면", true);

        TMP_Text left = Side(toggle, "Left").GetComponentInChildren<TMP_Text>(true);
        TMP_Text right = Side(toggle, "Right").GetComponentInChildren<TMP_Text>(true);
        Assert.AreEqual("창 모드", left.text);
        Assert.AreEqual("전체 화면", right.text);
        Assert.AreEqual(CasinoTheme.Text, right.color);
        Assert.AreEqual(FontStyles.Bold, right.fontStyle);
        Assert.AreEqual(CasinoTheme.InkSoft, left.color);
        Assert.AreEqual(FontStyles.Normal, left.fontStyle);
        Assert.AreEqual(CasinoTheme.Crimson, Side(toggle, "Right").GetComponent<Image>().color);
        Assert.AreEqual(0f, Side(toggle, "Left").GetComponent<Image>().color.a, "the other side is bare paper");
        Assert.AreEqual(56f, ((RectTransform)toggle.transform).sizeDelta.y);
    }

    // ---- in the settings window ----

    SettingsPanel SpawnSettings()
    {
        _root.SetActive(false); // inactive: nothing pauses, no panel lifecycle runs
        var panel = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/SettingsPanel"), _root.transform)
            .GetComponent<SettingsPanel>();
        foreach (var toggle in panel.GetComponentsInChildren<SegmentedToggle>(true))
            toggle.Wire();
        panel.Wire();
        return panel;
    }

    static SegmentedToggle Toggle(SettingsPanel panel, string name)
    {
        foreach (var toggle in panel.GetComponentsInChildren<SegmentedToggle>(true))
            if (toggle.name == name)
                return toggle;
        Assert.Fail("no toggle named " + name);
        return null;
    }

    [Test]
    public void Settings_ShowsTheCurrentValuesOnItsThreeToggles()
    {
        SettingsPanel panel = SpawnSettings();
        GameMasterDialogue.ReactionsEnabled = false;
        Localization.Language = Localization.English;

        panel.RefreshControlLabels();

        Assert.IsTrue(Toggle(panel, "Language Toggle").RightOn, "English is the right side");
        Assert.IsTrue(Toggle(panel, "Reactions Toggle").RightOn, "hidden is the right side");
        Assert.AreEqual(Screen.fullScreen, Toggle(panel, "Fullscreen Toggle").RightOn);
    }

    [Test]
    public void Settings_PickingEnglish_SwitchesTheLanguage_AndPickingItAgainLeavesIt()
    {
        SettingsPanel panel = SpawnSettings();
        panel.RefreshControlLabels();
        SegmentedToggle language = Toggle(panel, "Language Toggle");

        Side(language, "Right").onClick.Invoke();
        Assert.AreEqual(Localization.English, Localization.Language);
        Side(language, "Right").onClick.Invoke();
        Assert.AreEqual(Localization.English, Localization.Language);
        Side(language, "Left").onClick.Invoke();
        Assert.AreEqual(Localization.Korean, Localization.Language);
    }

    [Test]
    public void Settings_PickingHidden_TurnsShortLinesOff()
    {
        SettingsPanel panel = SpawnSettings();
        GameMasterDialogue.ReactionsEnabled = true;
        panel.RefreshControlLabels();
        SegmentedToggle reactions = Toggle(panel, "Reactions Toggle");

        Side(reactions, "Right").onClick.Invoke();
        Assert.IsFalse(GameMasterDialogue.ReactionsEnabled);
        Side(reactions, "Left").onClick.Invoke();
        Assert.IsTrue(GameMasterDialogue.ReactionsEnabled);
    }

    // Each language is named in itself, whichever language the game is in.
    [TestCase("ko")]
    [TestCase("en")]
    public void LanguageNames_AreWrittenInTheirOwnLanguage(string language)
    {
        Localization.Language = language;
        Assert.AreEqual("한국어", Localization.Get("ui.settings.language.ko"));
        Assert.AreEqual("English", Localization.Get("ui.settings.language.en"));
    }

    [Test]
    public void Window_IsAPaperSheet_WithOneCloseButton()
    {
        SettingsPanel panel = SpawnSettings();
        var card = (RectTransform)Find(panel.transform, "Settings Card");
        Assert.AreEqual(new Vector2(1040f, 928f), card.sizeDelta);
        Assert.AreEqual("frame", card.GetComponent<Image>().sprite.name);
        Assert.AreEqual("pill", Find(panel.transform, "Close Settings").GetComponent<Image>().sprite.name);
        Assert.AreEqual(0, panel.GetComponentsInChildren<MenuIcon>(true).Length, "words, not icons");
        Assert.AreEqual(3, panel.GetComponentsInChildren<SegmentedToggle>(true).Length);
        Assert.AreEqual(4, panel.GetComponentsInChildren<Slider>(true).Length);
        foreach (var slider in panel.GetComponentsInChildren<Slider>(true))
        {
            Assert.AreEqual(CasinoTheme.Crimson, slider.fillRect.GetComponent<Image>().color, slider.name);
            Assert.GreaterOrEqual(((RectTransform)slider.transform).rect.height, 56f, slider.name);
        }
    }

    // A live Slider stretches its handle over the slide area's height; the handle must still come out 30 x 44.
    [Test]
    public void SliderHandles_Are30By44_OnceTheSliderIsLive()
    {
        _root.SetActive(true);
        var panel = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/SettingsPanel"), _root.transform);
        Canvas.ForceUpdateCanvases();
        foreach (var slider in panel.GetComponentsInChildren<Slider>(true))
        {
            slider.value = slider.minValue;
            slider.value = slider.maxValue;
            Assert.AreEqual(30f, slider.handleRect.rect.width, 0.01f, slider.name);
            Assert.AreEqual(44f, slider.handleRect.rect.height, 0.01f, slider.name);
            Assert.AreEqual(10f, slider.fillRect.rect.height, 0.01f, slider.name);
        }
    }

    // Headings are in the body font like every other paper window; only the logo and Null's name use the title font.
    [Test]
    public void Headings_UseTheBodyFont()
    {
        SettingsPanel panel = SpawnSettings();
        foreach (var label in panel.GetComponentsInChildren<TMP_Text>(true))
            Assert.IsFalse(CasinoTheme.IsTitleLabel(label.name), label.name);
    }

    [TestCase("ko")]
    [TestCase("en")]
    public void Labels_FitInBothLanguages(string language)
    {
        _root.SetActive(true);
        Localization.Language = language;
        var panel = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/SettingsPanel"), _root.transform);
        foreach (var behaviour in panel.GetComponentsInChildren<SettingsPanel>(true))
            behaviour.enabled = false;
        foreach (var localized in panel.GetComponentsInChildren<LocalizedText>(true))
            localized.Refresh();
        Canvas.ForceUpdateCanvases();
        foreach (var label in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            label.ForceMeshUpdate();
            Assert.LessOrEqual(label.textBounds.size.x, label.rectTransform.rect.width + 3f, label.name + ": " + label.text);
        }
    }

    static Transform Find(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name)
                return t;
        Assert.Fail("nothing named " + name);
        return null;
    }
}
