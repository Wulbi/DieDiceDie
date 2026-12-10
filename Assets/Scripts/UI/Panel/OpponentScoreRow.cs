using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie
{
    /// <summary>One category row of Null's scorecard (Resources/UI/Elements/OpponentScoreRow): art, name and score.</summary>
    public sealed class OpponentScoreRow : MonoBehaviour
    {
        [SerializeField] Image art;
        [SerializeField] TMP_Text category;
        [SerializeField] TMP_Text score;

        public Image Art => art;
        public TMP_Text Category => category;
        public TMP_Text Score => score;
    }
}
