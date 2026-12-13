using System;
using TMPro;
using UnityEngine;

namespace DieDiceDie.UI
{
    public enum CasinoStyle { Casino, Contract, Carnival }

    /// <summary>The two button tiers of DESIGN.md, plus the see-through button that sits on the 3D scene.</summary>
    public enum CasinoButtonKind
    {
        /// <summary>Crimson pill with a gold rim: the one main action of a screen.</summary>
        Primary,
        /// <summary>Ink outline on paper: everything else inside a window.</summary>
        Quiet,
        /// <summary>Dark glass with a gold line: buttons laid straight over the scene.</summary>
        Ghost
    }

    public static class CasinoTheme
    {
        const string StylePreference = "DieDiceDie.UI.Style";
        static TMP_FontAsset font;
        static TMP_FontAsset titleFont;
        static TMP_FontAsset koreanFont;
        static TMP_FontAsset handFont;
        static readonly System.Collections.Generic.Dictionary<string, Sprite> contractSprites = new();

        // Labels drawn in the title face (Grenze Gotisch); everything else uses the body face (EB Garamond).
        static readonly System.Collections.Generic.HashSet<string> TitleLabels = new()
        {
            "Game Title", "Settings Title", "Sound Heading", "ShopHeading", "StickerHeading",
            "Player Heading", "Heading", "Speaker", "Null Name"
        };
        static Sprite panelSprite;
        static Sprite buttonSprite;
        static Sprite paperSprite;

        public static CasinoStyle Current { get; private set; } = CasinoStyle.Contract;
        public static event Action Changed;

        public static Color Gold => Current switch
        {
            CasinoStyle.Contract => Hex(0xD99938),
            CasinoStyle.Carnival => new Color(1f, 0.76f, 0.25f),
            _ => new Color(0.89f, 0.72f, 0.42f)
        };

        public static Color Ink => Current switch
        {
            CasinoStyle.Contract => Hex(0x1C110B),
            CasinoStyle.Carnival => new Color(0.12f, 0.04f, 0.10f),
            _ => new Color(0.07f, 0.045f, 0.05f)
        };

        public static Color Crimson => Current switch
        {
            CasinoStyle.Contract => Hex(0x73050D),
            CasinoStyle.Carnival => new Color(0.66f, 0.055f, 0.14f),
            _ => new Color(0.40f, 0.045f, 0.085f)
        };

        public static Color Paper => Current switch
        {
            CasinoStyle.Contract => Hex(0xEBE3CC),
            CasinoStyle.Carnival => new Color(0.99f, 0.89f, 0.68f),
            _ => new Color(0.91f, 0.82f, 0.64f)
        };

        public static Color Text => Hex(0xFCF2D6);

        // Fixed tokens (DESIGN.md): the same in every style.
        // Gold-framed paper and crimson buttons.
        public static readonly Color InkSoft = Hex(0x5C4C3E);
        public static readonly Color PaperShade = Hex(0xDDD2B6);
        public static readonly Color PaperLine = Hex(0xB9A987);
        public static readonly Color PaperHover = Hex(0xE9D6A4);
        public static readonly Color GoldLight = Hex(0xF6D27A);
        public static readonly Color GoldDark = Hex(0x8A5A14);
        public static readonly Color CrimsonDeep = Hex(0x45040A);

