using System;
using TMPro;
using UnityEngine;

namespace DieDiceDie.UI
{
    public enum CasinoStyle { Casino, Contract, Carnival }

    public static class CasinoTheme
    {
        const string StylePreference = "DieDiceDie.UI.Style";
        static TMP_FontAsset font;
        static TMP_FontAsset titleFont;
        static TMP_FontAsset koreanFont;

        // Labels drawn in the title face (Grenze Gotisch); everything else uses the body face (EB Garamond).
        static readonly System.Collections.Generic.HashSet<string> TitleLabels = new()
        {
            "Game Title", "Settings Title", "Sound Heading", "ShopHeading", "StickerHeading",
            "Player Heading", "Heading", "Speaker"
        };
        static Sprite panelSprite;
        static Sprite buttonSprite;
        static Sprite paperSprite;

        public static CasinoStyle Current { get; private set; } = CasinoStyle.Contract;
        public static event Action Changed;

        public static Color Gold => Current switch
        {
            CasinoStyle.Contract => new Color(0.85f, 0.60f, 0.22f),
            CasinoStyle.Carnival => new Color(1f, 0.76f, 0.25f),
            _ => new Color(0.89f, 0.72f, 0.42f)
        };

        public static Color Ink => Current switch
        {
            CasinoStyle.Contract => new Color(0.11f, 0.065f, 0.045f),
            CasinoStyle.Carnival => new Color(0.12f, 0.04f, 0.10f),
            _ => new Color(0.07f, 0.045f, 0.05f)
        };

        public static Color Crimson => Current switch
        {
            CasinoStyle.Contract => new Color(0.45f, 0.02f, 0.05f),
            CasinoStyle.Carnival => new Color(0.66f, 0.055f, 0.14f),
            _ => new Color(0.40f, 0.045f, 0.085f)
        };

        public static Color Paper => Current switch
        {
            CasinoStyle.Contract => new Color(0.92f, 0.89f, 0.80f),
            CasinoStyle.Carnival => new Color(0.99f, 0.89f, 0.68f),
            _ => new Color(0.91f, 0.82f, 0.64f)
        };

        public static Color Text => new Color(0.99f, 0.95f, 0.84f);
        public static Sprite PanelSprite => panelSprite != null ? panelSprite
            : panelSprite = Resources.Load<Sprite>("UI/Art/Toon/panel") ?? Resources.Load<Sprite>("UI/Art/panel");
        public static Sprite ButtonSprite => buttonSprite != null ? buttonSprite
            : buttonSprite = Resources.Load<Sprite>("UI/Art/Toon/button") ?? Resources.Load<Sprite>("UI/Art/button");
        public static Sprite PaperSprite => paperSprite != null ? paperSprite
            : paperSprite = Resources.Load<Sprite>("UI/Art/Toon/paper") ?? Resources.Load<Sprite>("UI/Art/paper");

        /// <summary>Body face: EB Garamond Medium, Korean falls back to Noto Sans KR.</summary>
        public static TMP_FontAsset Font => font != null ? font : font = CreateFont("Fonts/EBGaramond-Medium", "Casino EB Garamond");

        /// <summary>Title face: Grenze Gotisch Bold, Korean falls back to Noto Sans KR.</summary>
        public static TMP_FontAsset TitleFont => titleFont != null ? titleFont : titleFont = CreateFont("Fonts/GrenzeGotisch-Bold", "Casino Grenze Gotisch");

        public static bool IsTitleLabel(string labelName) => TitleLabels.Contains(labelName);

        public static TMP_FontAsset FontFor(string labelName) => IsTitleLabel(labelName) ? TitleFont : Font;

        static TMP_FontAsset KoreanFont => koreanFont != null ? koreanFont : koreanFont = CreateFont("Dialogue/NotoSansKR-Regular", "Casino Noto Sans KR", false);

        static TMP_FontAsset CreateFont(string resourcePath, string assetName, bool withKoreanFallback = true)
        {
            var source = Resources.Load<Font>(resourcePath);
            if (source == null)
                return withKoreanFallback ? (KoreanFont != null ? KoreanFont : TMP_Settings.defaultFontAsset) : null;

            var asset = TMP_FontAsset.CreateFontAsset(source);
            asset.name = assetName;
            asset.hideFlags = HideFlags.DontSave;
            if (withKoreanFallback && KoreanFont != null)
                asset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { KoreanFont };
            return asset;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = CasinoStyle.Contract;
            font = titleFont = koreanFont = null;
            panelSprite = buttonSprite = paperSprite = null;
            Changed = null;
        }

        public static void SetStyle(CasinoStyle style)
        {
            if (!Enum.IsDefined(typeof(CasinoStyle), style))
                throw new ArgumentOutOfRangeException(nameof(style));

            if (Current == style)
                return;

            Current = style;
            PlayerPrefs.SetInt(StylePreference, (int)style);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>
        /// Puts the theme fonts on every label under <paramref name="root"/>. Prefabs cannot keep them: the fonts are
        /// built at run time from the TTF files, so a prefab's labels hold TMP's default font until this runs.
        /// </summary>
        public static void ApplyFonts(Transform root)
        {
            if (root == null)
                return;
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                var themed = FontFor(label.name);
                if (themed != null)
                    label.font = themed;
            }
        }

