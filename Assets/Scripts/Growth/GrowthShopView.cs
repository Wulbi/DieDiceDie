using System;
using TMPro;
using UnityEngine;
using DieDiceDie.UI;
using Button = UnityEngine.UI.Button;
using Image = UnityEngine.UI.Image;

namespace DieDiceDie.Growth
{
    public sealed class GrowthShopView
    {
        static Color Ink => CasinoTheme.Current == CasinoStyle.Contract ? CasinoTheme.Ink : CasinoTheme.Text;
        static Color Gold => CasinoTheme.Gold;
        static Color TokenAccent => Color.Lerp(CasinoTheme.Gold, CasinoTheme.Text, 0.35f);

        readonly TMP_FontAsset font;
        readonly TMP_Text bank;
        readonly Button perk;
        readonly TMP_Text perkAction;
        readonly Button token;
        readonly TMP_Text tokenAction;

        public GrowthShopView(Transform parent, TMP_FontAsset font, Action buyPerk, Action buyToken, int scorePerkBonus)
        {
            this.font = CasinoTheme.Font != null ? CasinoTheme.Font : font;
            bank = AddText(parent, "Run Credits", "", 33f, TextAlignmentOptions.Center,
                new Vector2(0.23f, 0.85f), new Vector2(0.77f, 0.92f));
            (perk, perkAction) = AddOffer(parent, "Score Charm", "Score Sticker", $"+{scorePerkBonus} to every recorded score this run.",
                Gold, 45f, 0.12f, 0.48f, buyPerk);
            (token, tokenAction) = AddOffer(parent, "Reroll Token", "Reroll Token", "Use on your turn when no rolls remain.",
                TokenAccent, 0f, 0.52f, 0.88f, buyToken);
        }

        public void Refresh(RunGrowthState growth)
        {
            bank.text = $"Run credits  {growth.Credits}";
            perk.interactable = growth.CanBuyScorePerk;
            perkAction.text = growth.HasScorePerk ? "Owned" : $"Buy · {RunGrowthState.ScorePerkCost}";
            token.interactable = growth.CanBuyRerollToken;
            tokenAction.text = $"Buy · {RunGrowthState.RerollTokenCost}   ({growth.RerollTokenCount} held)";
        }

        (Button, TMP_Text) AddOffer(Transform parent, string objectName, string title, string description, Color accent,
            float iconRotation, float left, float right, Action buy)
        {
            RectTransform card = AddRect(parent, objectName, new Vector2(left, 0.62f), new Vector2(right, 0.84f));
            Image background = card.gameObject.AddComponent<Image>();
            CasinoTheme.ApplySurface(background);
            background.raycastTarget = false;

            RectTransform icon = AddRect(card, "Icon", new Vector2(0.10f, 0.61f), new Vector2(0.10f, 0.61f));
            icon.sizeDelta = new Vector2(24f, 24f);
            icon.localRotation = Quaternion.Euler(0f, 0f, iconRotation);
            Image iconGraphic = icon.gameObject.AddComponent<Image>();
            iconGraphic.color = accent;
            iconGraphic.raycastTarget = false;

            AddText(card, "Title", title, 31f, TextAlignmentOptions.MidlineLeft,
                new Vector2(0.17f, 0.55f), new Vector2(0.95f, 0.89f)).color = accent;
            AddText(card, "Description", description, 23f, TextAlignmentOptions.MidlineLeft,
                new Vector2(0.17f, 0.32f), new Vector2(0.95f, 0.57f));

            RectTransform buttonRect = AddRect(card, "Purchase", new Vector2(0.17f, 0.08f), new Vector2(0.95f, 0.32f));
            Image buttonImage = buttonRect.gameObject.AddComponent<Image>();
            buttonImage.color = Color.white;
            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            CasinoTheme.ApplyButton(button);
            button.onClick.AddListener(() => buy());
            TMP_Text action = AddText(buttonRect, "Action", "", 22f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            action.color = CasinoTheme.Text;
            return (button, action);
        }

        TMP_Text AddText(Transform parent, string name, string value, float size, TextAlignmentOptions alignment,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            TMP_Text label = AddRect(parent, name, anchorMin, anchorMax).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
                label.font = font;
            label.text = value;
            label.color = Ink;
            label.alignment = alignment;
            label.enableAutoSizing = true;
            label.fontSizeMin = 13f;
            label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        static RectTransform AddRect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