        // Ledger paper: the two scorecards only.
        public static readonly Color Note = Hex(0xF4F0E6);
        public static readonly Color NoteLine = Hex(0xA9A294);
        public static readonly Color NoteInk = Hex(0x1A1816);
        public static readonly Color NoteInkSoft = Hex(0x5D574F);
        /// <summary>A score written down for good.</summary>
        public static readonly Color InkBlue = Hex(0x1D2F5C);
        /// <summary>A score still in pencil (a preview). Numerals of 40px and up only: 3.1:1 on Note.</summary>
        public static readonly Color Pencil = Hex(0x8D877D);
        public static readonly Color Stamp = Hex(0xB0171F);

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        /// <summary>WCAG contrast ratio of two opaque colours (1 to 21).</summary>
        public static float Contrast(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        static float Luminance(Color c)
        {
            static float Linear(float v) => v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
            return 0.2126f * Linear(c.r) + 0.7152f * Linear(c.g) + 0.0722f * Linear(c.b);
        }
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

        /// <summary>The font for a label: handwriting if it carries <see cref="HandwrittenText"/>, else by its name.</summary>
        public static TMP_FontAsset FontFor(TMP_Text label)
            => label.GetComponent<HandwrittenText>() != null ? HandFont : FontFor(label.name);

        /// <summary>
        /// Handwriting for the scores on the ledger paper (Nanum Pen Script, OFL). Until the font file is in
        /// Resources/Fonts this is the Korean body font, so the numbers still show.
        /// </summary>
        public static TMP_FontAsset HandFont
            => handFont != null ? handFont : handFont = CreateFont("Fonts/NanumPenScript-Regular", "Casino Nanum Pen");

        /// <summary>A baked Contract sprite by file name (Resources/UI/Art/Contract), or null if it was never baked.</summary>
        public static Sprite Sprite(string name)
        {
            if (contractSprites.TryGetValue(name, out var sprite) && sprite != null)
                return sprite;
            sprite = Resources.Load<Sprite>("UI/Art/Contract/" + name);
            if (sprite != null)
                contractSprites[name] = sprite;
            return sprite;
        }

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
            font = titleFont = koreanFont = handFont = null;
            contractSprites.Clear();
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
                var themed = FontFor(label);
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

            // The two scorecards are ledger paper: one whole sheet (grain, fold, margin line), written in Note-ink.
            bool ledger = panel != null && (panel.TypeOfPanel == UIPanelType.YACHT_PANEL
                || panel.TypeOfPanel == UIPanelType.OPPONENT_SCORE_PANEL);
            Color ink = ledger ? NoteInk : Ink;

            var rootImage = root.GetComponent<UnityEngine.UI.Image>();
            if (rootImage != null && ledger && Sprite("note-paper") != null)
            {
                rootImage.sprite = Sprite("note-paper");
                rootImage.type = UnityEngine.UI.Image.Type.Simple;
                rootImage.color = Color.white;
            }
            else if (rootImage != null)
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
                    image.color = ledger ? Color.clear : new Color(Ink.r, Ink.g, Ink.b, 0.06f);
            }

            foreach (var button in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                if (button.GetComponentInParent<OwnColors>(true) == null)
                    ApplyButton(button, button.GetComponentInParent<YachtPointContainer>() != null);

            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (IsInStickerZone(label.transform, root))
                    continue;

                var themed = FontFor(label);
                if (themed != null)
                    label.font = themed;
                label.raycastTarget = false;

                // Score values keep their committed/preview/empty semantic colors.
                var scoreRow = label.GetComponentInParent<YachtPointContainer>();
                if (scoreRow != null && (label.name == "PointText" || label.name == "DicePointText"))
                    continue;
                if (label.name == BonusProgressView.ValueLabelName)
                    continue;
                if (label.GetComponentInParent<OwnColors>(true) != null)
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
                label.color = paper && (!onButton || scoreRow != null) ? ink : Text;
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
            Sprite sprite = paper ? Sprite("paper") ?? PaperSprite : PanelSprite;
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

        public static void ApplyButton(UnityEngine.UI.Button button, CasinoButtonKind kind)
        {
            if (button.targetGraphic is not UnityEngine.UI.Image image)
                return;

            Sprite sprite = Sprite(kind switch
            {
                CasinoButtonKind.Quiet => "pill-quiet",
                CasinoButtonKind.Ghost => "pill-ghost",
                _ => "pill"
            });
            if (sprite == null)
            {
                ApplyButton(button, kind == CasinoButtonKind.Quiet);
                return;
            }

            image.sprite = sprite;
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.color = Color.white;

            // The quiet outline is baked white so the tint can move it from ink to crimson under the pointer.
            var colors = button.colors;
            bool quiet = kind == CasinoButtonKind.Quiet;
            colors.normalColor = quiet ? Ink : Color.white;
            colors.highlightedColor = quiet ? Crimson : new Color(1f, 0.90f, 0.72f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = quiet ? CrimsonDeep : new Color(0.74f, 0.70f, 0.66f);
            colors.disabledColor = quiet ? new Color(Ink.r, Ink.g, Ink.b, 0.35f) : new Color(0.55f, 0.50f, 0.48f, 0.6f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.14f;
            button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            button.colors = colors;
        }

        /// <summary>
        /// The older call: <paramref name="paper"/> is the flat paper-coloured cell the score rows use, anything else
        /// is the primary button.
        /// </summary>
        public static void ApplyButton(UnityEngine.UI.Button button, bool paper = false)
        {
            if (button.targetGraphic is not UnityEngine.UI.Image image)
                return;

            if (!paper && Sprite("pill") != null)
            {
                ApplyButton(button, CasinoButtonKind.Primary);
                return;
            }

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
