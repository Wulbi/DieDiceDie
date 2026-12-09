using DieDiceDie.Score;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;

public class BonusProgressViewTests
{
    static readonly Color Pending = new(0.35f, 0.35f, 0.35f, 0.5f);
    static readonly Color Earned = new(0.1f, 0.1f, 0.1f, 1f);

    GameObject _root;
    BonusProgressView _view;
    TMP_Text _value, _progress;
    RectTransform _fill;

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("Bonus", typeof(RectTransform));
        _value = Child<TextMeshProUGUI>("Value");
        _progress = Child<TextMeshProUGUI>("Progress");
        _fill = (RectTransform)new GameObject("Fill", typeof(RectTransform)).transform;
        _fill.SetParent(_root.transform, false);
        _view = _root.AddComponent<BonusProgressView>();
        _view.EditorSet(_value, _progress, _fill);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_root);

    T Child<T>(string name) where T : Component
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(_root.transform, false);
        return child.AddComponent<T>();
    }

    [Test]
    public void CardWithoutBonusShowsAnEmptyBar()
    {
        _view.Show(default);
        Assert.That(_progress.text, Is.EqualTo("-"));
        Assert.That(_fill.anchorMax.x, Is.Zero);
    }

    [Test]
    public void ProgressShowsSubtotalAgainstThreshold()
    {
        _view.Show(new BonusProgress(18, 63, 35, false));
        Assert.That(_value.text, Is.EqualTo("+35"));
        Assert.That(_progress.text, Is.EqualTo("18 / 63"));
        Assert.That(_fill.anchorMax.x, Is.EqualTo(18f / 63f).Within(0.0001f));
        Assert.That(_value.color, Is.EqualTo(Pending));
    }

    [Test]
    public void EarnedBonusFillsTheBarAndDarkensTheValue()
    {
        _view.Show(new BonusProgress(70, 63, 35, true));
        Assert.That(_progress.text, Is.EqualTo("70 / 63"));
        Assert.That(_fill.anchorMax.x, Is.EqualTo(1f));
        Assert.That(_value.color, Is.EqualTo(Earned));
    }
}
