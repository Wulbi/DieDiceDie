using DieDiceDie;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DuelActionBarTests
{
    const GameManager.ProgressPhase Playing = GameManager.ProgressPhase.Playing;
    GameObject _root;
    DuelActionBar _bar;

    [SetUp]
    public void SetUp()
    {
        Localization.Unload();
        Localization.Language = "ko";
        _root = new GameObject("Canvas", typeof(Canvas));
        _bar = Object.Instantiate(Resources.Load<DuelActionBar>(DuelActionBar.PrefabPath), _root.transform);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_root);

    [Test]
    public void RollLabel_SaysRollFirst_ThenRollAgain()
    {
        Assert.AreEqual("ui.duel.roll.first", DuelActionBar.RollLabelKey(false));
        Assert.AreEqual("ui.duel.roll.again", DuelActionBar.RollLabelKey(true));
    }

    // Review Focus 4: the button must refuse exactly when Space is ignored. GameManager.RollDice ignores every roll
    // once the count is 0 (the count includes the first roll of the turn), in any phase but Playing.
    [Test]
    public void CanRoll_MatchesTheRollGuard()
    {
        Assert.IsFalse(DuelActionBar.CanRoll(Playing, 0, true));
        Assert.IsFalse(DuelActionBar.CanRoll(Playing, 0, false));
        Assert.IsTrue(DuelActionBar.CanRoll(Playing, 3, false));
        Assert.IsTrue(DuelActionBar.CanRoll(Playing, 1, true));
        Assert.IsFalse(DuelActionBar.CanRoll(GameManager.ProgressPhase.OpponentTurn, 3, false));
        Assert.IsFalse(DuelActionBar.CanRoll(GameManager.ProgressPhase.Shop, 3, true));
    }

    // The top values empty out while dice are in the air, so "has this turn rolled yet" comes from the count:
    // it only refills to the maximum at the start of a turn and drops by one per roll.
    [Test]
    public void HasRolledThisTurn_ComesFromTheRerollCount_NotFromSettledDice()
    {
        Assert.IsFalse(DuelActionBar.HasRolledThisTurn(3, 3));
        Assert.IsTrue(DuelActionBar.HasRolledThisTurn(2, 3));
        Assert.IsTrue(DuelActionBar.HasRolledThisTurn(0, 3));
    }

    [Test]
    public void CardsHint_FollowsWhetherTheCardsAreOpen()
    {
        Assert.AreEqual("ui.duel.hint.toggle_cards", DuelActionBar.CardsHintKey(true));
        Assert.AreEqual("ui.duel.hint.show_cards", DuelActionBar.CardsHintKey(false));
    }

    [Test]
    public void Show_BeforeTheFirstRoll()
    {
        _bar.Show(3, 3, false, true, true);

        Assert.AreEqual("굴리기", Label("Roll Label").text);
        Assert.AreEqual("리롤 3번 남음", Label("Rerolls Label").text);
        Assert.AreEqual("점수표 접기", Label("Hint Label").text);
        Assert.IsTrue(_bar.GetComponentInChildren<Button>().interactable);
        Assert.AreEqual(3, _bar.GetComponentInChildren<RerollDiceIcons>().ActiveCount);
    }

    [Test]
    public void Show_WithNoRerollsLeft_DisablesTheButton()
    {
        _bar.Show(0, 3, true, false, false);

        Assert.AreEqual("다시 굴리기", Label("Roll Label").text);
        Assert.AreEqual("리롤 0번 남음", Label("Rerolls Label").text);
        Assert.AreEqual("점수표 펴기", Label("Hint Label").text);
        Assert.IsFalse(_bar.GetComponentInChildren<Button>().interactable);
        Assert.AreEqual(0, _bar.GetComponentInChildren<RerollDiceIcons>().ActiveCount);
        Assert.AreEqual(3, _bar.GetComponentInChildren<RerollDiceIcons>().VisibleCount);
    }

    [Test]
    public void English_FitsTheBar()
    {
        Localization.Language = "en";
        _bar.Show(3, 3, true, true, true);
        Canvas.ForceUpdateCanvases();

        Assert.AreEqual("Roll again", Label("Roll Label").text);
        foreach (string name in new[] { "Roll Label", "Rerolls Label", "Hint Label" })
        {
            TMP_Text label = Label(name);
            label.ForceMeshUpdate();
            Assert.IsFalse(label.isTextOverflowing, name);
            Assert.LessOrEqual(label.textBounds.size.x, label.rectTransform.rect.width + 2f, name);
        }
        Localization.Language = "ko";
    }

    [TestCase("ui.duel.roll.first")]
    [TestCase("ui.duel.roll.again")]
    [TestCase("ui.duel.rerolls_left")]
    [TestCase("ui.duel.hint.toggle_cards")]
    [TestCase("ui.duel.hint.show_cards")]
    public void Keys_AreInTheStringTable(string key) => Assert.IsTrue(Localization.Has(key), key);

    TMP_Text Label(string name)
    {
        foreach (var label in _bar.GetComponentsInChildren<TMP_Text>(true))
            if (label.name == name)
                return label;
        Assert.Fail("no label named " + name);
        return null;
    }
}
