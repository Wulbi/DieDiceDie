using TMPro;
using UnityEngine;

namespace DieDiceDie
{
    public class StickerShopPanel : BasePanel
    {
        bool viewBuilt;

        public override UIPanelType TypeOfPanel => UIPanelType.STICKER_SHOP_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
            if (!viewBuilt)
                BuildView();
            DieDiceDie.UI.CasinoTheme.Apply(transform);
        }

        public override void OnExit()
        {
            gameObject.SetActive(false);
        }

        public override void OnClose()
        {
            UIManager.Instance.ClosePanel(UIPanelType.STICKER_SHOP_PANEL);
        }

        void BuildView()
        {
            viewBuilt = true;
            var panel = (RectTransform)transform;
            panel.anchorMin = new Vector2(0.16f, 0.17f);
            panel.anchorMax = new Vector2(0.84f, 0.83f);
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            DieDiceDie.UI.CasinoUI.Label("StickerHeading", panel, new Vector2(0.10f, 0.77f),
                new Vector2(0.90f, 0.91f), "STICKERS", 42f,
                DieDiceDie.UI.CasinoTheme.Ink, TextAlignmentOptions.Center);

            var atlas = Resources.Load<Texture2D>("UI/Art/stickers");
            string[] names = { "Lucky Star", "Rainbow", "Four-leaf Clover", "Little Devil" };
            for (int i = 0; i < names.Length; i++)
            {
                float left = 0.07f + i * 0.22f;
                var slot = DieDiceDie.UI.CasinoUI.Rect("StickerPreview" + i, panel,
                    new Vector2(left, 0.31f), new Vector2(left + 0.20f, 0.73f));
                var artRect = DieDiceDie.UI.CasinoUI.Rect("StickerArt", slot, Vector2.zero, Vector2.one);
                var art = artRect.gameObject.AddComponent<UnityEngine.UI.RawImage>();
                art.texture = atlas;
                // The lower motifs have their clean dividing gap slightly left of center.
                float uvLeft = i == 3 ? 0.475f : (i % 2) * 0.5f;
                float uvWidth = i == 2 ? 0.475f : i == 3 ? 0.525f : 0.5f;
                art.uvRect = new Rect(uvLeft, i < 2 ? 0.5f : 0f, uvWidth, 0.5f);
                art.raycastTarget = false;
                var aspect = artRect.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
                aspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio = uvWidth / 0.5f;
                DieDiceDie.UI.CasinoUI.Label("StickerName" + i, panel,
                    new Vector2(left, 0.23f), new Vector2(left + 0.20f, 0.31f), names[i], 22f,
                    DieDiceDie.UI.CasinoTheme.Ink, TextAlignmentOptions.Center);
            }

            DieDiceDie.UI.CasinoUI.Button("BackToShop", panel, new Vector2(0.34f, 0.07f),
                new Vector2(0.66f, 0.18f), "돌아가기", OnClose);
        }
    }
}
