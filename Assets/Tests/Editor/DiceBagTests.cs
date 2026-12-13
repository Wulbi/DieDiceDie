using System.Collections.Generic;
using System.Linq;
using DieDiceDie;
using DieDiceDie.Dice;
using DieDiceDie.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DiceBagTests
{
    const string WindowPath = "UI/Panel/DiceShopPanel";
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

    static DieKind[] Sixes(int count) => Enumerable.Repeat(DieKind.D6, count).ToArray();

    // ---- the rule ----

    [Test]
    public void Slots_PutEmptySlotsAfterTheOwnedDice()
    {
        DiceBagSlot[] slots = DiceBag.Slots(new[] { DieKind.D6, DieKind.D4, DieKind.D6, DieKind.D12, DieKind.D6 }, 7, true);

        Assert.AreEqual(7, slots.Length);
        for (int i = 0; i < 5; i++)
            Assert.AreEqual(DiceBagSlotKind.Owned, slots[i].Kind, "slot " + i);
        Assert.AreEqual(DieKind.D4, slots[1].Die);
        Assert.AreEqual(DieKind.D12, slots[3].Die);
        Assert.AreEqual(DiceBagSlotKind.Empty, slots[5].Kind);
        Assert.AreEqual(DiceBagSlotKind.Empty, slots[6].Kind);
        Assert.IsTrue(slots.All(s => s.CanAct));
    }

    // Review Focus 5: a full bag has nowhere to add, only dice to swap.
    [Test]
    public void Slots_AFullBagHasNoEmptySlot()
    {
        DiceBagSlot[] slots = DiceBag.Slots(Sixes(7), 7, true);
        Assert.AreEqual(7, slots.Length);
        Assert.AreEqual(0, slots.Count(s => s.Kind == DiceBagSlotKind.Empty));
    }

    [Test]
    public void Slots_NothingCanBeClickedBeforeAnOfferIsChosen()
    {
        Assert.IsTrue(DiceBag.Slots(Sixes(5), 7, false).All(s => !s.CanAct));
    }

    [Test]
    public void Slots_NeverExceedTheCapacity()
    {
        Assert.AreEqual(7, DiceBag.Slots(Sixes(9), 7, true).Length);
        Assert.AreEqual(7, DiceBag.Slots(null, 7, true).Count(s => s.Kind == DiceBagSlotKind.Empty));
    }

    // "D10과 교체" but "D4와 교체": the particle follows how the number is read.
    [TestCase(DieKind.D4, "D4와 교체")]
    [TestCase(DieKind.D6, "D6과 교체")]
    [TestCase(DieKind.D8, "D8과 교체")]
    [TestCase(DieKind.D10, "D10과 교체")]
    [TestCase(DieKind.D12, "D12와 교체")]
    public void SwapLabel_UsesTheRightParticle(DieKind kind, string expected)
        => Assert.AreEqual(expected, DiceBag.SwapLabel(kind));

    [Test]
    public void SwapLabel_InEnglish()
    {
        Localization.Language = "en";
        Assert.AreEqual("Swap for D12", DiceBag.SwapLabel(DieKind.D12));
    }

    // ---- the bag ----

    DiceBagView SpawnBag()
        => Object.Instantiate(Resources.Load<GameObject>(WindowPath), _root.transform).GetComponentInChildren<DiceBagView>(true);

    [Test]
    public void Bag_ShowsOneSlotPerEntry_AndReusesThem()
    {
        DiceBagView bag = SpawnBag();
        bag.Show(DiceBag.Slots(Sixes(5), 7, true), DieKind.D10);
        Assert.AreEqual(7, bag.SlotCount);
        Assert.AreEqual("D6", Label(bag.Slot(0), "Slot Label").text);
        Assert.AreEqual("추가", Label(bag.Slot(5), "Slot Label").text);
        Assert.IsTrue(bag.Slot(5).transform.Find("Dashed").gameObject.activeSelf);
        Assert.IsFalse(bag.Slot(0).transform.Find("Dashed").gameObject.activeSelf);
        // A white sprite, so the tint is the colour: Paper at rest.
        Assert.AreEqual("slot", bag.Slot(0).transform.Find("Fill").GetComponent<Image>().sprite.name);
        Assert.AreEqual(CasinoTheme.Paper, bag.Slot(0).transform.Find("Fill").GetComponent<Image>().color);

        bag.Show(DiceBag.Slots(Sixes(7), 7, true), DieKind.D10);
        Assert.AreEqual(7, bag.SlotCount);
        Assert.AreEqual("D6", Label(bag.Slot(6), "Slot Label").text);
    }

    [Test]
    public void Bag_AnEmptySlotAsksToAdd_AnOwnedSlotToSwapThatDie()
    {
        DiceBagView bag = SpawnBag();
        var clicks = new List<int>();
        bag.SlotClicked += clicks.Add;
        bag.Show(DiceBag.Slots(Sixes(5), 7, true), DieKind.D10);

        bag.Slot(5).Button.onClick.Invoke();
        bag.Slot(2).Button.onClick.Invoke();
        CollectionAssert.AreEqual(new[] { -1, 2 }, clicks);
    }

    [Test]
    public void Bag_CannotBeClickedBeforeAnOfferIsChosen()
    {
        DiceBagView bag = SpawnBag();
        int clicks = 0;
        bag.SlotClicked += _ => clicks++;
        bag.Show(DiceBag.Slots(Sixes(5), 7, false), null);

        for (int i = 0; i < bag.SlotCount; i++)
        {
            Assert.IsFalse(bag.Slot(i).Button.interactable, "slot " + i);
            bag.Slot(i).Button.onClick.Invoke();
        }
        Assert.AreEqual(0, clicks);
    }

    [Test]
    public void Bag_HoveringAnOwnedSlotSaysWhatItSwapsFor()
    {
        DiceBagView bag = SpawnBag();
        bag.Show(DiceBag.Slots(Sixes(5), 7, true), DieKind.D10);
        DiceBagSlotView owned = bag.Slot(2), empty = bag.Slot(5);
        Assert.IsFalse(owned.transform.Find("Tab").gameObject.activeSelf);

        owned.SetHovered(true);
        Assert.IsTrue(owned.transform.Find("Tab").gameObject.activeSelf);
        Assert.AreEqual("D10과 교체", Label(owned, "Tab Label").text);
        Assert.AreEqual(CasinoTheme.PaperHover, owned.transform.Find("Fill").GetComponent<Image>().color);

        owned.SetHovered(false);
        Assert.IsFalse(owned.transform.Find("Tab").gameObject.activeSelf);
        Assert.AreEqual(CasinoTheme.Paper, owned.transform.Find("Fill").GetComponent<Image>().color);

        empty.SetHovered(true);
        Assert.IsFalse(empty.transform.Find("Tab").gameObject.activeSelf, "an empty slot already says 추가");
    }

    [Test]
    public void Bag_HoverDoesNothingWhileNothingCanBeTaken()
    {
        DiceBagView bag = SpawnBag();
        bag.Show(DiceBag.Slots(Sixes(5), 7, false), null);
        bag.Slot(2).SetHovered(true);
        Assert.IsFalse(bag.Slot(2).transform.Find("Tab").gameObject.activeSelf);
        Assert.AreEqual(CasinoTheme.Paper, bag.Slot(2).transform.Find("Fill").GetComponent<Image>().color);
    }

    // ---- an offer in its white circle ----

    DiceOfferCircle SpawnOffer()
        => Object.Instantiate(Resources.Load<DiceOfferCircle>(DiceOfferCircle.PrefabPath), _root.transform);

    [Test]
    public void Offer_ShowsTheDieItsRangeAndAChooseButton()
    {
        DiceOfferCircle offer = SpawnOffer();
        offer.Show(DieKind.D10, false, true);

        Assert.AreEqual("D10", Label(offer, "Die Name").text);
        Assert.AreEqual("눈 1–10", Label(offer, "Die Range").text);
        Assert.AreEqual("고르기", Label(offer, "Pick Label").text);
        Assert.IsTrue(offer.transform.Find("Pick").GetComponent<Button>().interactable);
        Assert.IsFalse(offer.transform.Find("Tab").gameObject.activeSelf);
        Assert.IsFalse(offer.transform.Find("Ring").gameObject.activeSelf);
        Assert.AreEqual("circle-white", offer.transform.Find("Circle").GetComponent<Image>().sprite.name);
        Assert.IsFalse(Label(offer, "Unknown").gameObject.activeSelf);
    }

    [Test]
    public void Offer_ChosenShowsTheTabAndOffersToUnpick()
    {
        DiceOfferCircle offer = SpawnOffer();
        offer.Show(DieKind.D10, true, true);

        Assert.IsTrue(offer.transform.Find("Tab").gameObject.activeSelf);
        Assert.AreEqual("선택됨", Label(offer, "Tab Label").text);
        Assert.IsTrue(offer.transform.Find("Ring").gameObject.activeSelf);
        Assert.AreEqual("고르기 취소", Label(offer, "Pick Label").text);
    }

    [Test]
    public void Offer_NotRevealedYetIsAQuestionMarkThatCannotBeChosen()
    {
        DiceOfferCircle offer = SpawnOffer();
        offer.Show(DieKind.D10, true, true);
        offer.ShowEmpty();

        Assert.IsTrue(Label(offer, "Unknown").gameObject.activeSelf, "a large ? inside the circle");
        Assert.AreEqual("?", Label(offer, "Unknown").text);
        Assert.AreEqual(string.Empty, Label(offer, "Die Name").text);
        Assert.AreEqual(string.Empty, Label(offer, "Die Range").text);
        Assert.IsFalse(offer.transform.Find("Pick").GetComponent<Button>().interactable);
        Assert.IsFalse(offer.transform.Find("Tab").gameObject.activeSelf);
        Assert.IsFalse(offer.transform.Find("Ring").gameObject.activeSelf);
    }

    [Test]
    public void Offer_ClickIsPassedOn_UnlessItCannotBeChosen()
    {
        DiceOfferCircle offer = SpawnOffer();
        int clicks = 0;
        offer.Clicked += () => clicks++;

        offer.Show(DieKind.D6, false, false);
        Assert.IsFalse(offer.transform.Find("Pick").GetComponent<Button>().interactable);
        offer.Show(DieKind.D6, false, true);
        offer.transform.Find("Pick").GetComponent<Button>().onClick.Invoke();
        Assert.AreEqual(1, clicks);
    }

    // ---- the window ----

    [Test]
    public void Window_IsAGoldFramedSheetWithItsOwnBackdrop()
    {
        var window = Object.Instantiate(Resources.Load<GameObject>(WindowPath), _root.transform);
        CasinoTheme.Apply(window.transform);
        var rect = (RectTransform)window.transform;

        Assert.AreEqual(new Vector2(1440f, 952f), rect.sizeDelta);
        Assert.AreEqual("frame", window.GetComponent<Image>().sprite.name);
        Assert.AreEqual(Color.white, window.GetComponent<Image>().color);
        var art = window.transform.Find("Sheet Art").GetComponent<Image>();
        Assert.AreEqual("bg-dots", art.sprite.name);
        Assert.AreEqual(Image.Type.Tiled, art.type);
        Assert.AreEqual("felt-tray", window.GetComponentInChildren<DiceBagView>(true).GetComponent<Image>().sprite.name);

        Assert.AreEqual(CasinoTheme.Ink, Label(window.transform, "ShopHeading").color);
        Assert.AreEqual(40f, Label(window.transform, "ShopHeading").fontSize);
        Assert.AreEqual(CasinoTheme.InkSoft, Label(window.transform, "GachaStatus").color);
        Assert.AreEqual("pill-quiet", Find(window.transform, "BackToShop").GetComponent<Image>().sprite.name);
        Assert.AreEqual("pill-quiet", Find(window.transform, "RollGacha").GetComponent<Image>().sprite.name);
        Assert.AreEqual(3, window.GetComponentsInChildren<DiceOfferCircle>(true).Length);
        Assert.IsNull(Find(window.transform, "Shop Credits"), "credits are on the shop plate now");
    }

    [Test]
    public void ShopColours_ArePaperAndInk()
    {
        Assert.AreEqual(CasinoTheme.Paper, ShopPanelView.Surface);
        Assert.AreEqual(CasinoTheme.PaperShade, ShopPanelView.CardSurface);
        Assert.AreEqual(CasinoTheme.PaperHover, ShopPanelView.SelectedSurface);
        Assert.AreEqual(CasinoTheme.GoldDark, ShopPanelView.Brass);
        Assert.AreEqual(CasinoTheme.Ink, ShopPanelView.Letter);
        Assert.AreEqual(CasinoTheme.InkSoft, ShopPanelView.MutedLetter);
        Assert.AreEqual(CasinoTheme.Ink, ShopPanelView.HeadingLetter);
    }

    // The shop plate stays readable above the dimmed table while a window is open.
    [Test]
    public void Hub_DimsTheTableUnderThePlate()
    {
        var hub = Resources.Load<GameObject>("UI/Panel/ShopPanel").transform;
        Transform scrim = hub.Find("Scrim");
        Assert.IsNotNull(scrim);
        Assert.IsFalse(scrim.gameObject.activeSelf);
        Assert.AreEqual(0.66f, scrim.GetComponent<Image>().color.a, 0.005f);
        Assert.IsTrue(scrim.GetComponent<Image>().raycastTarget);
        Assert.Less(scrim.GetSiblingIndex(), hub.Find("ShopPlate").GetSiblingIndex());
        Assert.Greater(scrim.GetSiblingIndex(), hub.Find("Next Duel").GetSiblingIndex());
    }

    [TestCase("ko")]
    [TestCase("en")]
    public void Words_FitTheirPlaces(string language)
    {
        Localization.Language = language;
        var window = Object.Instantiate(Resources.Load<GameObject>(WindowPath), _root.transform);
        CasinoTheme.Apply(window.transform);
        DiceBagView bag = window.GetComponentInChildren<DiceBagView>(true);
        bag.Show(DiceBag.Slots(Sixes(5), 7, true), DieKind.D12);
        bag.Slot(0).SetHovered(true);
        Canvas.ForceUpdateCanvases();

        TMP_Text tab = Label(bag.Slot(0), "Tab Label");
        tab.ForceMeshUpdate();
        Assert.LessOrEqual(tab.preferredWidth, 160f, "swap tab is no wider than its slot");
        foreach (TMP_Text label in new[] { Label(bag.Slot(5), "Slot Label"), Label(bag.Slot(0), "Slot Label") })
        {
            label.ForceMeshUpdate();
            Assert.LessOrEqual(label.textBounds.size.x, label.rectTransform.rect.width + 3f, label.text);
        }
        TMP_Text hint = Label(window.transform, "Bag Hint");
        hint.text = Localization.Get("ui.shop.bag.hint");
        hint.ForceMeshUpdate();
        Assert.LessOrEqual(hint.preferredWidth, 1000f);
    }

    [TestCase("ui.shop.bag.add")]
    [TestCase("ui.shop.bag.swap")]
    [TestCase("ui.shop.bag.swap_vowel")]
    [TestCase("ui.shop.bag.hint")]
    [TestCase("ui.shop.unpick")]
    [TestCase("ui.shop.dice.faces")]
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
