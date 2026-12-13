using TMPro;
using UnityEngine;

namespace DieDiceDie.UI
{
    /// <summary>
    /// On each scorecard: shows the red "내 차례" / "Null 차례" stamp while that card plays and dims the whole card to
    /// 84% while the other one plays. No gold outline: the ledger paper has no gold on it.
    /// </summary>
    public sealed class ScorecardTurnView : MonoBehaviour
    {
        const float WaitingAlpha = 0.84f;

        [SerializeField] bool isPlayerCard;
        [SerializeField] GameObject stamp;
        [SerializeField] TMP_Text stampLabel;
        [SerializeField] CanvasGroup group;

        void OnEnable() => Refresh();

        void Update() => Refresh();

        void Refresh()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;
            // The practice round has no opponent and no turns to mark.
            bool duel = game.HasStarted && !game.TutorialActive;
            Show(duel && ScorecardTurn.IsActive(isPlayerCard, game.Phase),
                duel && ScorecardTurn.IsWaiting(isPlayerCard, game.Phase));
        }

        public void Show(bool active, bool waiting)
        {
            if (stamp.activeSelf != active)
                stamp.SetActive(active);
            if (active)
                stampLabel.text = Localization.Get(isPlayerCard ? "ui.duel.turn.mine" : "ui.duel.turn.null");
            group.alpha = waiting ? WaitingAlpha : 1f;
        }
    }
}
