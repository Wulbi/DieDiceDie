using DieDiceDie;
using DieDiceDie.Shop;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopInfoBarTests
{
    GameObject _root;

    [SetUp]
    public void SetUp()
    {
        Localization.Unload();
        Localization.Language = "ko";
        _root = new GameObject("Canvas", typeof(Canvas));
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
        Localization.Language = "ko";
    }

    [Test]
    public void For_NamesTheMachineAndItsNextPrice()
    {
        ShopInfo dice = ShopInfoBar.For(UIPanelType.DICE_SHOP_PANEL, 24, false);
        Assert.AreEqual("ui.shop.panel.dice.title", dice.NameKey);
        Assert.AreEqual("ui.shop.info.dice", dice.DescriptionKey);
        Assert.AreEqual(24, dice.Cost);
        Assert.IsFalse(dice.Spent);

        Assert.AreEqual("ui.shop.panel.pencil.title", ShopInfoBar.For(UIPanelType.PENCIL_SHOP_PANEL, 10, false).NameKey);
        Assert.AreEqual("ui.shop.info.pencil", ShopInfoBar.For(UIPanelType.PENCIL_SHOP_PANEL, 10, false).DescriptionKey);
        Assert.AreEqual("ui.shop.panel.sticker.title", ShopInfoBar.For(UIPanelType.STICKER_SHOP_PANEL, 0, false).NameKey);
        Assert.AreEqual(0, ShopInfoBar.For(UIPanelType.STICKER_SHOP_PANEL, 0, false).Cost, "a free use is 0, not blank");
    }

    [Test]
    public void For_ASpentMachineHasNoPrice()
    {
        ShopInfo sticker = ShopInfoBar.For(UIPanelType.STICKER_SHOP_PANEL, 0, true);
        Assert.IsNull(sticker.Cost);
        Assert.IsTrue(sticker.Spent);
        Assert.AreEqual("ui.shop.info.sticker", sticker.DescriptionKey);
    }

    ShopInfoBarView SpawnBar()
        => Object.Instantiate(Resources.Load<ShopInfoBarView>(ShopInfoBarView.PrefabPath), _root.transform);

    [Test]
    public void View_ShowsNameDescriptionAndPrice()
    {
        var bar = SpawnBar();
        bar.Show(ShopInfoBar.For(UIPanelType.DICE_SHOP_PANEL, 24, false));

        Assert.AreEqual("주사위 뽑기", Label(bar, "Info Name").text);
        Assert.AreEqual("주사위 3개를 뽑고 하나를 골라, 내 주사위에 추가하거나 교체합니다.", Label(bar, "Info Description").text);
        Assert.AreEqual("24", Label(bar, "Info Value").text);
        Assert.IsFalse(Label(bar, "Info Idle").gameObject.activeSelf);
    }

    [Test]
    public void View_SpentMachineSaysSoInsteadOfAPrice()
    {
        var bar = SpawnBar();
        bar.Show(ShopInfoBar.For(UIPanelType.STICKER_SHOP_PANEL, 0, true));
        Assert.AreEqual("크레딧 부족", Label(bar, "Info Value").text);
    }

    class BrokeMachine : GachaMachine
    {
        public override bool IsSpent => true;
    }

    // A machine the player cannot pay for is not lit or clickable, but pointing at it still says what it is.
    [Test]
    public void PointingAtASpentMachine_ShowsItsInfoWithoutLightingIt()
    {
        var host = new GameObject("shop", typeof(ShopInteraction));
        var machineHost = new GameObject("machine", typeof(BrokeMachine));
        try
        {
            var interaction = host.GetComponent<ShopInteraction>();
            var machine = machineHost.GetComponent<BrokeMachine>();
            int fired = 0;
            interaction.HoverChanged += () => fired++;

            interaction.SetPointed(machine);
            Assert.AreSame(machine, interaction.Pointed);
            Assert.IsNull(interaction.Hovered, "not lit, not clickable");
            Assert.AreEqual(1, fired);
            interaction.SetPointed(machine);
            Assert.AreEqual(1, fired);
            interaction.SetPointed(null);
            Assert.IsNull(interaction.Pointed);
            Assert.AreEqual(2, fired);
        }
        finally
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(machineHost);
        }
    }

    // What is drawn must lie inside the label's own box, give or take a glyph's side bearing (isTextOverflowing does not
    // catch a no-wrap line running wide).
    static void AssertFits(TMP_Text label, string what)
    {
        label.ForceMeshUpdate();
        Assert.LessOrEqual(label.textBounds.size.x, label.rectTransform.rect.width + 3f, what + " width: " + label.text);
    }

    [Test]
    public void FitCheck_CatchesALineThatRunsWide()
    {
        var bar = SpawnBar();
        bar.Show(ShopInfoBar.For(UIPanelType.DICE_SHOP_PANEL, 24, false));
        TMP_Text name = Label(bar, "Info Name");
        name.enableAutoSizing = false;
        name.text = new string('W', 200);
        Canvas.ForceUpdateCanvases();
        name.ForceMeshUpdate();
        Assert.Greater(name.textBounds.size.x, name.rectTransform.rect.width);
    }

    [Test]
    public void View_IdleAsksToHoverAMachine()
    {
        var bar = SpawnBar();
        bar.Show(ShopInfoBar.For(UIPanelType.DICE_SHOP_PANEL, 24, false));
        bar.ShowIdle();

        Assert.IsTrue(Label(bar, "Info Idle").gameObject.activeSelf);
        Assert.AreEqual("기계에 마우스를 올려 보세요.", Label(bar, "Info Idle").text);
        Assert.IsFalse(Label(bar, "Info Name").gameObject.activeSelf);
        Assert.IsFalse(Label(bar, "Info Value").gameObject.activeSelf);
        Assert.IsFalse(bar.transform.Find("Divider").gameObject.activeSelf, "no price rule beside an empty box");
        Assert.IsFalse(bar.transform.Find("Price/Chip").gameObject.activeSelf, "no chip without a price");

        bar.Show(ShopInfoBar.For(UIPanelType.DICE_SHOP_PANEL, 24, false));
        Assert.IsTrue(bar.transform.Find("Divider").gameObject.activeSelf);
        Assert.IsTrue(bar.transform.Find("Price/Chip").gameObject.activeSelf);
    }

    // The hub is paper and crimson like the duel HUD; the dark treatment of the shop windows must not repaint it.
    [Test]
    public void Hub_KeepsItsOwnLook_AfterTheThemeIsApplied()
    {
        var hub = Object.Instantiate(Resources.Load<GameObject>("UI/Panel/ShopPanel"), _root.transform);
        CasinoTheme.Apply(hub.transform);

        Assert.AreEqual(CasinoTheme.Crimson, Label(hub.transform, "Shop Title").color);
        Assert.AreEqual(CasinoTheme.Ink, Label(hub.transform, "Credits Value").color);
        Assert.AreEqual(CasinoTheme.Crimson, Label(hub.transform, "Info Value").color);
        var next = hub.transform.Find("Next Duel");
        Assert.AreEqual("pill", next.GetComponent<Image>().sprite.name);
        Assert.AreEqual(CasinoTheme.Text, Label(next, "Label").color);
        Assert.IsNull(hub.GetComponent<Image>(), "the hub has no backdrop of its own: the table shows through");
    }

    // Review Focus 1: English is about twice as long and must stay on one line inside the box.
    [TestCase(UIPanelType.DICE_SHOP_PANEL)]
    [TestCase(UIPanelType.PENCIL_SHOP_PANEL)]
    [TestCase(UIPanelType.STICKER_SHOP_PANEL)]
    public void English_FitsTheInfoBox(UIPanelType panel) => InfoBoxFits(panel, "en");

    [TestCase(UIPanelType.DICE_SHOP_PANEL)]
    [TestCase(UIPanelType.PENCIL_SHOP_PANEL)]
    [TestCase(UIPanelType.STICKER_SHOP_PANEL)]
    public void Korean_FitsTheInfoBox(UIPanelType panel) => InfoBoxFits(panel, "ko");

    void InfoBoxFits(UIPanelType panel, string language)
    {
        Localization.Language = language;
        var bar = SpawnBar();
        CasinoTheme.Apply(_root.transform);
        bar.Show(ShopInfoBar.For(panel, 1234, false));
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)bar.transform);
        Canvas.ForceUpdateCanvases();

        foreach (string name in new[] { "Info Name", "Info Description", "Info Value" })
        {
            TMP_Text label = Label(bar, name);
            label.ForceMeshUpdate();
            Assert.AreEqual(1, label.textInfo.lineCount, name);
            AssertFits(label, name);
            Assert.GreaterOrEqual(label.fontSize, 18f, name);
        }
        bar.Show(ShopInfoBar.For(panel, 0, true));
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)bar.transform);
        Canvas.ForceUpdateCanvases();
        AssertFits(Label(bar, "Info Value"), "spent");
    }

    // Review Focus 6: the plate grows with the number and stays centred.
    [Test]
    public void Plate_GrowsWithTheCredits_AndStaysCentred()
    {
        var plate = Object.Instantiate(Resources.Load<ShopPlateView>(ShopPlateView.PrefabPath), _root.transform);
        var rect = (RectTransform)plate.transform;

        plate.Show(71);
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        float narrow = rect.rect.width;
        Assert.AreEqual(0f, rect.anchoredPosition.x + rect.rect.center.x, 0.01f);
        Assert.AreEqual("71", Label(plate, "Credits Value").text);
        Assert.AreEqual("상점", Label(plate, "Shop Title").text);

        plate.Show(1234);
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        Assert.Greater(rect.rect.width, narrow);
        Assert.LessOrEqual(rect.rect.width, 520f);
        Assert.AreEqual(0f, rect.anchoredPosition.x + rect.rect.center.x, 0.01f);
        Assert.AreEqual(0.5f, rect.anchorMin.x);
        Assert.AreEqual(0.5f, rect.pivot.x);
    }

    [Test]
    public void HoverChanged_FiresOnlyWhenTheHoveredMachineChanges()
    {
        var host = new GameObject("shop", typeof(ShopInteraction));
        var machineHost = new GameObject("machine", typeof(GachaMachine));
        try
        {
            var interaction = host.GetComponent<ShopInteraction>();
            var machine = machineHost.GetComponent<GachaMachine>();
            int fired = 0;
            interaction.HoverChanged += () => fired++;

            interaction.SetHovered(null);
            Assert.AreEqual(0, fired);
            interaction.SetHovered(machine);
            interaction.SetHovered(machine);
            Assert.AreEqual(1, fired);
            Assert.AreSame(machine, interaction.Hovered);
            interaction.SetHovered(null);
            Assert.AreEqual(2, fired);
        }
        finally
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(machineHost);
        }
    }

    // In the shop the top plate is the shop plate and the duel widgets step aside.
    [Test]
    public void DuelHud_ShowsOnlyOutsideTheShop()
    {
        Assert.IsTrue(GamePanel.ShowsDuelHud(GameManager.ProgressPhase.Playing));
        Assert.IsTrue(GamePanel.ShowsDuelHud(GameManager.ProgressPhase.OpponentTurn));
        Assert.IsTrue(GamePanel.ShowsDuelHud(GameManager.ProgressPhase.RoundResult));
        Assert.IsFalse(GamePanel.ShowsDuelHud(GameManager.ProgressPhase.Shop));
    }

    [TestCase("ui.shop.title")]
    [TestCase("ui.shop.info.dice")]
    [TestCase("ui.shop.info.pencil")]
    [TestCase("ui.shop.info.sticker")]
    [TestCase("ui.shop.info.idle")]
    [TestCase("ui.shop.info.spent")]
    [TestCase("ui.shop.next_duel")]
    [TestCase("ui.shop.credits_label")]
    public void Keys_AreInTheStringTable(string key) => Assert.IsTrue(Localization.Has(key), key);

    static TMP_Text Label(Component view, string name)
    {
        foreach (var label in view.GetComponentsInChildren<TMP_Text>(true))
            if (label.name == name)
                return label;
        Assert.Fail("no label named " + name);
        return null;
    }
}
