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
    /// Interim 2D dice gacha (stage 2 replaces it with the 3D machine): roll, pick one of three dice,
    /// then add it or replace one of the player's dice. Returns to the shop hub after taking a die.
    /// </summary>
    public class DiceShopPanel : BasePanel
    {
        // Legacy prefab UI (old face editor and reroll upgrade). The face pencil now lives in the pencil shop.
        [SerializeField] GameObject buttonPanel;
        [SerializeField] GameObject dicePanel;

        TMP_Text _status;
        TMP_Text _myDice;
        RectTransform _content;
        bool _built;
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

        void Subscribe()
        {
            Unsubscribe();
            _game = GameManager.Instance;
            if (_game == null)
                return;

            _visit = _game.ShopVisit;
            _game.GachaOffersChanged += Refresh;
            _game.PlayerDiceChanged += Refresh;
            _visit.Changed += Refresh;
        }

        void Unsubscribe()
        {
            if (_game != null)
            {
                _game.GachaOffersChanged -= Refresh;
                _game.PlayerDiceChanged -= Refresh;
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
            CasinoUI.Label("ShopHeading", transform, new Vector2(0.20f, 0.77f), new Vector2(0.80f, 0.89f),
                "주사위 뽑기", 42f, CasinoTheme.Ink, TextAlignmentOptions.Center);
            _status = CasinoUI.Label("GachaStatus", transform, new Vector2(0.10f, 0.70f), new Vector2(0.90f, 0.77f),
                string.Empty, 30f, CasinoTheme.Ink, TextAlignmentOptions.Center);
            _myDice = CasinoUI.Label("MyDice", transform, new Vector2(0.10f, 0.62f), new Vector2(0.90f, 0.69f),
                string.Empty, 28f, CasinoTheme.Ink, TextAlignmentOptions.Center);
            CasinoUI.Button("BackToShop", transform, new Vector2(0.36f, 0.10f), new Vector2(0.64f, 0.21f),
                "돌아가기", OnClose);
        }

        void Refresh()
        {
            if (!_built || _game == null)
                return;

            ResetContent();
            int count = _game.TemplateDieCount;
            _myDice.text = $"내 주사위 {count}/{ShopTuning.MaxPlayerDice}:  {DiceList(_game)}";

            IReadOnlyList<DieKind> offers = _game.GachaOffers;
            if (!_game.CanUseShopAction(ShopAction.Gacha))
            {
                _status.text = _visit != null && _visit.IsUsed(ShopAction.Gacha)
                    ? "이번 방문의 뽑기를 사용했습니다."
                    : "지금은 뽑을 수 없습니다.";
            }
            else if (offers.Count == 0)
            {
                _status.text = "뽑기를 눌러 주사위 3개를 뽑으세요.";
                CasinoUI.Button("RollGacha", _content, new Vector2(0.38f, 0.50f), new Vector2(0.62f, 0.59f),
                    "뽑기", Roll);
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

            for (int i = 0; i < offers.Count; i++)
            {
                int index = i;
                float left = 0.14f + i * 0.25f;
                string label = i == _selectedOffer ? $"[{offers[i]}]" : offers[i].ToString();
                CasinoUI.Button("Offer" + i, _content, new Vector2(left, 0.50f), new Vector2(left + 0.22f, 0.59f),
                    label, () => SelectOffer(index));
            }

            if (_selectedOffer < 0)
            {
                _status.text = "가져갈 주사위를 하나 고르세요.";
                return;
            }

            DieKind kind = offers[_selectedOffer];
            Button add = CasinoUI.Button("AddDie", _content, new Vector2(0.26f, 0.38f), new Vector2(0.48f, 0.47f),
                count >= ShopTuning.MaxPlayerDice ? "추가 (가득 참)" : "추가", () => Take(-1));
            add.interactable = _game.CanAddPlayerDie(kind);
            Button replace = CasinoUI.Button("ReplaceDie", _content, new Vector2(0.52f, 0.38f),
                new Vector2(0.74f, 0.47f), _choosingReplace ? "[교체]" : "교체", ChooseReplace);
            replace.interactable = count > 0;

            if (!_choosingReplace)
            {
                _status.text = $"{kind}: 추가하거나 내 주사위 하나와 교체하세요.";
                return;
            }

            _status.text = $"{kind}: 바꿀 내 주사위를 고르세요.";
            for (int i = 0; i < count; i++)
            {
                int target = i;
                Die die = _game.GetTemplateDie(i);
                float left = 0.08f + i * 0.12f;
                Button button = CasinoUI.Button("ReplaceTarget" + i, _content, new Vector2(left, 0.26f),
                    new Vector2(left + 0.11f, 0.35f), $"{i + 1}: {DieLabel(die)}", () => Take(target));
                button.interactable = _game.CanReplacePlayerDie(i, kind);
            }
        }

        void Roll()
        {
            if (_game != null && _game.TryRollGacha())
                Refresh();
        }

        void SelectOffer(int index)
        {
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
            if (_game == null || _selectedOffer < 0)
                return;

            if (_game.TryTakeGachaDie(_selectedOffer, replaceIndex))
                ShopPanel.ReturnFromSubShop(TypeOfPanel);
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
