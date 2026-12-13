using System.Collections.Generic;
using DieDiceDie.Growth;
using DieDiceDie.Shop;
using DieDiceDie.Shop.Offers;
using DieDiceDie.Stickers;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie
{
    /// <summary>
    /// Sticker printer window, dressed as a label printer: three kiss-cut label cards come out of the printer's mouth,
    /// the stickers already owned sit on a strip below, and the next print's price is on the reprint button; no odds
    /// or pity display. Choosing a card sticks its sticker at once.
    /// Every print is a paid use (the first of a visit too) whose price climbs within the visit; printing again after a
    /// pick is allowed (spec 5.4.2).
    /// </summary>
    public class StickerShopPanel : BasePanel
    {
        const int SlotCount = 3;

        const string CrimsonTag = "#73050D";
        static readonly System.Text.RegularExpressions.Regex Amounts =
            new System.Text.RegularExpressions.Regex(@"[×+\u2212]\s?\d+(?:\.\d+)?%?|\d+(?:\.\d+)?%");

        // The whole view is in the prefab: three sticker cards, the hint line, the owned strip, reprint and back.
        [SerializeField] GameObject[] _slots = new GameObject[SlotCount];
        [SerializeField] Image[] _slotCard = new Image[SlotCount];
        [SerializeField] CanvasGroup[] _slotGroup = new CanvasGroup[SlotCount];
        [SerializeField] GameObject[] _slotTab = new GameObject[SlotCount];
        [SerializeField] TMP_Text[] _pickLabels = new TMP_Text[SlotCount];
        [SerializeField] StickerStripView _owned;
        [SerializeField] GameObject _nextSticker;
        [SerializeField] RawImage[] _slotArt = new RawImage[SlotCount];
        [SerializeField] AspectRatioFitter[] _slotAspect = new AspectRatioFitter[SlotCount];
        [SerializeField] TMP_Text[] _slotName = new TMP_Text[SlotCount];
        [SerializeField] TMP_Text[] _slotText = new TMP_Text[SlotCount];
        [SerializeField] Button[] _pickButtons = new Button[SlotCount];
        [SerializeField] Button _reprintButton;
        [SerializeField] TMP_Text _reprintLabel;
        [SerializeField] TMP_Text _pickedLabel;
        [SerializeField] Button _backButton;
        bool _working;
        bool _lastUiPaused;

        GameManager _game;
        RunGrowthState _growth;
        // The strip this panel picked from, and what it picked; GameManager does not expose the picked index.
        IReadOnlyList<StickerId> _pickedStrip;
        StickerId _pickedId;
        int _pickedIndex = -1;

        public override UIPanelType TypeOfPanel => UIPanelType.STICKER_SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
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

            _growth = _game.Growth;
            _game.StickerPrinterChanged += Refresh;
            _game.ShopChanged += Refresh;
            _growth.Changed += Refresh;
            Localization.Changed += Refresh;
        }

        void Unsubscribe()
        {
            Localization.Changed -= Refresh;
            if (_game != null)
            {
                _game.StickerPrinterChanged -= Refresh;
                _game.ShopChanged -= Refresh;
            }
            if (_growth != null)
                _growth.Changed -= Refresh;
            _game = null;
            _growth = null;
        }

        void Awake()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                int index = i;
                _pickButtons[i].onClick.AddListener(() => Pick(index));
            }
            _reprintButton.onClick.AddListener(Reprint);
            _backButton.onClick.AddListener(OnClose);
        }

        void Refresh()
        {
            if (_working)
                return;

            var game = GameManager.Instance;
            _lastUiPaused = game != null && game.IsUiPaused;
            IReadOnlyList<StickerId> strip = game != null ? game.StickerStrip : null;
            // Outside a shop visit the strip is empty: the panel stays empty and inert.
            bool hasStrip = strip != null && strip.Count > 0;
            bool picked = hasStrip && game.StickerPicked;
            if (!picked)
            {
                _pickedStrip = null;
                _pickedIndex = -1;
            }

            for (int i = 0; i < SlotCount; i++)
            {
                bool shown = hasStrip && i < strip.Count;
                _slots[i].SetActive(shown);
                if (!shown)
                    continue;

                StickerId id = strip[i];
                Texture2D texture = StickerArt.TextureFor(id);
                Rect uv = StickerArt.Uv(id);
                _slotArt[i].texture = texture;
                _slotArt[i].uvRect = uv;
                bool hasArt = texture != null && uv.width > 0f && uv.height > 0f;
                _slotArt[i].enabled = hasArt;
                _slotAspect[i].aspectRatio = hasArt ? uv.width * texture.width / (uv.height * texture.height) : 1f;
                SlotTexts(id, game.StickerTuning, out string name, out string description, game.ShopPricing);
                _slotName[i].text = name;
                _slotText[i].text = Emphasize(description);
                _pickButtons[i].interactable = !picked;
                bool chosen = picked && ReferenceEquals(strip, _pickedStrip) && i == _pickedIndex;
                PaintSlot(i, picked, chosen);
                _pickLabels[i].text = ApplyLabel(id);
            }

            // What is already stuck on the scorecard, and a place for the one this visit adds.
            _owned.Show(game != null && game.Stickers != null ? game.Stickers.Applied : null);
            _nextSticker.SetActive(hasStrip && !picked);

            // Printing is always a paid use: the first print of a visit, another strip, or a new one after a pick.
            _reprintButton.gameObject.SetActive(game != null);
            if (game != null)
            {
                string price = ShopPanelView.Price(game.NextStickerReprintCost);
                _reprintLabel.text = ShopPanelView.Text(hasStrip ? "sticker.reprint" : "sticker.print", price);
                _reprintButton.interactable = game.CanReprintStickers;
            }

            if (!picked)
                _pickedLabel.text = ShopPanelView.Text(hasStrip ? "sticker.hint" : "sticker.empty");
            else if (ReferenceEquals(strip, _pickedStrip))
                _pickedLabel.text = PickedDetail(_pickedId, game.StickerTuning, game.ShopPricing);
            else
                _pickedLabel.text = ShopPanelView.Text("sticker.picked");
            CasinoTheme.Apply(transform);
        }

        /// <summary>A card after the visit's pick: the chosen label turns yellow with a solid edge and a "선택됨" tab
        /// and loses its button (the sticker is already on); the others fade.</summary>
        internal void PaintSlot(int index, bool picked, bool chosen)
        {
            _slotCard[index].sprite = CasinoTheme.Sprite(chosen ? "sticker-card-selected" : "sticker-card");
            _slotTab[index].SetActive(chosen);
            _slotGroup[index].alpha = picked && !chosen ? 0.55f : 1f;
            _pickButtons[index].gameObject.SetActive(!chosen);
        }

        /// <summary>The button that sticks a sticker: "금지된 열쇠 붙이기", or just "붙이기" when none is named.</summary>
        internal static string ApplyLabel(StickerId? picked)
            => picked.HasValue ? Localization.Get("ui.shop.apply_named", StickerText.Name(picked.Value)) : Localization.Get("ui.shop.stick");

        /// <summary>An effect line with its amounts ("×1.5", "+5", "−10%") in bold crimson.</summary>
        internal static string Emphasize(string description)
            => string.IsNullOrEmpty(description) ? string.Empty
                : Amounts.Replace(description, match => $"<b><color={CrimsonTag}>{match.Value}</color></b>");

        /// <summary>What a card shows: the sticker's name and, below it, its effect (with the live shop pricing).</summary>
        internal static void SlotTexts(StickerId id, StickerTuning tuning, out string name, out string description,
            ShopPricing pricing = null)
        {
            name = StickerText.Name(id);
            description = StickerText.Describe(id, tuning, pricing);
        }

        /// <summary>The line under the cards once a sticker is picked: its name and effect.</summary>
        internal static string PickedDetail(StickerId id, StickerTuning tuning, ShopPricing pricing = null)
        {
            return ShopPanelView.Text("sticker.picked_detail", StickerText.Name(id),
                StickerText.Describe(id, tuning, pricing));
        }

        void Pick(int index)
        {
            var game = GameManager.Instance;
            if (game == null || game.StickerPicked || _working)
                return;

            IReadOnlyList<StickerId> strip = game.StickerStrip;
            if (index < 0 || index >= strip.Count)
                return;

            // Remember the pick first: TryPickSticker raises StickerPrinterChanged, which refreshes this panel.
            _pickedStrip = strip;
            _pickedId = strip[index];
            _pickedIndex = index;
            bool chosen;
            _working = true;
            try { chosen = game.TryPickSticker(index); }
            finally { _working = false; }
            if (!chosen)
            {
                _pickedStrip = null;
                _pickedIndex = -1;
            }
            Refresh();
        }

        void Reprint()
        {
            var game = GameManager.Instance;
            if (game == null || _working) return;
            _working = true;
            try { game.TryReprintStickers(); }
            finally { _working = false; }
            Refresh();
        }
    }
}
