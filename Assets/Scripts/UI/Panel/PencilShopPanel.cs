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
    /// Pencil shop, laid out as a spiral notebook: three pencils down the left — number (slot → 1..max face), special
    /// (pay to draw three hands, then slot → offered hand), face (die → face → 1..faces) — and the chosen pencil's
    /// numbered steps on the right, with a memo slip summing up what will be written. Every write (and every special
    /// draw) is a paid use whose price climbs within the visit; the pencils show the next price. A successful write
    /// stays in this window.
    /// </summary>
    public class PencilShopPanel : BasePanel
    {
        static readonly (ShopAction Action, string Kind)[] Tabs =
        {
            (ShopAction.NumberPencil, "number"),
            (ShopAction.SpecialPencil, "special"),
            (ShopAction.FacePencil, "face"),
        };

        // The step column, in canvas units: a 44px numbered circle, then the choices 60px in.
        const float StepsWidth = 832f, ChoicesLeft = 60f, HeaderHeight = 44f, StepGap = 18f;
        const float ChoicesWidth = StepsWidth - ChoicesLeft;

        // The frame, the three pencils and the memo are in the prefab; the steps are rebuilt from the scorecard and dice.
        [SerializeField] TMP_Text _status;
        [SerializeField] Button _back;
        [SerializeField] PencilCardView[] _cards;
        [SerializeField] RectTransform _steps;
        [SerializeField] TMP_Text _memoText;
        [SerializeField] TMP_Text _memoCost;
        [SerializeField] Button _draw;
        [SerializeField] TMP_Text _drawLabel;
        [SerializeField] StepHeaderView _stepPrefab;
        [SerializeField] FaceTileView _tilePrefab;
        [SerializeField] DiceBagSlotView _dieSlotPrefab;
        RectTransform _content;
        RectTransform _dieRow;
        readonly List<DiceBagSlotView> _dieSlots = new();
        float _y;
        bool _working;
        bool _lastUiPaused;
        ShopAction _tab;
        int _selectedSlot = -1;
        int _selectedDie = -1;
        int _selectedFace = -1;
        string _memo;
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

        void Awake()
        {
            _back.onClick.AddListener(OnClose);
            _draw.onClick.AddListener(DrawSpecial);
            for (int i = 0; i < _cards.Length && i < Tabs.Length; i++)
            {
                ShopAction action = Tabs[i].Action;
                _cards[i].Clicked += () => SelectTab(action);
            }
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
            ShowPencils();
            _status.text = Localization.Get("ui.shop.pencil.rule");
            _memo = string.Empty;
            _draw.gameObject.SetActive(false);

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

            ShowMemo(_memo);
            _memoCost.text = MemoCost(_tab, _game.PencilOffers.Count, PriceOf(_tab));
            CasinoTheme.Apply(transform);
        }

        void ShowPencils()
        {
            for (int i = 0; i < _cards.Length && i < Tabs.Length; i++)
            {
                (ShopAction action, string kind) = Tabs[i];
                // A pencil can be used again at a higher price; it only fades when the next use cannot be paid for,
                // and keeps showing that price.
                _cards[i].Show(Localization.Get("ui.shop.pencil.title." + kind), Localization.Get("ui.shop.pencil.use." + kind),
                    PriceOf(action), PencilSteps.KindColors[i], action == _tab, IsUsed(action));
            }
        }

        void ShowMemo(string text)
        {
            if (_memoText != null)
                _memoText.text = text;
        }

        /// <summary>What the write on the memo costs: the pencil's price, except that a hand from an already drawn
        /// strip is written for free (its price is for the next draw).</summary>
        internal static string MemoCost(ShopAction tab, int offersWaiting, string price)
            => tab == ShopAction.SpecialPencil && offersWaiting > 0 ? Localization.Get("ui.shop.reprint_free") : price;

        /// <summary>
        /// The die step's slots, kept across redraws (each holds a live 3D preview): one per die, numbered, the
        /// chosen one lit, in a row <paramref name="y"/> below the top of the step column.
        /// </summary>
        internal DiceBagSlotView[] ShowDieSlots(IReadOnlyList<DieKind> kinds, int selected, float y)
        {
            const float slotWidth = 100f, slotHeight = 112f, slotGap = 12f;
            if (_dieRow == null)
                _dieRow = CasinoUI.Rect("Die Slots", _steps, Vector2.zero, Vector2.one);
            _dieRow.gameObject.SetActive(true);

            while (_dieSlots.Count < kinds.Count)
            {
                int die = _dieSlots.Count;
                DiceBagSlotView slot = Instantiate(_dieSlotPrefab, _dieRow);
                slot.Clicked += () => SelectDie(die);
                _dieSlots.Add(slot);
            }

            var shown = new DiceBagSlotView[kinds.Count];
            for (int i = 0; i < _dieSlots.Count; i++)
            {
                DiceBagSlotView slot = _dieSlots[i];
                slot.gameObject.SetActive(i < kinds.Count);
                if (i >= kinds.Count)
                    continue;

                Place((RectTransform)slot.transform, ChoicesLeft + i * (slotWidth + slotGap), y, slotWidth, slotHeight);
                slot.Show(new DiceBagSlot(DiceBagSlotKind.Owned, kinds[i], true), null, $"{i + 1} · {DiceShopPanel.DieLabel(kinds[i])}");
                slot.SetSelected(i == selected);
                shown[i] = slot;
            }
            return shown;
        }

        void BuildNumberTab()
        {
            IReadOnlyList<YachtPointEnum> types = _game.YachtPointTypes;
            bool hasSlot = _selectedSlot >= 0 && _selectedSlot < types.Count;
            StepState[] states = PencilSteps.States(2, hasSlot ? 1 : 0);
            BuildSlotStep(states[0], types, hasSlot);
            if (!hasSlot)
            {
                _memo = Localization.Get("ui.shop.pencil.hint.slot");
                Step(2, states[1], "ui.shop.pencil.step.new_number", null);
                return;
            }

            var numbers = new List<int>();
            for (int n = 1; n <= _game.MaxPlayerFace; n++)
            {
                if (PencilRules.CanWriteNumber(types, _selectedSlot, n, _game.MaxPlayerFace))
                    numbers.Add(n);
            }

            string slotName = YachtScoreRules.GetDisplayName(types[_selectedSlot]);
            _memo = Localization.Get("ui.shop.pencil.memo.slot", _selectedSlot + 1, slotName, "?");
            if (numbers.Count == 0)
            {
                _status.text = ShopPanelView.Text("pencil.no_numbers");
                Step(2, states[1], "ui.shop.pencil.step.new_number", null);
                return;
            }

            Step(2, states[1], "ui.shop.pencil.step.new_number", Localization.Get("ui.shop.pencil.step.write_now"));
            int slot = _selectedSlot;
            NewNumberTiles(numbers, n => Localization.Get("ui.shop.pencil.memo.slot", slot + 1, slotName,
                YachtScoreRules.GetDisplayName(YachtScoreRules.NumberCategory(n))), WriteNumber);
        }

        void BuildSpecialTab()
        {
            IReadOnlyList<YachtPointEnum> offers = _game.PencilOffers;
            string price = PriceOf(ShopAction.SpecialPencil);
            // A paid draw shows three hands; writing one of them costs nothing more. Another draw passes them over.
            _draw.gameObject.SetActive(true);
            _draw.interactable = _game.CanPayShop(ShopMachineKind.SpecialPencil);
            _drawLabel.text = ShopPanelView.Text(offers.Count == 0 ? "pencil.special_draw" : "reroll", price);
            if (offers.Count == 0)
            {
                _memo = ShopPanelView.Text("pencil.special_draw_hint");
                Step(1, StepState.Todo, "ui.shop.pencil.step.slot", null);
                Step(2, StepState.Todo, "ui.shop.pencil.step.new_hand", null);
                return;
            }

            IReadOnlyList<YachtPointEnum> types = _game.YachtPointTypes;
            bool hasSlot = _selectedSlot >= 0 && _selectedSlot < types.Count;
            StepState[] states = PencilSteps.States(2, hasSlot ? 1 : 0);
            BuildSlotStep(states[0], types, hasSlot);
            YachtPointEnum current = hasSlot ? types[_selectedSlot] : YachtPointEnum.NONE;
            string slotName = hasSlot ? YachtScoreRules.GetDisplayName(current) : string.Empty;
            _memo = hasSlot ? Localization.Get("ui.shop.pencil.memo.slot", _selectedSlot + 1, slotName, "?")
                : Localization.Get("ui.shop.pencil.hint.slot");

            // The paid strip stays visible; its hands become writable once a slot is chosen.
            Step(2, states[1], "ui.shop.pencil.step.new_hand",
                hasSlot ? Localization.Get("ui.shop.pencil.step.write_now") : null);
            const float rowWidth = 380f, rowHeight = 56f, gap = 12f;
            int slot = _selectedSlot;
            for (int i = 0; i < offers.Count; i++)
            {
                YachtPointEnum offer = offers[i];
                string name = YachtScoreRules.GetDisplayName(offer);
                FaceTileView row = Tile(ChoicesLeft + (i % 2) * (rowWidth + gap), _y + (i / 2) * (rowHeight + 8f), rowWidth, rowHeight);
                row.ShowRow(CasinoArt.ScoreIcon(offer), name, false, hasSlot && offer != current);
                row.Clicked += () => WriteSpecial(offer);
                row.Hovered += on => ShowMemo(on ? Localization.Get("ui.shop.pencil.memo.slot", slot + 1, slotName, name) : _memo);
            }
            _y += PencilSteps.Rows(offers.Count, 2) * (rowHeight + 8f) + StepGap;
        }

        void BuildFaceTab()
        {
            // Built from the dice data: one slot per die, faces as the data holds them.
            IReadOnlyPlayerDice dice = _game.PlayerDice;
            bool hasDie = _selectedDie >= 0 && _selectedDie < dice.Count;
            int faceCount = hasDie ? dice.FaceCount(_selectedDie) : 0;
            bool hasFace = hasDie && _selectedFace >= 0 && _selectedFace < faceCount;
            StepState[] states = PencilSteps.States(3, hasFace ? 2 : hasDie ? 1 : 0);

            string dieName = hasDie ? DiceShopPanel.DieLabel(dice.KindOf(_selectedDie)) : string.Empty;
            Step(1, states[0], "ui.shop.pencil.step.die", hasDie ? $"{_selectedDie + 1} · {dieName}" : null);
            const float slotHeight = 112f;
            var kinds = new DieKind[dice.Count];
            for (int i = 0; i < kinds.Length; i++)
                kinds[i] = dice.KindOf(i);
            ShowDieSlots(kinds, _selectedDie, _y);
            _y += slotHeight + StepGap;

            if (!hasDie)
            {
                _memo = Localization.Get("ui.shop.pencil.hint.face");
                Step(2, states[1], "ui.shop.pencil.step.face", null);
                Step(3, states[2], "ui.shop.pencil.step.new_number", null);
                return;
            }

            int current = hasFace ? dice.GetFace(_selectedDie, _selectedFace) : 0;
            Step(2, states[1], "ui.shop.pencil.step.face",
                hasFace ? ShopPanelView.Text("pencil.face_cell", _selectedFace + 1, current) : null);
            float size = PencilSteps.TileSize(faceCount), gap = PencilSteps.TileGap(size);
            int perRow = PencilSteps.PerRow(ChoicesWidth, size, gap);
            const float captionHeight = 22f;
            for (int i = 0; i < faceCount; i++)
            {
                int face = i;
                FaceTileView tile = Tile(ChoicesLeft + (i % perRow) * (size + gap),
                    _y + captionHeight + (i / perRow) * (size + captionHeight + 6f), size, size);
                tile.ShowFace(Localization.Get("ui.shop.pencil.face_n", i + 1),
                    dice.GetFace(_selectedDie, i).ToString(), i == _selectedFace);
                tile.Clicked += () => SelectFace(face);
            }
            _y += PencilSteps.Rows(faceCount, perRow) * (size + captionHeight + 6f) + StepGap;

            if (!hasFace)
            {
                _memo = Localization.Get("ui.shop.pencil.memo.die", _selectedDie + 1, dieName);
                Step(3, states[2], "ui.shop.pencil.step.new_number", null);
                return;
            }

            int dieNumber = _selectedDie + 1, faceNumber = _selectedFace + 1;
            _memo = Localization.Get("ui.shop.pencil.memo.face", dieNumber, dieName, faceNumber, current, "?");
            Step(3, states[2], "ui.shop.pencil.step.new_number", Localization.Get("ui.shop.pencil.step.write_now"));
            var numbers = new List<int>();
            for (int n = 1; n <= faceCount; n++)
            {
                if (n != current)
                    numbers.Add(n);
            }
            NewNumberTiles(numbers, n => Localization.Get("ui.shop.pencil.memo.face", dieNumber, dieName, faceNumber, current, n),
                WriteFace);
        }

        /// <summary>Step 1 of the two scorecard pencils: the scorecard's slots, picture and name, in two columns.</summary>
        void BuildSlotStep(StepState state, IReadOnlyList<YachtPointEnum> types, bool hasSlot)
        {
            Step(1, state, "ui.shop.pencil.step.slot",
                hasSlot ? $"{_selectedSlot + 1} · {YachtScoreRules.GetDisplayName(types[_selectedSlot])}" : null);
            const float rowHeight = 56f, rowGap = 8f, columnGap = 12f;
            int columns = types.Count > 6 ? 2 : 1;
            int perColumn = PencilSteps.Rows(types.Count, columns);
            float rowWidth = (ChoicesWidth - (columns - 1) * columnGap) / columns;
            for (int i = 0; i < types.Count; i++)
            {
                int slot = i;
                FaceTileView row = Tile(ChoicesLeft + (i / perColumn) * (rowWidth + columnGap),
                    _y + (i % perColumn) * (rowHeight + rowGap), rowWidth, rowHeight);
                row.ShowRow(CasinoArt.ScoreIcon(types[i]), $"{i + 1}. {YachtScoreRules.GetDisplayName(types[i])}",
                    i == _selectedSlot, true);
                row.Clicked += () => SelectSlot(slot);
            }
            _y += perColumn * (rowHeight + rowGap) + StepGap - rowGap;
        }

        /// <summary>The last step: the numbers that can be written. Pointing at one shows the result on the memo; a click writes it.</summary>
        void NewNumberTiles(IReadOnlyList<int> numbers, Func<int, string> memoFor, Action<int> write)
        {
            float size = PencilSteps.TileSize(numbers.Count), gap = PencilSteps.TileGap(size);
            int perRow = PencilSteps.PerRow(ChoicesWidth, size, gap);
            for (int i = 0; i < numbers.Count; i++)
            {
                int number = numbers[i];
                FaceTileView tile = Tile(ChoicesLeft + (i % perRow) * (size + gap), _y + (i / perRow) * (size + gap), size, size);
                tile.ShowNew(number.ToString(), true);
                tile.Clicked += () => write(number);
                tile.Hovered += on => ShowMemo(on ? memoFor(number) : _memo);
            }
            _y += PencilSteps.Rows(numbers.Count, perRow) * (size + gap) + StepGap;
        }

        void Step(int number, StepState state, string titleKey, string summary)
        {
            StepHeaderView header = Instantiate(_stepPrefab, _content);
            Place((RectTransform)header.transform, 0f, _y, StepsWidth, HeaderHeight);
            header.Show(number, state, Localization.Get(titleKey), summary);
            _y += HeaderHeight + 6f;
        }

        FaceTileView Tile(float x, float y, float width, float height)
        {
            FaceTileView tile = Instantiate(_tilePrefab, _content);
            Place((RectTransform)tile.transform, x, y, width, height);
            return tile;
        }

        // From the top-left corner of the step column, y downward.
        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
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

        // Rebuilt on every refresh; the old one is renamed so lookups by name never hit it before it is destroyed.
        void ResetContent()
        {
            if (_content != null)
            {
                _content.name = "PencilContent (old)";
                _content.gameObject.SetActive(false);
                Destroy(_content.gameObject);
            }

            _content = CasinoUI.Rect("PencilContent", _steps, Vector2.zero, Vector2.one);
            _y = 0f;
            // Only the face pencil shows the die row; BuildFaceTab turns it back on.
            if (_dieRow != null)
                _dieRow.gameObject.SetActive(false);
        }
    }
}
