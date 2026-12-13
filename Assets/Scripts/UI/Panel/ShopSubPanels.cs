using System.Collections.Generic;
using DieDiceDie.Dice;
using DieDiceDie.Shop;
using DieDiceDie.Shop.Offers;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie
{
    /// <summary>
    /// Dice gacha window: pay to reveal three offers, choose one, then click an empty slot of the dice row to add it
    /// or one of the owned dice to swap that die for it. Every roll is a paid use whose price climbs within the
    /// visit; rolling again while offers wait passes them over (spec 5.4.2).
    /// </summary>
    public class DiceShopPanel : BasePanel
    {
        // Everything is laid out in the prefab; a refresh only fills it in.
        [SerializeField] TMP_Text _status;
        [SerializeField] TMP_Text _myDice;
        [SerializeField] Button _back;
        [SerializeField] Button _roll;
        [SerializeField] TMP_Text _rollLabel;
        [SerializeField] DiceOfferCircle[] _offers;
        [SerializeField] DiceBagView _bag;
        bool _working;
        bool _lastUiPaused;
        int _selectedOffer = -1;
        GameManager _game;

        public override UIPanelType TypeOfPanel => UIPanelType.DICE_SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
            _selectedOffer = -1;
            Subscribe();
            Refresh();
        }

        public override void OnExit()
        {
            Unsubscribe();
            gameObject.SetActive(false);
        }

        public override void OnClose()
        {
            ShopPanel.ReturnFromSubShop(TypeOfPanel);
        }

        void Awake()
        {
            _back.onClick.AddListener(OnClose);
            _roll.onClick.AddListener(Roll);
            for (int i = 0; i < _offers.Length; i++)
            {
                int index = i;
                _offers[i].Clicked += () => ToggleOffer(index);
            }
            _bag.SlotClicked += Take;
        }

        void OnDisable()
        {
            Unsubscribe();
        }

        void Update()
        {
            if (_game != null && _lastUiPaused != _game.IsUiPaused)
                Refresh();
        }

        void Subscribe()
        {
            Unsubscribe();
            _game = GameManager.Instance;
            if (_game == null)
                return;

            _game.GachaOffersChanged += Refresh;
            _game.PlayerDiceChanged += Refresh;
            _game.Growth.Changed += Refresh;
            _game.ShopChanged += Refresh;
            Localization.Changed += Refresh;
        }

        void Unsubscribe()
        {
            Localization.Changed -= Refresh;
            if (_game != null)
            {
                _game.GachaOffersChanged -= Refresh;
                _game.PlayerDiceChanged -= Refresh;
                _game.Growth.Changed -= Refresh;
                _game.ShopChanged -= Refresh;
            }

            _game = null;
        }

        void Refresh()
        {
            if (_game == null || _working)
                return;

            _lastUiPaused = _game.IsUiPaused;
            int count = _game.TemplateDieCount;
            IReadOnlyList<DieKind> offers = _game.GachaOffers;
            if (_selectedOffer >= offers.Count)
                _selectedOffer = -1;

            bool usable = _game.CanUseShopAction(ShopAction.Gacha);
            string price = ShopPanelView.Price(_game.ShopPrice(ShopMachineKind.Gacha));
            if (!usable)
            {
                _selectedOffer = -1;
                _status.text = _game.Phase == GameManager.ProgressPhase.Shop && !_game.IsUiPaused
                    && _game.IsShopActionSpent(ShopAction.Gacha)
                    ? ShopPanelView.Text("cant_afford", price)
                    : ShopPanelView.Text("unavailable");
            }
            else if (offers.Count == 0)
                _status.text = ShopPanelView.Text(_game.ShopUses(ShopMachineKind.Gacha) > 0 ? "dice.used" : "dice.roll_hint");
            else if (_selectedOffer < 0)
                _status.text = ShopPanelView.Text("dice.pick_hint");
            else if (count >= ShopTuning.MaxPlayerDice)
                _status.text = Localization.Get("ui.shop.gacha.pick_replace", offers[_selectedOffer]);
            else
                _status.text = ShopPanelView.Text("dice.take_hint", offers[_selectedOffer]);

            for (int i = 0; i < _offers.Length; i++)
            {
                if (i < offers.Count)
                    _offers[i].Show(offers[i], i == _selectedOffer, usable);
                else
                    _offers[i].ShowEmpty();
            }

            // Another paid roll passes the waiting offers over.
            _rollLabel.text = ShopPanelView.Text(offers.Count == 0 ? "dice.roll" : "reroll", price);
            _roll.interactable = usable && _game.CanPayShop(ShopMachineKind.Gacha);

            _myDice.text = ShopPanelView.Text("dice.owned", count, ShopTuning.MaxPlayerDice);
            RefreshBag(count, offers);
            CasinoTheme.Apply(transform);
        }

        void RefreshBag(int count, IReadOnlyList<DieKind> offers)
        {
            IReadOnlyPlayerDice dice = _game.PlayerDice;
            var owned = new List<DieKind>(count);
            for (int i = 0; i < count; i++)
                owned.Add(dice.KindOf(i));

            bool chosen = _selectedOffer >= 0;
            DiceBagSlot[] slots = DiceBag.Slots(owned, ShopTuning.MaxPlayerDice, chosen);
            if (chosen)
            {
                // The game has the last word on each slot (a die that may not be swapped out, a kind that may not be added).
                DieKind kind = offers[_selectedOffer];
                for (int i = 0; i < slots.Length; i++)
                    slots[i] = slots[i].WithCanAct(slots[i].Kind == DiceBagSlotKind.Empty
                        ? _game.CanAddPlayerDie(kind) : _game.CanReplacePlayerDie(i, kind));
            }
            _bag.Show(slots, chosen ? offers[_selectedOffer] : (DieKind?)null);
        }

        void Roll()
        {
            if (_game == null || _working) return;
            _working = true;
            try { _game.TryRollGacha(); }
            finally { _working = false; }
            // A new strip starts with nothing chosen: never carry an offer over from the old one.
            _selectedOffer = -1;
            Refresh();
        }

        /// <summary>Chooses the offer, or puts it back when it is the chosen one ("고르기 취소").</summary>
        void ToggleOffer(int index)
        {
            if (_game == null || index < 0 || index >= _game.GachaOffers.Count) return;
            _selectedOffer = _selectedOffer == index ? -1 : index;
            Refresh();
        }

        /// <summary>Takes the chosen offer: −1 adds it as a new die, an index swaps it for that owned die.</summary>
        void Take(int replaceIndex)
        {
            if (_game == null || _selectedOffer < 0 || _working)
                return;

            bool taken;
            _working = true;
            try { taken = _game.TryTakeGachaDie(_selectedOffer, replaceIndex); }
            finally { _working = false; }
            if (taken) OnClose();
            else Refresh();
        }

        internal static string DieLabel(DieKind kind) => "D" + (int)kind;
    }
}
