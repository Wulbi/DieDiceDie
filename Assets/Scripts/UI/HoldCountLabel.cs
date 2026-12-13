using System.Globalization;
using TMPro;
using UnityEngine;

namespace DieDiceDie.UI
{
    /// <summary>"고정 칸 2 / 5" to the left of the hold slots (Resources/UI/Hud/HoldCountLabel).</summary>
    public sealed class HoldCountLabel : MonoBehaviour
    {
        public const string PrefabPath = "UI/Hud/HoldCountLabel";

        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text count;

        DieDiceDie.Dice.DiceFixController _slots;
        int _held = -1, _cap = -1;
        string _language;

        void Update()
        {
            if (_slots == null)
                _slots = FindAnyObjectByType<DieDiceDie.Dice.DiceFixController>();
            int held = _slots != null ? _slots.FixedCount : 0;
            if (held != _held || _cap != DieDiceDie.Dice.HoldRules.MaxHeldDice || _language != Localization.Language)
                Show(held, DieDiceDie.Dice.HoldRules.MaxHeldDice);
        }

        public void Show(int held, int cap)
        {
            _held = held;
            _cap = cap;
            _language = Localization.Language;
            title.text = Localization.Get("ui.duel.hold_slots");
            count.text = held.ToString(CultureInfo.InvariantCulture) + " / " + cap.ToString(CultureInfo.InvariantCulture);
        }
    }
}
