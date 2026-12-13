using DieDiceDie;
using DieDiceDie.Dice;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PencilStepsTests
{
    const string WindowPath = "UI/Panel/PencilShopPanel";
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

    // ---- the rule ----

    [Test]
    public void States_TheStepAfterTheFilledOnesIsNow()
    {
        CollectionAssert.AreEqual(new[] { StepState.Now, StepState.Todo, StepState.Todo }, PencilSteps.States(3, 0));
        CollectionAssert.AreEqual(new[] { StepState.Done, StepState.Done, StepState.Now }, PencilSteps.States(3, 2));
        CollectionAssert.AreEqual(new[] { StepState.Done, StepState.Done }, PencilSteps.States(2, 2));
    }

    [Test]
    public void States_OutOfRangeCountsAreClamped()
    {
        CollectionAssert.AreEqual(new[] { StepState.Done, StepState.Done }, PencilSteps.States(2, 5));
        CollectionAssert.AreEqual(new[] { StepState.Now, StepState.Todo }, PencilSteps.States(2, -1));
        Assert.AreEqual(0, PencilSteps.States(0, 0).Length);
    }

    // A D20 has twenty faces and up to nineteen new numbers: the tiles shrink so three steps still fit the sheet.
    [TestCase(4, 84f)]
    [TestCase(8, 84f)]
    [TestCase(9, 56f)]
    [TestCase(20, 56f)]
    public void TileSize_ShrinksForManyChoices(int count, float expected)
        => Assert.AreEqual(expected, PencilSteps.TileSize(count));

    [Test]
    public void Tiles_WrapInsideTheStepColumn()
    {
        Assert.AreEqual(8, PencilSteps.PerRow(772f, 84f, 12f));
        Assert.AreEqual(12, PencilSteps.PerRow(772f, 56f, 8f));
        Assert.AreEqual(1, PencilSteps.Rows(8, 8));
        Assert.AreEqual(2, PencilSteps.Rows(20, 12));
        Assert.AreEqual(0, PencilSteps.Rows(0, 12));
        // Die, twenty faces, nineteen numbers: the tallest case stays above the memo (655 high).
        float faces = PencilSteps.Rows(20, 12) * (56f + 22f + 6f), numbers = PencilSteps.Rows(19, 12) * (56f + 8f);
        Assert.LessOrEqual(44f + 112f + 18f + 44f + faces + 18f + 44f + numbers, 655f);
    }

    // ---- a pencil card ----

    PencilCardView SpawnCard()
        => Object.Instantiate(Resources.Load<PencilCardView>(PencilCardView.PrefabPath), _root.transform);

    [Test]
    public void Card_IsAPencilInItsKindColour()
    {
        PencilCardView card = SpawnCard();
        Color blue = PencilSteps.KindColors[0];
        card.Show("숫자 칸 연필", "점수표 칸 하나를 숫자 칸으로 바꿔요", "크레딧 8", blue, false, false);

        Assert.AreEqual("숫자 칸 연필", Label(card, "Pencil Name").text);
        Assert.AreEqual("크레딧 8", Label(card, "Pencil Cost").text);
        Assert.AreEqual("점수표 칸 하나를 숫자 칸으로 바꿔요", Label(card, "Pencil Use").text);
        Assert.AreEqual("pencil-card", Find(card.transform, "Pencil").GetComponent<Image>().sprite.name);
        Assert.AreEqual(Color.white, Find(card.transform, "Pencil").GetComponent<Image>().color, "the kind colour goes on the bands, not the whole pencil");
        Assert.AreEqual(blue, Find(card.transform, "Bands").GetComponent<Image>().color);
        Assert.AreEqual(PencilCardView.BodyColor, Find(card.transform, "Body").GetComponent<Image>().color);
        Assert.AreEqual(0f, ((RectTransform)Find(card.transform, "Pencil")).anchoredPosition.x);
        Assert.AreEqual(1f, card.GetComponent<CanvasGroup>().alpha);
    }

    [Test]
    public void Card_ChosenSlidesOutAndTurnsGold()
    {
        PencilCardView card = SpawnCard();
        card.Show("주사위 면 연필", "내 주사위 면 하나의 숫자를 바꿔요", "크레딧 16", PencilSteps.KindColors[2], true, false);
        Assert.AreEqual(CasinoTheme.GoldLight, Find(card.transform, "Body").GetComponent<Image>().color);
        Assert.AreEqual(18f, ((RectTransform)Find(card.transform, "Pencil")).anchoredPosition.x);

        card.Show("주사위 면 연필", "내 주사위 면 하나의 숫자를 바꿔요", "크레딧 16", PencilSteps.KindColors[2], false, false);
        Assert.AreEqual(0f, ((RectTransform)Find(card.transform, "Pencil")).anchoredPosition.x);
    }

    [Test]
    public void Card_UsedIsFaded()
    {
        PencilCardView card = SpawnCard();
        card.Show("특수 족보 연필", "이번 상점에서 썼어요", "사용함", PencilSteps.KindColors[1], false, true);
        Assert.AreEqual(0.55f, card.GetComponent<CanvasGroup>().alpha, 0.001f);
    }

    [Test]
    public void Card_ClickIsPassedOn()
    {
        PencilCardView card = SpawnCard();
        int clicks = 0;
        card.Clicked += () => clicks++;
        card.Show("a", "b", "c", Color.red, false, false);
        card.GetComponentInChildren<Button>(true).onClick.Invoke();
        Assert.AreEqual(1, clicks);
    }

    // ---- a step header ----

    StepHeaderView SpawnStep()
        => Object.Instantiate(Resources.Load<StepHeaderView>(StepHeaderView.PrefabPath), _root.transform);

    [Test]
    public void Step_ShowsItsNumberNameAndWhatWasChosen()
    {
        StepHeaderView step = SpawnStep();
        step.Show(1, StepState.Done, "주사위", "7번 · D4");

        Assert.AreEqual("1", Label(step, "Step Number").text);
        Assert.IsNotNull(Label(step, "Step Number").GetComponent<HandwrittenText>(), "numbers are written by hand");
        Assert.AreEqual(34f, Label(step, "Step Number").fontSize);
        Assert.AreEqual("주사위", Label(step, "Step Title").text);
        Assert.AreEqual("7번 · D4", Label(step, "Step Summary").text);
    }

    [Test]
    public void Step_ColoursFollowItsState()
    {
        StepHeaderView step = SpawnStep();
        Image dot = Find(step.transform, "Dot").GetComponent<Image>();

        step.Show(1, StepState.Done, "a", "");
        Assert.AreEqual(CasinoTheme.Ink, dot.color);
        Assert.AreEqual(CasinoTheme.Paper, Label(step, "Step Number").color);

        step.Show(2, StepState.Now, "a", "");
        Assert.AreEqual(CasinoTheme.Crimson, dot.color);
        Assert.AreEqual(CasinoTheme.Text, Label(step, "Step Number").color);

        step.Show(3, StepState.Todo, "a", "");
        Assert.AreEqual(StepHeaderView.EmptyColor, dot.color);
        Assert.AreEqual(CasinoTheme.Ink, Label(step, "Step Number").color);
        Assert.IsTrue(Find(step.transform, "Ring").gameObject.activeSelf);
    }

    // ---- a choice tile ----

    FaceTileView SpawnTile()
        => Object.Instantiate(Resources.Load<FaceTileView>(FaceTileView.PrefabPath), _root.transform);

    [Test]
    public void Tile_AFaceShowsWhichFaceItIsAndItsNumber()
    {
        FaceTileView tile = SpawnTile();
        tile.ShowFace("면 2", "2", true);

        Assert.AreEqual("면 2", Label(tile, "Caption").text);
        Assert.AreEqual("2", Label(tile, "Value").text);
        Assert.IsTrue(Find(tile.transform, "Chosen").gameObject.activeSelf);
        Assert.IsTrue(Find(tile.transform, "Line").gameObject.activeSelf);
        Assert.IsFalse(Find(tile.transform, "Dashed").gameObject.activeSelf);

        tile.ShowFace("면 3", "3", false);
        Assert.IsFalse(Find(tile.transform, "Chosen").gameObject.activeSelf);
    }

    [Test]
    public void Tile_ANewNumberIsPencilledInAndInksUnderThePointer()
    {
        FaceTileView tile = SpawnTile();
        tile.ShowNew("4", true);
        TMP_Text value = Label(tile, "New Value");

        Assert.AreEqual("4", value.text);
        Assert.IsNotNull(value.GetComponent<HandwrittenText>());
        Assert.AreEqual(CasinoTheme.Pencil, value.color);
        Assert.IsTrue(Find(tile.transform, "Dashed").gameObject.activeSelf);
        Assert.IsFalse(Find(tile.transform, "Line").gameObject.activeSelf);
        Assert.IsFalse(Label(tile, "Caption").gameObject.activeSelf);

        bool? hovered = null;
        tile.Hovered += on => hovered = on;
        tile.SetHovered(true);
        Assert.AreEqual(CasinoTheme.Crimson, Find(tile.transform, "Fill").GetComponent<Image>().color);
        Assert.AreEqual(CasinoTheme.Text, value.color);
        Assert.AreEqual(true, hovered);

        tile.SetHovered(false);
        Assert.AreEqual(CasinoTheme.Pencil, value.color);
        Assert.AreEqual(0f, Find(tile.transform, "Fill").GetComponent<Image>().color.a);
    }

    [Test]
    public void Tile_ThatCannotBeWrittenDoesNotReact()
    {
        FaceTileView tile = SpawnTile();
        int clicks = 0;
        tile.Clicked += () => clicks++;
        tile.ShowNew("4", false);
        tile.SetHovered(true);
        tile.GetComponent<Button>().onClick.Invoke();

        Assert.IsFalse(tile.GetComponent<Button>().interactable);
        Assert.AreEqual(0, clicks);
        Assert.AreEqual(0f, Find(tile.transform, "Fill").GetComponent<Image>().color.a);
    }

    [Test]
    public void Tile_ARowHasAPictureAndAName()
    {
        FaceTileView tile = SpawnTile();
        tile.ShowRow(CasinoTheme.Sprite("slot"), "3. 트레이", true, true);

        Assert.AreEqual("3. 트레이", Label(tile, "Row Label").text);
        Assert.IsTrue(Find(tile.transform, "Icon").gameObject.activeSelf);
        Assert.AreEqual(CasinoTheme.PaperHover, Find(tile.transform, "Fill").GetComponent<Image>().color);
        Assert.IsFalse(Label(tile, "Value").gameObject.activeSelf);

        int clicks = 0;
        tile.Clicked += () => clicks++;
        tile.GetComponent<Button>().onClick.Invoke();
        Assert.AreEqual(1, clicks);
    }

    // The die step reuses the dice bag slot: numbered, and the chosen one is lit.
    [Test]
    public void DieSlot_CanCarryANumberAndBeChosen()
    {
        var slot = Object.Instantiate(Resources.Load<DiceBagSlotView>("UI/Elements/DiceBagSlot"), _root.transform);
        slot.Show(new DiceBagSlot(DiceBagSlotKind.Owned, DieKind.D4, true), null, "7 · D4");
        Assert.AreEqual("7 · D4", Label(slot, "Slot Label").text);

        slot.SetSelected(true);
        Assert.AreEqual(CasinoTheme.PaperHover, Find(slot.transform, "Fill").GetComponent<Image>().color);
        slot.SetSelected(false);
        Assert.AreEqual(CasinoTheme.Paper, Find(slot.transform, "Fill").GetComponent<Image>().color);
    }

    // ---- the window ----

    [Test]
    public void Window_IsASpiralNotebook()
    {
        var window = Object.Instantiate(Resources.Load<GameObject>(WindowPath), _root.transform);
        CasinoTheme.Apply(window.transform);

        Assert.AreEqual("frame", window.GetComponent<Image>().sprite.name);
        var art = Find(window.transform, "Sheet Art").GetComponent<Image>();
        Assert.AreEqual("bg-grid", art.sprite.name);
        Assert.AreEqual(Image.Type.Tiled, art.type);
        var spiral = Find(window.transform, "Spiral");
        Assert.AreEqual("spiral", spiral.GetComponent<Image>().sprite.name);
        Assert.AreEqual(Image.Type.Tiled, spiral.GetComponent<Image>().type);
        Assert.AreEqual(6f, ((RectTransform)spiral).anchoredPosition.x);
        Assert.AreEqual(56f, ((RectTransform)spiral).sizeDelta.x);
        Assert.AreEqual(96f, ((RectTransform)Find(window.transform, "Header")).anchoredPosition.x, "the text starts right of the spiral");

        var memo = Find(window.transform, "Memo");
        Assert.AreEqual("memo", memo.GetComponent<Image>().sprite.name);
        Assert.AreEqual(0.6f, memo.localEulerAngles.z, 0.01f);
        Assert.AreEqual(CasinoTheme.Ink, Label(window.transform, "Memo Text").color);

        Assert.AreEqual(3, window.GetComponentsInChildren<PencilCardView>(true).Length);
        Assert.AreEqual(CasinoTheme.Ink, Label(window.transform, "ShopHeading").color);
        Assert.AreEqual("pill-quiet", Find(window.transform, "BackToShop").GetComponent<Image>().sprite.name);
        Assert.IsNull(Find(window.transform, "Shop Credits"));
    }

    [TestCase("ko")]
    [TestCase("en")]
    public void PencilCards_FitTheirWords(string language)
    {
        Localization.Language = language;
        PencilCardView card = SpawnCard();
        CasinoTheme.ApplyFonts(_root.transform);
        foreach (string kind in new[] { "number", "special", "face" })
        {
            card.Show(Localization.Get("ui.shop.pencil.title." + kind), Localization.Get("ui.shop.pencil.use." + kind),
                ShopPanelView.Price(999), Color.blue, true, false); // pencil prices stay in two or three digits
            Canvas.ForceUpdateCanvases();
            foreach (string name in new[] { "Pencil Name", "Pencil Cost", "Pencil Use" })
            {
                TMP_Text label = Label(card, name);
                label.ForceMeshUpdate();
                Assert.LessOrEqual(label.textBounds.size.x, label.rectTransform.rect.width + 3f, kind + " " + name + " width: " + label.text);
                if (name == "Pencil Use") // the only label that wraps
                    Assert.LessOrEqual(label.textBounds.size.y, label.rectTransform.rect.height + 0.5f, kind + " " + name + " height: " + label.text);
            }
        }
    }

    // Writing a hand from a drawn strip is free; the price on the pencil is for the next draw.
    [Test]
    public void MemoCost_IsFreeWhileADrawnHandWaits()
    {
        Assert.AreEqual(Localization.Get("ui.shop.reprint_free"), PencilShopPanel.MemoCost(DieDiceDie.Shop.ShopAction.SpecialPencil, 3, "크레딧 15"));
        Assert.AreEqual("크레딧 10", PencilShopPanel.MemoCost(DieDiceDie.Shop.ShopAction.SpecialPencil, 0, "크레딧 10"));
        Assert.AreEqual("크레딧 8", PencilShopPanel.MemoCost(DieDiceDie.Shop.ShopAction.FacePencil, 3, "크레딧 8"));
    }

    // Picking a die or a face redraws the steps; the die slots (live 3D previews) are kept, not rebuilt.
    [Test]
    public void DieSlots_AreReusedAcrossRedraws()
    {
        var window = Object.Instantiate(Resources.Load<GameObject>(WindowPath), _root.transform);
        var panel = window.GetComponent<PencilShopPanel>();
        var kinds = new[] { DieKind.D6, DieKind.D6, DieKind.D4 };

        DiceBagSlotView[] first = (DiceBagSlotView[])panel.ShowDieSlots(kinds, -1, 50f).Clone();
        DiceBagSlotView[] second = panel.ShowDieSlots(kinds, 2, 50f);

        Assert.AreEqual(3, second.Length);
        for (int i = 0; i < 3; i++)
            Assert.AreSame(first[i], second[i], "slot " + i);
        Assert.AreEqual("3 · D4", Label(second[2], "Slot Label").text);
        Assert.AreEqual(CasinoTheme.PaperHover, Find(second[2].transform, "Fill").GetComponent<Image>().color);
        Assert.AreEqual(new Vector2(60f + 2 * 112f, -50f), ((RectTransform)second[2].transform).anchoredPosition);

        // One die fewer (a swap elsewhere): the spare slot hides instead of lingering.
        DiceBagSlotView[] fewer = panel.ShowDieSlots(new[] { DieKind.D6, DieKind.D8 }, 0, 50f);
        Assert.AreEqual(2, fewer.Length);
        Assert.IsFalse(first[2].gameObject.activeSelf);
        Assert.AreEqual("2 · D8", Label(fewer[1], "Slot Label").text);
    }

    [TestCase("ui.shop.pencil.rule")]
    [TestCase("ui.shop.pencil.step.die")]
    [TestCase("ui.shop.pencil.step.face")]
    [TestCase("ui.shop.pencil.step.new_number")]
    [TestCase("ui.shop.pencil.step.slot")]
    [TestCase("ui.shop.pencil.step.new_hand")]
    [TestCase("ui.shop.pencil.step.write_now")]
    [TestCase("ui.shop.pencil.face_n")]
    [TestCase("ui.shop.pencil.memo.die")]
    [TestCase("ui.shop.pencil.memo.face")]
    [TestCase("ui.shop.pencil.memo.slot")]
    public void Keys_AreInTheStringTable(string key) => Assert.IsTrue(Localization.Has(key), key);

    static Transform Find(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name)
                return t;
        return null;
    }

    static TMP_Text Label(Component view, string name)
    {
        foreach (var label in view.GetComponentsInChildren<TMP_Text>(true))
            if (label.name == name)
                return label;
        Assert.Fail("no label named " + name);
        return null;
    }
}
