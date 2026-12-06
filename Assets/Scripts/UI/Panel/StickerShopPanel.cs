using System.Collections.Generic;
using DieDiceDie.Growth;
using DieDiceDie.Stickers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie
{
    /// <summary>
    /// Interim 2D sticker printer: shows the strip, reprint cost and credits. Shows no odds, strategy or pity.
    /// </summary>
    public class StickerShopPanel : BasePanel
    {
        const int SlotCount = 3;
        const int LuckyStar = 0;
        const int Rainbow = 1;
        const int FourLeafClover = 2;
        const int LittleDevil = 3;

        // Quarters of the sticker atlas. The lower motifs have their clean dividing gap slightly left of center.
        static readonly Rect[] ArtUv =
        {
            new Rect(0f, 0.5f, 0.5f, 0.5f),
            new Rect(0.5f, 0.5f, 0.5f, 0.5f),
            new Rect(0f, 0f, 0.475f, 0.5f),
            new Rect(0.475f, 0f, 0.525f, 0.5f),
        };

        readonly GameObject[] _slots = new GameObject[SlotCount];
        readonly RawImage[] _slotArt = new RawImage[SlotCount];
        readonly AspectRatioFitter[] _slotAspect = new AspectRatioFitter[SlotCount];
        readonly TMP_Text[] _slotText = new TMP_Text[SlotCount];
        readonly Button[] _pickButtons = new Button[SlotCount];
        Button _reprintButton;
        TMP_Text _reprintLabel;
        TMP_Text _creditsLabel;
        TMP_Text _pickedLabel;
        bool viewBuilt;

        GameManager _game;
        RunGrowthState _growth;
        // The strip this panel picked from, and what it picked; GameManager does not expose the picked index.
        IReadOnlyList<StickerId> _pickedStrip;
        StickerId _pickedId;

        public override UIPanelType TypeOfPanel => UIPanelType.STICKER_SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
            if (!viewBuilt)
                BuildView();
            Subscribe();
            var game = GameManager.Instance;
            if (game != null)
                game.TryOpenStickerPrinter();
            Refresh();
            DieDiceDie.UI.CasinoTheme.Apply(transform);
        }

        public override void OnExit()
        {
            Unsubscribe();
            gameObject.SetActive(false);
        }

        public override void OnClose()
        {
            UIManager.Instance.ClosePanel(UIPanelType.STICKER_SHOP_PANEL);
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

            _growth = _game.Growth;
            _game.StickerPrinterChanged += Refresh;
            _growth.Changed += Refresh;
        }

        void Unsubscribe()
        {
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
            panel.anchorMin = new Vector2(0.16f, 0.17f);
            panel.anchorMax = new Vector2(0.84f, 0.83f);
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            DieDiceDie.UI.CasinoUI.Label("StickerHeading", panel, new Vector2(0.10f, 0.82f),
                new Vector2(0.90f, 0.95f), "STICKERS", 42f,
                DieDiceDie.UI.CasinoTheme.Ink, TextAlignmentOptions.Center);

            var atlas = Resources.Load<Texture2D>("UI/Art/stickers");
            for (int i = 0; i < SlotCount; i++)
            {
                int index = i;
                float left = 0.05f + i * 0.31f;
                var slot = DieDiceDie.UI.CasinoUI.Rect("StickerSlot" + i, panel,
                    new Vector2(left, 0.30f), new Vector2(left + 0.28f, 0.81f));
                _slots[i] = slot.gameObject;

                var artFrame = DieDiceDie.UI.CasinoUI.Rect("StickerArtFrame", slot, new Vector2(0f, 0.40f), Vector2.one);
                var artRect = DieDiceDie.UI.CasinoUI.Rect("StickerArt", artFrame, Vector2.zero, Vector2.one);
                var art = artRect.gameObject.AddComponent<RawImage>();
                art.texture = atlas;
                art.raycastTarget = false;
                _slotArt[i] = art;
                var aspect = artRect.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                _slotAspect[i] = aspect;

                _slotText[i] = DieDiceDie.UI.CasinoUI.Label("StickerText" + i, slot,
                    new Vector2(0f, 0.21f), new Vector2(1f, 0.39f), string.Empty, 26f,
                    DieDiceDie.UI.CasinoTheme.Ink, TextAlignmentOptions.Center);
                _pickButtons[i] = DieDiceDie.UI.CasinoUI.Button("PickSticker" + i, slot,
                    new Vector2(0.15f, 0f), new Vector2(0.85f, 0.19f), "고르기", () => Pick(index));
            }

            _pickedLabel = DieDiceDie.UI.CasinoUI.Label("StickerPicked", panel, new Vector2(0.05f, 0.19f),
                new Vector2(0.95f, 0.28f), string.Empty, 26f,
                DieDiceDie.UI.CasinoTheme.Ink, TextAlignmentOptions.Center);

            _reprintButton = DieDiceDie.UI.CasinoUI.Button("ReprintStickers", panel, new Vector2(0.05f, 0.05f),
                new Vector2(0.38f, 0.16f), "다시 뽑기 (무료)", Reprint);
            _reprintLabel = _reprintButton.GetComponentInChildren<TMP_Text>(true);
            _creditsLabel = DieDiceDie.UI.CasinoUI.Label("StickerCredits", panel, new Vector2(0.40f, 0.05f),
                new Vector2(0.60f, 0.16f), string.Empty, 28f,
                DieDiceDie.UI.CasinoTheme.Ink, TextAlignmentOptions.Center);
            DieDiceDie.UI.CasinoUI.Button("BackToShop", panel, new Vector2(0.62f, 0.05f),
                new Vector2(0.95f, 0.16f), "돌아가기", OnClose);
        }

        void Refresh()
        {
            if (!viewBuilt)
                return;

            var game = GameManager.Instance;
            IReadOnlyList<StickerId> strip = game != null ? game.StickerStrip : null;
            // Outside a shop visit the strip is empty: the panel stays empty and inert.
            bool hasStrip = strip != null && strip.Count > 0;
            bool picked = hasStrip && game.StickerPicked;
            if (!picked)
                _pickedStrip = null;

            for (int i = 0; i < SlotCount; i++)
            {
                bool shown = hasStrip && i < strip.Count;
                _slots[i].SetActive(shown);
                if (!shown)
                    continue;

                StickerId id = strip[i];
                Rect uv = ArtUv[ArtIndex(id)];
                _slotArt[i].uvRect = uv;
                _slotAspect[i].aspectRatio = uv.width / uv.height;
                _slotText[i].text = StickerText.Describe(id, game.StickerTuning);
                _pickButtons[i].interactable = !picked;
            }

            _reprintButton.gameObject.SetActive(hasStrip);
            if (hasStrip)
            {
                int cost = game.NextStickerReprintCost;
                _reprintLabel.text = cost > 0 ? "다시 뽑기 (크레딧 " + cost + ")" : "다시 뽑기 (무료)";
                _reprintButton.interactable = !picked && game.CanReprintStickers;
            }

            _creditsLabel.text = "크레딧 " + (game != null ? game.Growth.Credits : 0);

            if (!picked)
                _pickedLabel.text = string.Empty;
            else if (ReferenceEquals(strip, _pickedStrip))
                _pickedLabel.text = "골랐습니다: " + StickerText.Describe(_pickedId, game.StickerTuning);
            else
                _pickedLabel.text = "골랐습니다";
        }

        void Pick(int index)
        {
            var game = GameManager.Instance;
            if (game == null || game.StickerPicked)
                return;

            IReadOnlyList<StickerId> strip = game.StickerStrip;
            if (index < 0 || index >= strip.Count)
                return;

            // Remember the pick first: TryPickSticker raises StickerPrinterChanged, which refreshes this panel.
            _pickedStrip = strip;
            _pickedId = strip[index];
            if (!game.TryPickSticker(index))
                _pickedStrip = null;
            Refresh();
        }

        void Reprint()
        {
            var game = GameManager.Instance;
            if (game != null)
                game.TryReprintStickers();
            Refresh();
        }

        static int ArtIndex(StickerId id)
        {
            switch (id.Effect)
            {
                case StickerEffect.CategoryFlat: return LuckyStar;
                case StickerEffect.CategoryMult: return Rainbow;
                case StickerEffect.AllFlat: return LittleDevil;
                default: return FourLeafClover;
            }
        }
    }
}
