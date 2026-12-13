using DieDiceDie;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ReturnToMenuSheetTests
{
    GameObject _root;
    string _language;

    [SetUp]
    public void SetUp()
    {
        _language = Localization.Language;
        Localization.Unload();
        Localization.Language = Localization.Korean;
        _root = new GameObject("Canvas", typeof(Canvas));
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
        Localization.Language = _language;
        Localization.Unload();
    }

    GameObject Spawn()
    {
        var panel = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/ReturnToMenuPanel"), _root.transform);
        foreach (var localized in panel.GetComponentsInChildren<LocalizedText>(true))
            localized.Refresh();
        return panel;
    }

    [Test]
    public void Sheet_IsA700WidePaperFrame_WithTheQuestionAndTwoAnswers()
    {
        GameObject panel = Spawn();
        var card = (RectTransform)Find(panel.transform, "Return Confirmation Card");
        Assert.AreEqual(700f, card.sizeDelta.x);
        Assert.AreEqual("frame", card.GetComponent<Image>().sprite.name);

        var question = Find(panel.transform, "Return Question").GetComponent<TMP_Text>();
        Assert.AreEqual("메인메뉴로 돌아가시겠습니까?", question.text);
        Assert.AreEqual(30f, question.fontSize);
        Assert.AreEqual(FontStyles.Bold, question.fontStyle);
        Assert.AreEqual(CasinoTheme.Ink, question.color);

        Assert.AreEqual("pill-quiet", Find(panel.transform, "No").GetComponent<Image>().sprite.name, "no is the quiet one");
        Assert.AreEqual("pill", Find(panel.transform, "Yes").GetComponent<Image>().sprite.name, "yes is the main one");
        Assert.AreEqual(2, panel.GetComponentsInChildren<Button>(true).Length);
        foreach (var button in panel.GetComponentsInChildren<Button>(true))
            Assert.GreaterOrEqual(((RectTransform)button.transform).sizeDelta.y, 56f, button.name);
        Assert.Less(Find(panel.transform, "No").position.x, Find(panel.transform, "Yes").position.x, "no on the left");
        Assert.AreEqual("Esc", Find(Find(panel.transform, "No"), "Key Label").GetComponent<TMP_Text>().text);
        Assert.AreEqual(4, panel.GetComponentsInChildren<TMP_Text>(true).Length, "question, no, Esc, yes: nothing else");
    }

    [TestCase("ko")]
    [TestCase("en")]
    public void Words_FitInBothLanguages(string language)
    {
        Localization.Language = language;
        GameObject panel = Spawn();
        Canvas.ForceUpdateCanvases();
        foreach (var label in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            label.ForceMeshUpdate();
            Assert.IsNotEmpty(label.text, label.name);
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
