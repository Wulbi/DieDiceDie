using System;
using System.Collections.Generic;
using System.Linq;
using DieDiceDie.Dice;
using DieDiceDie.Shop;
using DieDiceDie.UI;
using GameLogic.Enum;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie
{
    /// <summary>
    /// Interim 2D pencil shop (stage 2 replaces it with the 3D sharpener): three pencil tabs, each usable once
    /// per visit — number (slot → 1..max face), special (slot → offered category), face (die → face → 1..faces).
    /// Returns to the shop hub after a successful write.
    /// </summary>
    public class PencilShopPanel : BasePanel
    {
        static readonly (ShopAction Action, string Label)[] Tabs =
        {
            (ShopAction.NumberPencil, "숫자 연필"),
            (ShopAction.SpecialPencil, "족보 연필"),
            (ShopAction.FacePencil, "면 연필"),
        };

        // Grid regions below the tabs, as anchor fractions of the panel.
        const float RegionBottom = 0.18f;
        const float RegionTop = 0.58f;

        TMP_Text _status;
        RectTransform _content;
        bool _built;
        ShopAction _tab;
        int _selectedSlot = -1;
        int _selectedDie = -1;
        int _selectedFace = -1;
        GameManager _game;
        ShopVisitState _visit;

        public override UIPanelType TypeOfPanel => UIPanelType.PENCIL_SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
            Build();
            Subscribe();
            ClearSelection();
            _tab = FirstOpenTab();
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
            _game.YachtPointTypesChanged += Refresh;
            _game.PlayerDiceChanged += Refresh;
            _visit.Changed += Refresh;
        }

        void Unsubscribe()
        {
            if (_game != null)
            {
                _game.YachtPointTypesChanged -= Refresh;
                _game.PlayerDiceChanged -= Refresh;
            }

            if (_visit != null)
                _visit.Changed -= Refresh;
            _game = null;
            _visit = null;
        }

        void Build()
        {
            if (_built)
                return;

            _built = true;
            CasinoUI.Label("ShopHeading", transform, new Vector2(0.20f, 0.85f), new Vector2(0.80f, 0.95f),
                "연필 상점", 40f, CasinoTheme.Ink, TextAlignmentOptions.Center);
            _status = CasinoUI.Label("PencilStatus", transform, new Vector2(0.08f, 0.65f), new Vector2(0.92f, 0.72f),
                string.Empty, 30f, CasinoTheme.Ink, TextAlignmentOptions.Center);
            CasinoUI.Button("BackToShop", transform, new Vector2(0.36f, 0.04f), new Vector2(0.64f, 0.15f),
                "돌아가기", OnClose);
        }

        void ClearSelection()
        {
            _selectedSlot = -1;
            _selectedDie = -1;
            _selectedFace = -1;
        }

        bool IsUsed(ShopAction action) => _visit != null && _visit.IsUsed(action);

        ShopAction FirstOpenTab()
        {
            foreach ((ShopAction action, string _) in Tabs)
            {
                if (!IsUsed(action))
                    return action;
            }

            return Tabs[0].Action;
        }

        void Refresh()
        {
            if (!_built || _game == null)
                return;

            ResetContent();
            BuildTabs();

            if (IsUsed(_tab))
            {
                _status.text = IsUsed(ShopAction.NumberPencil) && IsUsed(ShopAction.SpecialPencil)
                    && IsUsed(ShopAction.FacePencil)
                    ? "이번 방문의 연필을 모두 사용했습니다."
                    : "이 연필은 이번 방문에 사용했습니다.";
            }
            else if (!_game.CanUseShopAction(_tab))
            {
                _status.text = "지금은 연필을 쓸 수 없습니다.";
            }
            else
            {
                switch (_tab)
                {
                    case ShopAction.NumberPencil: BuildNumberTab(); break;
                    case ShopAction.SpecialPencil: BuildSpecialTab(); break;
                    case ShopAction.FacePencil: BuildFaceTab(); break;
                }
            }

            CasinoTheme.Apply(transform);
        }

        void BuildTabs()
        {
            for (int i = 0; i < Tabs.Length; i++)
            {
                ShopAction action = Tabs[i].Action;
                float left = 0.12f + i * 0.26f;
                string label = Tabs[i].Label;
                if (IsUsed(action))
                    label += " (사용함)";
                else if (action == _tab)
                    label = $"[{label}]";
                Button tab = CasinoUI.Button("Tab_" + action, _content, new Vector2(left, 0.74f),
                    new Vector2(left + 0.24f, 0.83f), label, () => SelectTab(action));
                tab.interactable = !IsUsed(action);
            }
        }

        void BuildNumberTab()
        {
            BuildSlotColumn(new Vector2(0.06f, 0.44f));
            if (_selectedSlot < 0)
            {
                _status.text = "숫자 칸으로 바꿀 칸을 고르세요.";
                return;
            }

            var numbers = new List<int>();
            for (int n = 1; n <= _game.MaxPlayerFace; n++)
            {
                if (!_game.YachtPointTypes.Contains(YachtScoreRules.NumberCategory(n)))
                    numbers.Add(n);
            }

            if (numbers.Count == 0)
            {
                _status.text = $"1..{_game.MaxPlayerFace}의 숫자 칸이 이미 모두 있습니다.";
                return;
            }

            _status.text = $"{_selectedSlot + 1}번 칸: 쓸 숫자를 고르세요 (1..{_game.MaxPlayerFace}).";
            Header("NumberHeader", 0.52f, 0.94f, "숫자");
            Grid("Number", 0.52f, 0.94f, numbers.Count, 4, 5,
                i => YachtScoreRules.GetDisplayName(YachtScoreRules.NumberCategory(numbers[i])),
                i => true,
                i => WriteNumber(numbers[i]));
        }

        void BuildSpecialTab()
        {
            BuildSlotColumn(new Vector2(0.06f, 0.44f));
            if (_selectedSlot < 0)
            {
                _status.text = "족보로 바꿀 칸을 고르세요.";
                return;
            }

            IReadOnlyList<YachtPointEnum> offers = _game.PencilOffers;
            YachtPointEnum current = _game.YachtPointTypes[_selectedSlot];
            _status.text = $"{_selectedSlot + 1}번 칸: 새 족보를 고르세요.";
            Header("OfferHeader", 0.52f, 0.94f, "새 족보");
            Grid("Offer", 0.52f, 0.94f, offers.Count, 1, 8,
                i => YachtScoreRules.GetDisplayName(offers[i]),
                i => offers[i] != current,
                i => WriteSpecial(offers[i]));
        }

        void BuildFaceTab()
        {
            int dieCount = _game.TemplateDieCount;
            Header("DieHeader", 0.04f, 0.22f, "주사위");
            Grid("Die", 0.04f, 0.22f, dieCount, 1, ShopTuning.MaxPlayerDice,
                i => i == _selectedDie ? $"[{i + 1}: {DiceShopPanel.DieLabel(_game.GetTemplateDie(i))}]"
                    : $"{i + 1}: {DiceShopPanel.DieLabel(_game.GetTemplateDie(i))}",
                i => true,
                i => SelectDie(i));

            Die die = _game.GetTemplateDie(_selectedDie);
            if (die == null)
            {
                _status.text = "면을 고칠 주사위를 고르세요.";
                return;
            }

            Header("FaceHeader", 0.26f, 0.58f, "면");
            Grid("Face", 0.26f, 0.58f, die.FaceCount, 4, 5,
                i => i == _selectedFace ? $"[{i + 1}면: {die.GetFaceValue(i)}]" : $"{i + 1}면: {die.GetFaceValue(i)}",
                i => true,
                i => SelectFace(i));

            if (_selectedFace < 0 || _selectedFace >= die.FaceCount)
            {
                _status.text = $"{_selectedDie + 1}번 주사위(D{die.FaceCount}): 고칠 면을 고르세요.";
                return;
            }

            int current = die.GetFaceValue(_selectedFace);
            _status.text = $"{_selectedDie + 1}번 주사위 {_selectedFace + 1}면: 새 값을 고르세요 (1..{die.FaceCount}).";
            Header("ValueHeader", 0.62f, 0.96f, "값");
            Grid("Value", 0.62f, 0.96f, die.FaceCount, 4, 5,
                i => (i + 1).ToString(),
                i => i + 1 != current,
                i => WriteFace(i + 1));
        }

        void BuildSlotColumn(Vector2 xRange)
        {
            IReadOnlyList<YachtPointEnum> types = _game.YachtPointTypes;
            Header("SlotHeader", xRange.x, xRange.y, "칸");
            Grid("Slot", xRange.x, xRange.y, types.Count, types.Count > 8 ? 2 : 1, 8,
                i => i == _selectedSlot
                    ? $"[{i + 1}. {YachtScoreRules.GetDisplayName(types[i])}]"
                    : $"{i + 1}. {YachtScoreRules.GetDisplayName(types[i])}",
                i => true,
                i => SelectSlot(i));
        }

        void Header(string name, float xMin, float xMax, string text)
        {
            CasinoUI.Label(name, _content, new Vector2(xMin, RegionTop + 0.005f), new Vector2(xMax, RegionTop + 0.06f),
                text, 26f, CasinoTheme.Ink, TextAlignmentOptions.Center);
        }

        // Buttons fill the region left to right, top to bottom; rows never get taller than 1/minRows of it.
        void Grid(string prefix, float xMin, float xMax, int count, int columns, int minRows,
            Func<int, string> label, Func<int, bool> interactable, Action<int> onClick)
        {
            int rows = Mathf.Max(minRows, (count + columns - 1) / columns);
            float width = (xMax - xMin) / columns;
            float height = (RegionTop - RegionBottom) / rows;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                int column = i % columns;
                int row = i / columns;
                float left = xMin + column * width;
                float top = RegionTop - row * height;
                Button button = CasinoUI.Button(prefix + i, _content, new Vector2(left, top - height),
                    new Vector2(left + width, top), label(i), () => onClick(index));
                var rect = (RectTransform)button.transform;
                rect.offsetMin = new Vector2(4f, 3f);
                rect.offsetMax = new Vector2(-4f, -3f);
                button.interactable = interactable(i);
            }
        }

        void SelectTab(ShopAction action)
        {
            if (IsUsed(action))
                return;

            _tab = action;
            ClearSelection();
            Refresh();
        }

        void SelectSlot(int slot)
        {
            _selectedSlot = slot;
            Refresh();
        }

        void SelectDie(int die)
        {
            _selectedDie = die;
            _selectedFace = -1;
            Refresh();
        }

        void SelectFace(int face)
        {
            _selectedFace = face;
            Refresh();
        }

        void WriteNumber(int number)
        {
            if (_game != null && _selectedSlot >= 0 && _game.TryWriteNumberCategory(_selectedSlot, number))
                ShopPanel.ReturnFromSubShop(TypeOfPanel);
        }

        void WriteSpecial(YachtPointEnum category)
        {
            if (_game != null && _selectedSlot >= 0 && _game.TryReplaceYachtPointType(_selectedSlot, category))
                ShopPanel.ReturnFromSubShop(TypeOfPanel);
        }

        void WriteFace(int value)
        {
            if (_game != null && _selectedDie >= 0 && _selectedFace >= 0
                && _game.TrySetTemplateDieFaceValue(_selectedDie, _selectedFace, value))
                ShopPanel.ReturnFromSubShop(TypeOfPanel);
        }

        // Rebuilt on every refresh; the old one is renamed so lookups by name never hit it before it is destroyed.
        void ResetContent()
        {
            if (_content != null)
            {
                _content.name = "PencilContent (old)";
                _content.gameObject.SetActive(false);
                Destroy(_content.gameObject);
            }

            _content = CasinoUI.Rect("PencilContent", transform, Vector2.zero, Vector2.one);
        }
    }
}
