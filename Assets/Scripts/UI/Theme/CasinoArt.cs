using System.Collections.Generic;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.UI
{
    /// <summary>Selected dialogue and category artwork; each imported texture contains one cropped sprite.</summary>
    public static class CasinoArt
    {
        static readonly Dictionary<YachtPointEnum, Sprite> scoreRows = new();
        static readonly Dictionary<YachtPointEnum, Sprite> scoreIcons = new();
        static Sprite dialoguePanel;
        static Sprite dialogueAdvance;

        public static Sprite DialoguePanel => dialoguePanel != null ? dialoguePanel
            : dialoguePanel = Load("UI/Art/Dialogue/panel");

        public static Sprite DialogueAdvance => dialogueAdvance != null ? dialogueAdvance
            : dialogueAdvance = Load("UI/Art/Dialogue/advance");

        /// <summary>The painted row of the old scorecard: figure, frame and score box in one picture.</summary>
        public static Sprite ScoreRow(YachtPointEnum category) => Cached(scoreRows, "UI/Art/ScoreRows/", category);

        /// <summary>Just the category's figure on a clear background, for the ledger rows (cut from the row art).</summary>
        public static Sprite ScoreIcon(YachtPointEnum category) => Cached(scoreIcons, "UI/Art/ScoreIcons/", category);

        static Sprite Cached(Dictionary<YachtPointEnum, Sprite> cache, string folder, YachtPointEnum category)
        {
            if (cache.TryGetValue(category, out Sprite sprite))
                return sprite;

            string file = FileName(category);
            sprite = file != null ? Load(folder + file) : null;
            cache[category] = sprite;
            return sprite;
        }

        static string FileName(YachtPointEnum category)
        {
            return category switch
            {
                YachtPointEnum.ONES => "ones",
                YachtPointEnum.TWOS => "twos",
                YachtPointEnum.THREES => "threes",
                YachtPointEnum.FOURS => "fours",
                YachtPointEnum.FIVES => "fives",
                YachtPointEnum.SIXES => "sixes",
                YachtPointEnum.CHOICE => "choice",
                YachtPointEnum.FOURKIND => "four-of-a-kind",
                YachtPointEnum.FULLHOUSE => "full-house",
                YachtPointEnum.SSTRAIGHT => "small-straight",
                YachtPointEnum.LSTRAIGHT => "large-straight",
                YachtPointEnum.YACHT => "yacht",
                _ => YachtScoreRules.TryGetNumberFace(category, out int face) ? "number-" + face : null,
            };
        }

        static Sprite Load(string path)
        {
            Sprite[] sprites = Resources.LoadAll<Sprite>(path);
            return sprites.Length > 0 ? sprites[0] : null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            scoreRows.Clear();
            scoreIcons.Clear();
            dialoguePanel = dialogueAdvance = null;
        }
    }
}
