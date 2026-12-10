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
    /// Sticker printer window: three illustrated offers, the next print's price and credits; no odds or pity display.
    /// Every print is a paid use (the first of a visit too) whose price climbs within the visit; printing again after a
    /// pick is allowed (spec 5.4.2).
    /// </summary>
    public class StickerShopPanel : BasePanel
    {
        const int SlotCount = 3;

        // The whole view is in the prefab: three sticker cards, the picked line, reprint, credits and back.
        [SerializeField] GameObject[] _slots = new GameObject[SlotCount];
        [SerializeField] RawImage[] _slotArt = new RawImage[SlotCount];
        [SerializeField] AspectRatioFitter[] _slotAspect = new AspectRatioFitter[SlotCount];
        [SerializeField] TMP_Text[] _slotName = new TMP_Text[SlotCount];
        [SerializeField] TMP_Text[] _slotText = new TMP_Text[SlotCount];
        [SerializeField] Button[] _pickButtons = new Button[SlotCount];
        [SerializeField] Button _reprintButton;
        [SerializeField] TMP_Text _reprintLabel;
        [SerializeField] TMP_Text _creditsLabel;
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
                _slotText[i].text = description;
                _pickButtons[i].interactable = !picked;
                bool chosen = picked && ReferenceEquals(strip, _pickedStrip) && i == _pickedIndex;
                _slotArt[i].color = picked && !chosen ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
                _pickButtons[i].GetComponentInChildren<TMP_Text>(true).text = ShopPanelView.Text(chosen ? "selected" : "choose");
            }

            // Printing is always a paid use: the first print of a visit, another strip, or a new one after a pick.
            _reprintButton.gameObject.SetActive(game != null);
            if (game != null)
            {
                string price = ShopPanelView.Price(game.NextStickerReprintCost);
                _reprintLabel.text = ShopPanelView.Text(hasStrip ? "sticker.reprint" : "sticker.print", price);
                _reprintButton.interactable = game.CanReprintStickers;
            }

            _creditsLabel.text = Localization.Get("ui.shop.credits", game != null ? game.Growth.Credits : 0);

            if (!picked)
                _pickedLabel.text = ShopPanelView.Text(hasStrip ? "sticker.hint" : "sticker.empty");
            else if (ReferenceEquals(strip, _pickedStrip))
                _pickedLabel.text = PickedDetail(_pickedId, game.StickerTuning, game.ShopPricing);
            else
                _pickedLabel.text = ShopPanelView.Text("sticker.picked");
            CasinoTheme.Apply(transform);
        }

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
