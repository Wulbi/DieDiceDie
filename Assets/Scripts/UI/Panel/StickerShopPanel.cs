using System.Collections.Generic;
using DieDiceDie.Growth;
using DieDiceDie.Shop;
using DieDiceDie.Stickers;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie
{
    /// <summary>
    /// Sticker printer window: three illustrated offers, reprint cost and credits; no odds or pity display.
    /// </summary>
    public class StickerShopPanel : BasePanel
    {
        const int SlotCount = 3;

        readonly GameObject[] _slots = new GameObject[SlotCount];
        readonly RawImage[] _slotArt = new RawImage[SlotCount];
        readonly AspectRatioFitter[] _slotAspect = new AspectRatioFitter[SlotCount];
        readonly TMP_Text[] _slotName = new TMP_Text[SlotCount];
        readonly TMP_Text[] _slotText = new TMP_Text[SlotCount];
        readonly Button[] _pickButtons = new Button[SlotCount];
        Button _reprintButton;
        TMP_Text _reprintLabel;
        TMP_Text _creditsLabel;
        TMP_Text _pickedLabel;
        bool viewBuilt;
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
            if (!viewBuilt)
                BuildView();
            Subscribe();
            if (_game != null)
            {
                _working = true;
                try { _game.TryOpenStickerPrinter(); }
                finally { _working = false; }
            }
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
            _growth.Changed += Refresh;
            Localization.Changed += Refresh;
        }

        void Unsubscribe()
        {
            Localization.Changed -= Refresh;
            if (_game != null)
                _game.StickerPrinterChanged -= Refresh;
            if (_growth != null)
                _growth.Changed -= Refresh;
            _game = null;
            _growth = null;
        }

        void BuildView()
        {
            viewBuilt = true;
            var panel = (RectTransform)transform;
            ShopPanelView.Configure(panel);
            ShopPanelView.Heading(panel, "ui.shop.panel.sticker.title");

            for (int i = 0; i < SlotCount; i++)
            {
                int index = i;
                float left = 0.065f + i * 0.295f;
                var slot = ShopPanelView.Card("StickerSlot" + i, panel,
                    new Vector2(left, 0.25f), new Vector2(left + 0.28f, 0.825f));
                _slots[i] = slot.gameObject;

                var artFrame = DieDiceDie.UI.CasinoUI.Rect("StickerArtFrame", slot,
                    new Vector2(0.12f, 0.44f), new Vector2(0.88f, 0.94f));
                var artRect = DieDiceDie.UI.CasinoUI.Rect("StickerArt", artFrame, Vector2.zero, Vector2.one);
                var art = artRect.gameObject.AddComponent<RawImage>();
                art.raycastTarget = false;
                _slotArt[i] = art;
                var aspect = artRect.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                _slotAspect[i] = aspect;

                // Name on one line (shrinks to fit), the effect below it.
                _slotName[i] = DieDiceDie.UI.CasinoUI.Label("StickerName" + i, slot,
                    new Vector2(0.06f, 0.345f), new Vector2(0.94f, 0.43f), string.Empty, 26f,
                    DieDiceDie.UI.CasinoTheme.Ink, TextAlignmentOptions.Center);
                _slotName[i].fontStyle = FontStyles.Bold;
                _slotName[i].textWrappingMode = TextWrappingModes.NoWrap;
                _slotText[i] = DieDiceDie.UI.CasinoUI.Label("StickerText" + i, slot,
                    new Vector2(0.06f, 0.23f), new Vector2(0.94f, 0.34f), string.Empty, 22f,
                    DieDiceDie.UI.CasinoTheme.Ink, TextAlignmentOptions.Center);
                _pickButtons[i] = DieDiceDie.UI.CasinoUI.Button("PickSticker" + i, slot,
                    new Vector2(0.12f, 0.055f), new Vector2(0.88f, 0.195f),
                    ShopPanelView.Text("choose"), () => Pick(index));
            }

            _pickedLabel = DieDiceDie.UI.CasinoUI.Label("StickerPicked", panel, new Vector2(0.05f, 0.145f),
                new Vector2(0.95f, 0.215f), string.Empty, 28f,
                DieDiceDie.UI.CasinoTheme.Ink, TextAlignmentOptions.Center);

            _reprintButton = DieDiceDie.UI.CasinoUI.Button("ReprintStickers", panel, new Vector2(0.06f, 0.045f),
                new Vector2(0.39f, 0.13f), string.Empty, Reprint);
            _reprintLabel = _reprintButton.GetComponentInChildren<TMP_Text>(true);
            _creditsLabel = ShopPanelView.Credits(panel, new Vector2(0.43f, 0.045f), new Vector2(0.70f, 0.13f));
            ShopPanelView.Back(panel, OnClose);
        }

        void Refresh()
        {
            if (!viewBuilt || _working)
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
                SlotTexts(id, game.StickerTuning, out string name, out string description);
                _slotName[i].text = name;
                _slotText[i].text = description;
                _pickButtons[i].interactable = !picked;
                bool chosen = picked && ReferenceEquals(strip, _pickedStrip) && i == _pickedIndex;
                _slotArt[i].color = picked && !chosen ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
                _pickButtons[i].GetComponentInChildren<TMP_Text>(true).text = ShopPanelView.Text(chosen ? "selected" : "choose");
            }

            _reprintButton.gameObject.SetActive(hasStrip);
            if (hasStrip)
            {
                int cost = game.NextStickerReprintCost;
                _reprintLabel.text = ShopPanelView.Text("sticker.reprint", StickerPrinterView.ReprintLabel(cost));
                _reprintButton.interactable = !picked && game.CanReprintStickers;
            }

            _creditsLabel.text = Localization.Get("ui.shop.credits", game != null ? game.Growth.Credits : 0);

            if (!picked)
                _pickedLabel.text = ShopPanelView.Text(hasStrip ? "sticker.hint" : "sticker.empty");
            else if (ReferenceEquals(strip, _pickedStrip))
                _pickedLabel.text = PickedDetail(_pickedId, game.StickerTuning);
            else
                _pickedLabel.text = ShopPanelView.Text("sticker.picked");
            CasinoTheme.Apply(transform);
        }

        /// <summary>What a card shows: the sticker's name and, below it, its effect.</summary>
        internal static void SlotTexts(StickerId id, StickerTuning tuning, out string name, out string description)
        {
            name = StickerText.Name(id);
            description = StickerText.Describe(id, tuning);
        }

        /// <summary>The line under the cards once a sticker is picked: its name and effect.</summary>
        internal static string PickedDetail(StickerId id, StickerTuning tuning)
        {
            return ShopPanelView.Text("sticker.picked_detail", StickerText.Name(id), StickerText.Describe(id, tuning));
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