        public static void Apply(Transform root, bool paper = false)
        {
            if (root == null)
                return;

            var panel = root.GetComponent<BasePanel>();
            paper |= Current == CasinoStyle.Contract || panel != null && (panel.TypeOfPanel == UIPanelType.YACHT_PANEL
                || panel.TypeOfPanel == UIPanelType.OPPONENT_SCORE_PANEL);

            var rootImage = root.GetComponent<UnityEngine.UI.Image>();
            if (rootImage != null)
                ApplySurface(rootImage, paper);

            foreach (var image in root.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                if (image == rootImage || IsStickerArt(image, root))
                    continue;

                string objectName = image.name;
                if (objectName == "Background" || objectName == "Dialogue Card"
                    || objectName == "Duel Status" || objectName == "Score Charm" || objectName == "Reroll Token")
                    ApplySurface(image, paper);
                else if (paper && (objectName == "PointZone" || objectName == "StickerZone"))
                    image.color = new Color(Ink.r, Ink.g, Ink.b, 0.06f);
            }

            foreach (var button in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                ApplyButton(button, button.GetComponentInParent<YachtPointContainer>() != null);

            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (IsInStickerZone(label.transform, root))
                    continue;

                var themed = FontFor(label.name);
                if (themed != null)
                    label.font = themed;
                label.raycastTarget = false;

                // Score values keep their committed/preview/empty semantic colors.
                var scoreRow = label.GetComponentInParent<YachtPointContainer>();
                if (scoreRow != null && (label.name == "PointText" || label.name == "DicePointText"))
                    continue;
                if (label.name == BonusProgressView.ValueLabelName)
                    continue;

                var owningButton = label.GetComponentInParent<UnityEngine.UI.Button>(true);
                bool onButton = owningButton != null;
                if (onButton && scoreRow == null)
                {
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 14f;
                    float maxSize = ((RectTransform)owningButton.transform).rect.height <= 60f ? 20f : 32f;
                    label.fontSizeMax = Mathf.Min(label.fontSizeMax, maxSize);
                }
                label.color = paper && (!onButton || scoreRow != null) ? Ink : Text;
            }

            foreach (var row in root.GetComponentsInChildren<YachtPointContainer>(true))
                row.RefreshArt();

            foreach (var shop in root.GetComponentsInChildren<BasePanel>(true))
                if (ShopPanelView.Owns(shop.TypeOfPanel))
                    ShopPanelView.ApplyStyle(shop.transform);
        }

        public static void ApplySurface(UnityEngine.UI.Image image, bool paper = false)
        {
            paper |= Current == CasinoStyle.Contract;
            Sprite sprite = paper ? PaperSprite : PanelSprite;
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = sprite.border.sqrMagnitude > 0f
                    ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                image.color = Color.white;
            }
            else
            {
                image.color = paper ? Paper : Ink;
            }

            if (!paper && image.GetComponent<UnityEngine.UI.Outline>() == null)
            {
                var outline = image.gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectDistance = new Vector2(1f, -1f);
                outline.effectColor = Gold;
            }
            else if (image.TryGetComponent<UnityEngine.UI.Outline>(out var border))
            {
                border.effectColor = Gold;
            }
        }

        public static void ApplyButton(UnityEngine.UI.Button button, bool paper = false)
        {
            if (button.targetGraphic is not UnityEngine.UI.Image image)
                return;

            Sprite sprite = paper ? null : ButtonSprite;
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = sprite.border.sqrMagnitude > 0f
                    ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            }

            image.color = Color.white;
            var colors = button.colors;
            Color normal = paper ? Paper : sprite != null ? Color.white : Crimson;
            colors.normalColor = normal;
            colors.highlightedColor = paper ? Color.Lerp(Paper, Gold, 0.35f)
                : sprite != null ? new Color(1.18f, 1.10f, 0.94f) : Color.Lerp(Crimson, Gold, 0.24f);
            colors.selectedColor = paper ? Color.Lerp(Paper, Gold, 0.5f)
                : sprite != null ? new Color(1.12f, 0.98f, 0.80f) : Color.Lerp(Crimson, Gold, 0.35f);
            colors.pressedColor = Color.Lerp(normal, Ink, 0.30f);
            colors.disabledColor = paper ? new Color(Paper.r, Paper.g, Paper.b, 0.55f)
                : new Color(0.32f, 0.26f, 0.26f, 0.75f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.14f;
            button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            button.colors = colors;
        }

        static bool IsStickerArt(UnityEngine.UI.Image image, Transform root)
        {
            if (image.sprite != null && image.sprite.texture != null
                && image.sprite.texture.name.IndexOf("sticker", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            return image.name != "StickerZone" && IsInStickerZone(image.transform, root);
        }

        static bool IsInStickerZone(Transform child, Transform root)
        {
            for (var current = child; current != null && current != root; current = current.parent)
                if (current.name == "StickerZone")
                    return true;
            return false;
        }
    }

}
