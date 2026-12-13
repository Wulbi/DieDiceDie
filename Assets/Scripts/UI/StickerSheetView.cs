using System.Collections.Generic;
using System.Globalization;
using DieDiceDie.Stickers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// The sticker list that opens beside a scorecard (Resources/UI/Elements/StickerSheet): one row per distinct
    /// sticker with its picture, name, what it does and how many are on the card. It is gold-framed paper, not ledger
    /// paper. Closes on its × button, a click anywhere else, or <see cref="CloseOpenSheet"/> (Esc).
    /// </summary>
    public sealed class StickerSheetView : MonoBehaviour
    {
        public const string PrefabPath = "UI/Elements/StickerSheet";

        [SerializeField] TMP_Text title;
        [SerializeField] RectTransform rowParent;
        [SerializeField] StickerSheetRow rowPrefab;
        [SerializeField] Button closeButton;
        [SerializeField] Button outsideButton;
        [SerializeField] RectTransform window;
        // The rows scroll inside this once there are more than fit: its height follows the rows up to a cap.
        [SerializeField] LayoutElement viewport;

        const float MaxRowsHeight = 640f;

        static StickerSheetView open;
        readonly List<StickerSheetRow> rows = new();

        public bool IsOpen => gameObject.activeSelf && open == this;
        public int RowCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => open = null;

        void Awake()
        {
            closeButton.onClick.AddListener(Close);
            outsideButton.onClick.AddListener(Close);
        }

        void OnDisable()
        {
            if (open == this)
                open = null;
        }

        /// <summary>Each distinct sticker with how many copies there are, in the order they were first applied.</summary>
        public static List<KeyValuePair<StickerId, int>> Group(IReadOnlyList<StickerId> stickers)
        {
            var groups = new List<KeyValuePair<StickerId, int>>();
            if (stickers == null)
                return groups;

            foreach (StickerId id in stickers)
            {
                int at = groups.FindIndex(group => group.Key.Equals(id));
                if (at < 0)
                    groups.Add(new KeyValuePair<StickerId, int>(id, 1));
                else
                    groups[at] = new KeyValuePair<StickerId, int>(id, groups[at].Value + 1);
            }
            return groups;
        }

        /// <param name="openToRight">True: the window grows to the right of the sheet's anchor (the player's card);
        /// false: to the left (Null's card).</param>
        public void Open(IReadOnlyList<StickerId> stickers, StickerTuning tuning, string titleText, bool openToRight)
        {
            if (open != null && open != this)
                open.Close();
            open = this;
            gameObject.SetActive(true);

            title.text = titleText;
            window.pivot = new Vector2(openToRight ? 0f : 1f, 0f);
            window.anchoredPosition = Vector2.zero;

            List<KeyValuePair<StickerId, int>> groups = Group(stickers);
            RowCount = groups.Count;
            while (rows.Count < groups.Count)
                rows.Add(Instantiate(rowPrefab, rowParent, false));
            for (int i = 0; i < rows.Count; i++)
            {
                bool shown = i < groups.Count;
                rows[i].gameObject.SetActive(shown);
                if (!shown)
                    continue;

                StickerId id = groups[i].Key;
                rows[i].Show(StickerArt.SpriteFor(id), StickerText.Name(id), StickerText.Describe(id, tuning),
                    groups[i].Value > 1
                        ? Localization.Get("ui.stickers.sheets", groups[i].Value.ToString(CultureInfo.InvariantCulture))
                        : string.Empty);
            }
            CasinoTheme.ApplyFonts(transform);

            LayoutRebuilder.ForceRebuildLayoutImmediate(rowParent);
            viewport.preferredHeight = Mathf.Min(LayoutUtility.GetPreferredHeight(rowParent), MaxRowsHeight);
            LayoutRebuilder.ForceRebuildLayoutImmediate(window);
        }

        public void Close()
        {
            if (open == this)
                open = null;
            gameObject.SetActive(false);
        }

        /// <summary>Closes the sheet that is open, if any. True if one was: the caller's Esc is then used up.</summary>
        public static bool CloseOpenSheet()
        {
            if (open == null)
                return false;
            open.Close();
            return true;
        }
    }
}
