using System;
using System.Collections.Generic;
using System.Linq;
using DieDiceDie.Dice;
using DieDiceDie.Shop;
using DieDiceDie.Shop.Offers;
using DieDiceDie.UI;
using GameLogic.Enum;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie
{
    /// <summary>
    /// Pencil workshop: three pencil tabs — number (slot → 1..max face), special (pay to draw three categories, then
    /// slot → offered category), face (die → face → 1..faces). Every write (and every special draw) is a paid use whose
    /// price climbs within the visit; the tabs show the next price. A successful write stays in this window.
    /// </summary>
    public class PencilShopPanel : BasePanel
    {
        static readonly (ShopAction Action, string Label)[] Tabs =
        {
            (ShopAction.NumberPencil, "ui.shop.pencil.title.number"),
            (ShopAction.SpecialPencil, "ui.shop.pencil.title.special"),
            (ShopAction.FacePencil, "ui.shop.pencil.title.face"),
        };
        static readonly Color[] TabColors =
        {
            new(0.30f, 0.39f, 0.46f), new(0.48f, 0.22f, 0.24f), new(0.29f, 0.38f, 0.29f)
        };

        // Grid regions below the tabs, as anchor fractions of the panel.
        const float RegionBottom = 0.235f;
        const float RegionTop = 0.62f;

        // The fixed frame is in the prefab; tabs, cards and grids are rebuilt from the scorecard and dice.
        [SerializeField] TMP_Text _status;
        [SerializeField] TMP_Text _credits;
        [SerializeField] Button _back;
        RectTransform _content;
        bool _working;
        bool _lastUiPaused;
        ShopAction _tab;
        int _selectedSlot = -1;
        int _selectedDie = -1;
        int _selectedFace = -1;
        GameManager _game;

        public override UIPanelType TypeOfPanel => UIPanelType.PENCIL_SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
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

        void Awake() => _back.onClick.AddListener(OnClose);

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

            _game.YachtPointTypesChanged += Refresh;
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
                _game.YachtPointTypesChanged -= Refresh;
                _game.PlayerDiceChanged -= Refresh;
                _game.Growth.Changed -= Refresh;
                _game.ShopChanged -= Refresh;
            }

            _game = null;
        }

        void ClearSelection()
        {
            _selectedSlot = -1;
            _selectedDie = -1;
            _selectedFace = -1;
        }

        /// <summary>Nothing to do with this pencil now: no special strip waiting and the next use is unaffordable.</summary>
        bool IsUsed(ShopAction action) => _game != null && _game.IsShopActionSpent(action);

        string PriceOf(ShopAction action) =>
            _game != null ? ShopPanelView.Price(_game.ShopPrice(GameManager.MachineOf(action))) : string.Empty;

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
            if (_game == null || _working)
                return;

            _lastUiPaused = _game.IsUiPaused;
            ResetContent();
            _credits.text = Localization.Get("ui.shop.credits", _game.Growth.Credits);
            BuildTabs();

            if (IsUsed(_tab) && _game.Phase == GameManager.ProgressPhase.Shop)
            {
                _status.text = ShopPanelView.Text("cant_afford", PriceOf(_tab));
            }
            else if (!_game.CanUseShopAction(_tab))
            {
                _status.text = ShopPanelView.Text("unavailable");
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
                string label = Localization.Get(Tabs[i].Label);
                if (action == _tab)
                    label = $"[{label}]";
                label += " · " + PriceOf(action);
                Button tab = CasinoUI.Button("Tab_" + action, _content, new Vector2(left, 0.73f),
                    new Vector2(left + 0.24f, 0.825f), label, () => SelectTab(action));
                ShopPanelView.Accent("Pencil Color", tab.transform, new Vector2(0.08f, 0.07f),
                    new Vector2(0.92f, 0.12f), TabColors[i]);
            }
        }

        void BuildNumberTab()
        {
            BuildTargetCards();
            BuildSlotColumn(new Vector2(0.06f, 0.44f));
            if (_selectedSlot < 0)
            {
                _status.text = ShopPanelView.Text("pencil.pick_number_slot");
                return;
            }

            var numbers = new List<int>();
            for (int n = 1; n <= _game.MaxPlayerFace; n++)
            {
                if (PencilRules.CanWriteNumber(_game.YachtPointTypes, _selectedSlot, n, _game.MaxPlayerFace))
                    numbers.Add(n);
            }

            if (numbers.Count == 0)
            {
                _status.text = ShopPanelView.Text("pencil.no_numbers");
                return;
            }

            _status.text = ShopPanelView.Text("pencil.write_number", _selectedSlot + 1, _game.MaxPlayerFace);
            Header("NumberHeader", 0.52f, 0.94f, ShopPanelView.Text("step.number"));
            Grid("Number", 0.52f, 0.94f, numbers.Count, 4, 5,
                i => YachtScoreRules.GetDisplayName(YachtScoreRules.NumberCategory(numbers[i])),
                i => true,
                i => WriteNumber(numbers[i]));
        }

        void BuildSpecialTab()
        {
            IReadOnlyList<YachtPointEnum> offers = _game.PencilOffers;
            string price = PriceOf(ShopAction.SpecialPencil);
            bool canPay = _game.CanPayShop(ShopMachineKind.SpecialPencil);
            if (offers.Count == 0)
            {
                // A paid draw shows three categories; writing one of them costs nothing more.
                _status.text = ShopPanelView.Text("pencil.special_draw_hint");
                Button draw = CasinoUI.Button("DrawSpecial", _content, new Vector2(0.34f, 0.40f),
                    new Vector2(0.66f, 0.51f), ShopPanelView.Text("pencil.special_draw", price), DrawSpecial);
                draw.interactable = canPay;
                return;
            }

            BuildTargetCards();
            Button again = CasinoUI.Button("RedrawSpecial", _content, new Vector2(0.47f, 0.045f),
                new Vector2(0.73f, 0.13f), ShopPanelView.Text("reroll", price), DrawSpecial);
            again.interactable = canPay;
            BuildSlotColumn(new Vector2(0.06f, 0.44f));
            // The paid strip stays visible; its categories become writable once a slot is chosen.
            bool hasSlot = _selectedSlot >= 0 && _selectedSlot < _game.YachtPointTypes.Count;
            YachtPointEnum current = hasSlot ? _game.YachtPointTypes[_selectedSlot] : YachtPointEnum.NONE;
            _status.text = hasSlot
                ? ShopPanelView.Text("pencil.write_special", _selectedSlot + 1)
                : ShopPanelView.Text("pencil.pick_special_slot");
            Header("OfferHeader", 0.52f, 0.94f, ShopPanelView.Text("step.special"));
            Grid("Offer", 0.52f, 0.94f, offers.Count, 1, 6,
                i => YachtScoreRules.GetDisplayName(offers[i]),
                i => hasSlot && offers[i] != current,
                i => WriteSpecial(offers[i]));
        }

        void BuildFaceTab()
        {
            ShopPanelView.Card("Die Target Card", _content, new Vector2(0.03f, 0.225f), new Vector2(0.23f, 0.69f));
            ShopPanelView.Card("Face Target Card", _content, new Vector2(0.25f, 0.225f), new Vector2(0.59f, 0.69f));
            ShopPanelView.Card("Face Value Card", _content, new Vector2(0.61f, 0.225f), new Vector2(0.97f, 0.69f));
            // Built from the dice data: one entry per die, faces as the data holds them.
            IReadOnlyPlayerDice dice = _game.PlayerDice;
            IReadOnlyList<string> dieLabels = FaceTabDieLabels(dice, _selectedDie);
            Header("DieHeader", 0.04f, 0.22f, ShopPanelView.Text("step.die"));
            Grid("Die", 0.04f, 0.22f, dieLabels.Count, 1, ShopTuning.MaxPlayerDice,
                i => dieLabels[i],
                i => true,
                i => SelectDie(i));

            if (_selectedDie < 0 || _selectedDie >= dice.Count)
            {
                _status.text = ShopPanelView.Text("pencil.pick_die");
                return;
            }

            int die = _selectedDie;
            int faceCount = dice.FaceCount(die);
            Header("FaceHeader", 0.26f, 0.58f, ShopPanelView.Text("step.face"));
            Grid("Face", 0.26f, 0.58f, faceCount, 4, 5,
                i => i == _selectedFace ? "[" + ShopPanelView.Text("pencil.face_cell", i + 1, dice.GetFace(die, i)) + "]"
                    : ShopPanelView.Text("pencil.face_cell", i + 1, dice.GetFace(die, i)),
                i => true,
                i => SelectFace(i));

            if (_selectedFace < 0 || _selectedFace >= faceCount)
            {
                _status.text = ShopPanelView.Text("pencil.pick_face", _selectedDie + 1, faceCount);
                return;
            }

            int current = dice.GetFace(die, _selectedFace);
            _status.text = ShopPanelView.Text("pencil.write_face", _selectedDie + 1, _selectedFace + 1, faceCount);
            Header("ValueHeader", 0.62f, 0.96f, ShopPanelView.Text("step.value"));
            Grid("Value", 0.62f, 0.96f, faceCount, 4, 5,
                i => (i + 1).ToString(),
                i => i + 1 != current,
                i => WriteFace(i + 1));
        }

        /// <summary>The face tab's die list: one "n: Dk" entry per die, the selected one in brackets.</summary>
        internal static IReadOnlyList<string> FaceTabDieLabels(IReadOnlyPlayerDice dice, int selected)
        {
            var labels = new List<string>(dice.Count);
            for (int i = 0; i < dice.Count; i++)
            {
                string label = $"{i + 1}: {DiceShopPanel.DieLabel(dice.KindOf(i))}";
                labels.Add(i == selected ? $"[{label}]" : label);
            }

            return labels;
        }

        void BuildSlotColumn(Vector2 xRange)
        {
            IReadOnlyList<YachtPointEnum> types = _game.YachtPointTypes;
            Header("SlotHeader", xRange.x, xRange.y, ShopPanelView.Text("step.slot"));
            Grid("Slot", xRange.x, xRange.y, types.Count, types.Count > 8 ? 2 : 1, 6,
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
            if (_game != null && _selectedSlot >= 0)
                ApplyWrite(() => _game.TryWriteNumberCategory(_selectedSlot, number));
        }

        void WriteSpecial(YachtPointEnum category)
        {
            if (_game != null && _selectedSlot >= 0)
                ApplyWrite(() => _game.TryReplaceYachtPointType(_selectedSlot, category));
        }

        void DrawSpecial()
        {
            if (_game == null || _working) return;
            _working = true;
            try { _game.TryDrawPencilOffers(); }
            finally { _working = false; }
            _selectedSlot = -1;
            Refresh();
        }

        void WriteFace(int value)
        {
            if (_game != null && _selectedDie >= 0 && _selectedFace >= 0)
                ApplyWrite(() => _game.TrySetTemplateDieFaceValue(_selectedDie, _selectedFace, value));
        }

        void ApplyWrite(Func<bool> write)
        {
            if (_working) return;
            bool written;
            _working = true;
            try { written = write(); }
            finally { _working = false; }
            if (written)
                ClearSelection();
            Refresh();
        }

        void BuildTargetCards()
        {
            ShopPanelView.Card("Scorecard Target Card", _content, new Vector2(0.05f, 0.225f), new Vector2(0.45f, 0.69f));
            ShopPanelView.Card("Pencil Choice Card", _content, new Vector2(0.51f, 0.225f), new Vector2(0.95f, 0.69f));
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
