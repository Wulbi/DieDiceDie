using System.Globalization;
using TMPro;
using UnityEngine;

namespace DieDiceDie.UI
{
    /// <summary>
    /// The plate at the top of the duel screen (Resources/UI/Hud/VersusPlate): "나 26 | 내 차례 | Null 29".
    /// Both sides read name first, number second. Only the side that is ahead is crimson.
    /// </summary>
    public sealed class VersusPlateView : MonoBehaviour
    {
        public const string PrefabPath = "UI/Hud/VersusPlate";

        [SerializeField] TMP_Text mineName;
        [SerializeField] TMP_Text mineScore;
        [SerializeField] TMP_Text status;
        [SerializeField] TMP_Text nullScore;

        public void Show(int mine, int nulls, string statusText)
        {
            mineName.text = Localization.Get("ui.duel.you");
            mineScore.text = mine.ToString(CultureInfo.InvariantCulture);
            nullScore.text = nulls.ToString(CultureInfo.InvariantCulture);
            status.text = statusText;

            var lead = VersusPlate.Lead(mine, nulls);
            mineScore.color = lead == VersusLead.Mine ? CasinoTheme.Crimson : CasinoTheme.Ink;
            nullScore.color = lead == VersusLead.Null ? CasinoTheme.Crimson : CasinoTheme.Ink;
        }
    }
}
