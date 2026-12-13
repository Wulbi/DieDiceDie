using System;
using System.Collections;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.PlayLoop
{
    /// <summary>
    /// The run end screen (Resources/UI/Panel/RunResultPanel), an overlay panel: a full-screen tint that
    /// darkens over about a second (red for a loss, gold for a cleared run), then a paper sheet: the verdict, one pip
    /// per duel of the run, this duel's two scores side by side ("나 107 / Null 127", the loser's number soft), the
    /// run total, Null's line and a "start new run" button. It draws above the duel HUD and both scorecards and below the
    /// settings button (<see cref="CasinoShell"/>); its prefab's canvas sorts it there. From the fade until <see cref="Hide"/> the panel UI under
    /// PanelRoot is hidden the same way <see cref="DialogueStage"/> hides it. The play loop director opens and
    /// closes it.
    /// </summary>
    public sealed class RunResultPanel : BasePanel
    {
        // The prefab's canvas sorts at 50: UI Canvas content is 0, the settings button and window are 100 and up.
        const float DimAlpha = 0.75f;
        static readonly Color LossTint = new Color(0.32f, 0.015f, 0.03f);
        static readonly Color ClearTint = new Color(0.42f, 0.29f, 0.05f);

        [SerializeField] RectTransform _view;
        [SerializeField] Image _dim;
        [SerializeField] RectTransform _card;
        [SerializeField] TMP_Text _title;
        [Tooltip("One per duel, left to right; each has its number as a child label.")]
        [SerializeField] Image[] _pips;
        [SerializeField] TMP_Text _reached;
        [SerializeField] TMP_Text _myName;
        [SerializeField] TMP_Text _myScore;
        [SerializeField] TMP_Text _nullScore;
        [SerializeField] TMP_Text _total;
        [SerializeField] TMP_Text _nullName;
        [SerializeField] TMP_Text _nullLine;
        [SerializeField] Button _newRun;
        [SerializeField] TMP_Text _newRunLabel;
        RunResultSummary _summary;
        Action _onNewRun;
        bool _listening;

        CanvasGroup _hudGroup;
        float _hudAlphaBefore;
        bool _hudInteractableBefore;
        bool _hudBlocksRaycastsBefore;

        public override UIPanelType TypeOfPanel => UIPanelType.RUN_RESULT_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;
        public override UIPanelLayer Layer => UIPanelLayer.Overlay;

        /// <summary>The panel from UIManager (not yet open); null when the scene has no UI Canvas.</summary>
        public static RunResultPanel Create()
        {
            if (GameObject.Find("UI Canvas") == null)
                return null;
            return UIManager.Instance.GetPanel(UIPanelType.RUN_RESULT_PANEL) as RunResultPanel;
        }

        void Awake()
        {
            _newRun.onClick.AddListener(OnNewRunClicked);
            CasinoTheme.ApplyFonts(transform);
        }

        public override void OnEnter(params object[] datas) => gameObject.SetActive(true);

        public override void OnExit() => gameObject.SetActive(false);

        public override void OnClose() => Hide();

        void Open()
        {
            if (!UIManager.Instance.IsPanelOpen(TypeOfPanel))
                UIManager.Instance.PushPanel(TypeOfPanel);
        }

        void OnDisable() => StopListening();

        /// <summary>
        /// Hides the panel UI and darkens the screen from clear to the run end tint over
        /// <paramref name="seconds"/> of scaled time (the settings pause holds it).
        /// </summary>
        public IEnumerator FadeIn(bool cleared, float seconds)
        {
            Open();
            HideHud();
            _card.gameObject.SetActive(false);
            _view.gameObject.SetActive(true);
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.deltaTime)
            {
                SetDim(cleared, DimAlpha * Mathf.Clamp01(elapsed / seconds));
                yield return null;
            }
            SetDim(cleared, DimAlpha);
        }

        /// <summary>Shows the result card over the darkened screen; <paramref name="onNewRun"/> runs once on the button.</summary>
        public void Show(RunResultSummary s, Action onNewRun)
        {
            _summary = s;
            _onNewRun = onNewRun;
            Open();
            HideHud();
            SetDim(s.Cleared, DimAlpha);
            _view.gameObject.SetActive(true);
            _card.gameObject.SetActive(true);
            if (!_listening)
            {
                Localization.Changed += Redraw;
                _listening = true;
            }
            Redraw();
        }

        public void Hide()
        {
            StopListening();
            _onNewRun = null;
            if (_view != null)
                _view.gameObject.SetActive(false);
            RestoreHud();
            if (UIManager.Instance.IsPanelOpen(TypeOfPanel))
                UIManager.Instance.ClosePanel(TypeOfPanel);
        }

        void Redraw() => Draw(_summary);

        /// <summary>Writes <paramref name="s"/> onto the sheet in the current language.</summary>
        internal void Draw(RunResultSummary s)
        {
            _title.text = RunResultText.Title(s);
            _title.color = s.Cleared ? CasinoTheme.GoldDark : CasinoTheme.Crimson;

            PipState[] states = RunPips.For(s.ReachedDuel, s.DuelCount, s.Cleared);
            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i].gameObject.SetActive(i < states.Length);
                if (i < states.Length)
                    PaintPip(_pips[i], states[i]);
            }
            _reached.text = RunResultText.Reached(s);

            _myName.text = Localization.Get("ui.duel.you");
            _myScore.text = RunResultText.Score(s.PlayerTotal);
            _nullScore.text = RunResultText.Score(s.OpponentTotal);
            // The loser's number steps back; a tie leaves both in ink.
            _myScore.color = RunResultText.PlayerLost(s.PlayerTotal, s.OpponentTotal) ? CasinoTheme.InkSoft : CasinoTheme.Ink;
            _nullScore.color = RunResultText.PlayerLost(s.OpponentTotal, s.PlayerTotal) ? CasinoTheme.InkSoft : CasinoTheme.Ink;
            _total.text = RunResultText.Score(s.TotalGamePoint);

            string line = RunResultText.NullLine(s);
            _nullLine.text = line;
            _nullName.gameObject.SetActive(line.Length > 0);
            _newRunLabel.text = Localization.Get("ui.run_result.new_run");
        }

        // Won: an ink disc. Lost: a crimson disc. Not reached: an ink ring.
        static void PaintPip(Image pip, PipState state)
        {
            pip.sprite = CasinoTheme.Sprite(state == PipState.Ahead ? "step-ring" : "step-dot");
            pip.color = state == PipState.Lost ? CasinoTheme.Crimson : CasinoTheme.Ink;
            var number = pip.GetComponentInChildren<TMP_Text>(true);
            if (number != null)
                number.color = state == PipState.Won ? CasinoTheme.Paper
                    : state == PipState.Lost ? CasinoTheme.Text
                    : CasinoTheme.InkSoft;
        }

        void OnNewRunClicked()
        {
            var onNewRun = _onNewRun;
            _onNewRun = null;
            onNewRun?.Invoke();
        }

        void SetDim(bool cleared, float alpha)
        {
            var tint = cleared ? ClearTint : LossTint;
            _dim.color = new Color(tint.r, tint.g, tint.b, alpha);
        }

        void StopListening()
        {
            if (!_listening)
                return;
            Localization.Changed -= Redraw;
            _listening = false;
        }

        // Same CanvasGroup on PanelRoot as DialogueStage: the panels keep their open state, only their drawing
        // and input stop, and Hide puts the previous values back.
        void HideHud()
        {
            if (_hudGroup != null)
                return;
            var canvas = GameObject.Find("UI Canvas");
            var root = canvas != null ? canvas.transform.Find("PanelRoot") : null;
            if (root == null)
            {
                Debug.LogWarning("[RunResultPanel] Panel root not found; the HUD stays visible.", this);
                return;
            }
            _hudGroup = root.GetComponent<CanvasGroup>();
            if (_hudGroup == null)
                _hudGroup = root.gameObject.AddComponent<CanvasGroup>();
            _hudAlphaBefore = _hudGroup.alpha;
            _hudInteractableBefore = _hudGroup.interactable;
            _hudBlocksRaycastsBefore = _hudGroup.blocksRaycasts;
            _hudGroup.alpha = 0f;
            _hudGroup.interactable = false;
            _hudGroup.blocksRaycasts = false;
        }

        void RestoreHud()
        {
            if (_hudGroup == null)
                return;
            _hudGroup.alpha = _hudAlphaBefore;
            _hudGroup.interactable = _hudInteractableBefore;
            _hudGroup.blocksRaycasts = _hudBlocksRaycastsBefore;
            _hudGroup = null;
        }
    }
}
