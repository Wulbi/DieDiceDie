using System.Collections.Generic;
using GameLogic.Enum;
using UnityEngine;

namespace DieDiceDie.UI
{
    /// <summary>Selected dialogue and category artwork; each imported texture contains one cropped sprite.</summary>
    public static class CasinoArt
    {
        static readonly Dictionary<YachtPointEnum, Sprite> scoreRows = new();
        static Sprite dialoguePanel;
        static Sprite dialogueAdvance;

        public static Sprite DialoguePanel => dialoguePanel != null ? dialoguePanel
            : dialoguePanel = Load("UI/Art/Dialogue/panel");

        public static Sprite DialogueAdvance => dialogueAdvance != null ? dialogueAdvance
            : dialogueAdvance = Load("UI/Art/Dialogue/advance");

        public static Sprite ScoreRow(YachtPointEnum category)
        {
            if (scoreRows.TryGetValue(category, out Sprite sprite))
                return sprite;

            string file = category switch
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
            sprite = file != null ? Load("UI/Art/ScoreRows/" + file) : null;
            scoreRows[category] = sprite;
            return sprite;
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
            dialoguePanel = dialogueAdvance = null;
        }
    }
}
