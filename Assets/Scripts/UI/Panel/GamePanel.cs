using TMPro;
using UnityEngine;

namespace DieDiceDie
{
    public class GamePanel : BasePanel
    {
        public override UIPanelType TypeOfPanel => UIPanelType.GAME_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.PANEL;

        [SerializeField] TMP_Text totalGamePointNumText;
        [SerializeField] TMP_Text rerollNumText;
        [SerializeField] TMP_Text turnNumText;

        public override void OnEnter(params object[] datas)
        {
            base.OnEnter(datas);
            gameObject.SetActive(true);
            Refresh();
        }

        public override void OnExit()
        {
            gameObject.SetActive(false);
        }

        void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TotalGamePointChanged += RefreshTotalGamePoint;
                GameManager.Instance.RerollsChanged += RefreshRerolls;
            }

            EventManager.Instance.AddListener(GameProgressEventType.DICE_ROLLED, Refresh);
            EventManager.Instance.AddListener(GameProgressEventType.TURN_ENDED, Refresh);
            EventManager.Instance.AddListener(GameProgressEventType.GAME_RESTARTED, Refresh);
            EventManager.Instance.AddListener(GameProgressEventType.LOOP_ENDED, Refresh);
            Refresh();
        }

        void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TotalGamePointChanged -= RefreshTotalGamePoint;
                GameManager.Instance.RerollsChanged -= RefreshRerolls;
            }

            if (!EventManager.HasInstance)
                return;

            EventManager.Instance.RemoveListener(GameProgressEventType.DICE_ROLLED, Refresh);
            EventManager.Instance.RemoveListener(GameProgressEventType.TURN_ENDED, Refresh);
            EventManager.Instance.RemoveListener(GameProgressEventType.GAME_RESTARTED, Refresh);
            EventManager.Instance.RemoveListener(GameProgressEventType.LOOP_ENDED, Refresh);
        }

        public void Refresh()
        {
            if (GameManager.Instance == null)
                return;

            RefreshTotalGamePoint();
            RefreshRerolls();

            if (turnNumText != null)
                turnNumText.text = GameManager.Instance.CurrentTurn.ToString();
        }

        void RefreshRerolls()
        {
            if (rerollNumText == null || GameManager.Instance == null)
                return;

            rerollNumText.text = GameManager.Instance.RerollsRemaining.ToString();
        }

        void RefreshTotalGamePoint()
        {
            if (totalGamePointNumText == null || GameManager.Instance == null)
                return;

            totalGamePointNumText.text = GameManager.Instance.TotalGamePoint.ToString();
        }
    }
}
