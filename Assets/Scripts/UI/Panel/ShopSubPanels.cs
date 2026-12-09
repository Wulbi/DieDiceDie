using System.Collections.Generic;
using DieDiceDie.Dice;
using DieDiceDie.Shop;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie
{
    /// <summary>
    /// Dice gacha window: reveal three offers, then add one or choose a die to replace.
    /// </summary>
    public class DiceShopPanel : BasePanel
    {
        // Legacy prefab UI (old face editor and reroll upgrade). The face pencil now lives in the pencil shop.
        [SerializeField] GameObject buttonPanel;
        [SerializeField] GameObject dicePanel;

        TMP_Text _status;
        TMP_Text _myDice;
        TMP_Text _credits;
        RectTransform _content;
        bool _built;
        bool _working;
        bool _lastUiPaused;
        int _selectedOffer = -1;
        bool _choosingReplace;
        GameManager _game;
        ShopVisitState _visit;

        public override UIPanelType TypeOfPanel => UIPanelType.DICE_SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
            HideLegacyUi();
            Build();
            _selectedOffer = -1;
            _choosingReplace = false;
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

            _visit = _game.ShopVisit;
            _game.GachaOffersChanged += Refresh;
            _game.PlayerDiceChanged += Refresh;
            _game.Growth.Changed += Refresh;
            _visit.Changed += Refresh;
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
            }

            if (_visit != null)
                _visit.Changed -= Refresh;
            _game = null;
            _visit = null;
        }

        void HideLegacyUi()
        {
            if (buttonPanel != null)
                buttonPanel.SetActive(false);
            if (dicePanel != null)
                dicePanel.SetActive(false);
        }

        void Build()
        {
            if (_built)
                return;

            _built = true;
            ShopPanelView.Configure(transform);
            ShopPanelView.Heading(transform, "ui.shop.panel.dice.title");
            _status = CasinoUI.Label("GachaStatus", transform, new Vector2(0.06f, 0.145f), new Vector2(0.94f, 0.215f),
                string.Empty, 29f, CasinoTheme.Ink, TextAlignmentOptions.Center);
            _myDice = CasinoUI.Label("MyDice", transform, new Vector2(0.06f, 0.79f), new Vector2(0.94f, 0.85f),
                string.Empty, 28f, CasinoTheme.Ink, TextAlignmentOptions.Center);
            _credits = ShopPanelView.Credits(transform, new Vector2(0.06f, 0.045f), new Vector2(0.45f, 0.13f));
            ShopPanelView.Back(transform, OnClose);
        }

        void Refresh()
        {
            if (!_built || _game == null || _working)
                return;

            _lastUiPaused = _game.IsUiPaused;
            ResetContent();
            int count = _game.TemplateDieCount;
            _myDice.text = ShopPanelView.Text("dice.owned", count, ShopTuning.MaxPlayerDice, DiceList(_game));
            _credits.text = Localization.Get("ui.shop.credits", _game.Growth.Credits);

            IReadOnlyList<DieKind> offers = _game.GachaOffers;
            if (!_game.CanUseShopAction(ShopAction.Gacha))
            {
                _status.text = _visit != null && _visit.IsUsed(ShopAction.Gacha)
                    ? ShopPanelView.Text("dice.used")
                    : ShopPanelView.Text("unavailable");
            }
            else if (offers.Count == 0)
            {
                _status.text = ShopPanelView.Text("dice.roll_hint");
                BuildOfferCards(offers, false);
                CasinoUI.Button("RollGacha", _content, new Vector2(0.34f, 0.29f), new Vector2(0.66f, 0.40f),
                    ShopPanelView.Text("dice.roll"), Roll);
            }
            else
            {
                BuildOffers(offers, count);
            }

            CasinoTheme.Apply(transform);
        }

        void BuildOffers(IReadOnlyList<DieKind> offers, int count)
        {
            if (_selectedOffer >= offers.Count)
                _selectedOffer = -1;

            BuildOfferCards(offers, true);

            if (_selectedOffer < 0)
            {
                _status.text = ShopPanelView.Text("dice.pick_hint");
                return;
            }

            DieKind kind = offers[_selectedOffer];
            Button add = CasinoUI.Button("AddDie", _content, new Vector2(0.22f, 0.325f), new Vector2(0.48f, 0.415f),
                Localization.Get(count >= ShopTuning.MaxPlayerDice ? "ui.shop.add_full" : "ui.shop.add"), () => Take(-1));
            add.interactable = _game.CanAddPlayerDie(kind);
            Button replace = CasinoUI.Button("ReplaceDie", _content, new Vector2(0.52f, 0.325f),
                new Vector2(0.78f, 0.415f), Localization.Get("ui.shop.replace"), ChooseReplace);
            replace.interactable = count > 0;

            if (!_choosingReplace)
            {
                _status.text = ShopPanelView.Text("dice.take_hint", kind);
                return;
            }

            _status.text = Localization.Get("ui.shop.gacha.pick_replace", kind);
            for (int i = 0; i < count; i++)
            {
                int target = i;
                Die die = _game.GetTemplateDie(i);
                float width = 0.88f / ShopTuning.MaxPlayerDice;
                float left = 0.06f + i * width;
                Button button = CasinoUI.Button("ReplaceTarget" + i, _content, new Vector2(left, 0.225f),
                    new Vector2(left + width - 0.008f, 0.305f),
                    ShopPanelView.Text("die_slot", i + 1, DieLabel(die)), () => Take(target));
                button.interactable = _game.CanReplacePlayerDie(i, kind);
            }
        }

        void Roll()
        {
            if (_game == null || _working) return;
            _working = true;
            try { _game.TryRollGacha(); }
            finally { _working = false; }
            Refresh();
        }

        void SelectOffer(int index)
        {
            if (_game == null || index < 0 || index >= _game.GachaOffers.Count) return;
            _selectedOffer = index;
            _choosingReplace = false;
            Refresh();
        }

        void ChooseReplace()
        {
            _choosingReplace = true;
            Refresh();
        }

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

        void BuildOfferCards(IReadOnlyList<DieKind> offers, bool available)
        {
            for (int i = 0; i < ShopTuning.GachaOfferCount; i++)
            {
                int index = i;
                float left = 0.065f + i * 0.295f;
                var card = ShopPanelView.Card("Dice Offer Card " + i, _content,
                    new Vector2(left, 0.435f), new Vector2(left + 0.28f, 0.79f), i == _selectedOffer);
                CasinoUI.Label("Offer Number", card, new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.97f),
                    ShopPanelView.Text("offer", i + 1), 24f, CasinoTheme.Ink, TextAlignmentOptions.Center);
                bool shown = i < offers.Count;
                if (shown)
                {
                    var preview = CasinoUI.Rect("Die Preview", card,
                        new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.85f));
                    ShopDiePreview.Attach(preview, offers[i]);
                }
                CasinoUI.Label("Die Kind", card, new Vector2(0.08f, shown ? 0.185f : 0.31f),
                    new Vector2(0.92f, shown ? 0.30f : 0.78f),
                    shown ? offers[i].ToString() : "?", shown ? 32f : 62f,
                    CasinoTheme.Ink, TextAlignmentOptions.Center);
                var pick = CasinoUI.Button("Offer" + i, card, new Vector2(0.10f, 0.035f), new Vector2(0.90f, 0.18f),
                    ShopPanelView.Text(i == _selectedOffer ? "selected" : "choose"), () => SelectOffer(index));
                pick.interactable = available && shown;
            }
        }

        // Rebuilt on every refresh; the old one is renamed so lookups by name never hit it before it is destroyed.
        void ResetContent()
        {
            if (_content != null)
            {
                _content.name = "GachaContent (old)";
                _content.gameObject.SetActive(false);
                Destroy(_content.gameObject);
            }

            _content = CasinoUI.Rect("GachaContent", transform, Vector2.zero, Vector2.one);
        }

        internal static string DieLabel(Die die) => die != null ? "D" + die.FaceCount : "-";

        internal static string DiceList(GameManager game)
        {
            var labels = new List<string>(game.TemplateDieCount);
            for (int i = 0; i < game.TemplateDieCount; i++)
                labels.Add(DieLabel(game.GetTemplateDie(i)));
            return string.Join(" ", labels);
        }
    }
}
