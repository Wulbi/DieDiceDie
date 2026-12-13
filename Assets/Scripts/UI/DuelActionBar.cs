using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// The strip under the dice tray (Resources/UI/Hud/DuelActionBar): the Shift hint on the left, the reroll chips
    /// with "리롤 n번 남음" under them in the middle, and the roll button on the right. The button rolls through
    /// GameManager.RollDice, the same call Space makes.
    /// </summary>
    public sealed class DuelActionBar : MonoBehaviour
    {
        public const string PrefabPath = "UI/Hud/DuelActionBar";

        [SerializeField] RerollDiceIcons rerollIcons;
        [SerializeField] TMP_Text rerollsLabel;
        [SerializeField] Button rollButton;
        [SerializeField] TMP_Text rollLabel;
        [SerializeField] TMP_Text hintLabel;

        // What is on screen now: Show runs again only when one of these changes.
        int _rerolls = -1, _max = -1;
        bool _hasRolled, _canRoll, _cardsOpen;
        string _language;

        public static string RollLabelKey(bool hasRolledThisTurn)
            => hasRolledThisTurn ? "ui.duel.roll.again" : "ui.duel.roll.first";

        /// <summary>
        /// The rule half of GameManager.RollDice's guard: it rolls only on the player's turn and only while the count
        /// is above 0. The count includes the first roll of a turn, so whether the turn has a roll yet does not matter.
        /// </summary>
        public static bool CanRoll(GameManager.ProgressPhase phase, int rerollsRemaining, bool hasRolledThisTurn)
            => phase == GameManager.ProgressPhase.Playing && rerollsRemaining > 0;

        /// <summary>
        /// Whether this turn has had a roll. The count refills to the maximum only when a turn starts and drops by one
        /// per roll; GameManager.TopValues cannot say, because it is empty while the dice are still moving.
        /// </summary>
        public static bool HasRolledThisTurn(int rerollsRemaining, int maxRerolls) => rerollsRemaining < maxRerolls;

        public static string CardsHintKey(bool cardsOpen)
            => cardsOpen ? "ui.duel.hint.toggle_cards" : "ui.duel.hint.show_cards";

        void Awake() => rollButton.onClick.AddListener(() => GameManager.Instance?.RollDice());

        void Update()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;

            bool hasRolled = HasRolledThisTurn(game.RerollsRemaining, game.MaxRerollsPerTurn);
            bool canRoll = game.CanRollDice && CanRoll(game.Phase, game.RerollsRemaining, hasRolled);
            var ui = UIManager.Instance;
            bool cardsOpen = ui != null && ui.IsPanelOpen(UIPanelType.YACHT_PANEL)
                && ui.IsPanelOpen(UIPanelType.OPPONENT_SCORE_PANEL);

            if (game.RerollsRemaining == _rerolls && game.MaxRerollsPerTurn == _max && hasRolled == _hasRolled
                && canRoll == _canRoll && cardsOpen == _cardsOpen && _language == Localization.Language)
                return;
            Show(game.RerollsRemaining, game.MaxRerollsPerTurn, hasRolled, canRoll, cardsOpen);
        }

        public void Show(int rerollsRemaining, int maxRerolls, bool hasRolledThisTurn, bool canRoll, bool cardsOpen)
        {
            _rerolls = rerollsRemaining;
            _max = maxRerolls;
            _hasRolled = hasRolledThisTurn;
            _canRoll = canRoll;
            _cardsOpen = cardsOpen;
            _language = Localization.Language;

            rerollIcons.SetCount(rerollsRemaining, maxRerolls);
            rerollsLabel.text = Localization.Get("ui.duel.rerolls_left",
                Mathf.Max(0, rerollsRemaining).ToString(CultureInfo.InvariantCulture));
            rollLabel.text = Localization.Get(RollLabelKey(hasRolledThisTurn));
            rollButton.interactable = canRoll;
            hintLabel.text = Localization.Get(CardsHintKey(cardsOpen));
        }
    }
}
