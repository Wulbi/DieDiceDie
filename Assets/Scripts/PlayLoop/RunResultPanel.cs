using System;
using System.Collections;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.PlayLoop
{
    /// <summary>
    /// The run end screen, built in code like the settings shell and the dialogue card: a full-screen tint that
    /// darkens over about a second (red for a loss, gold for a cleared run), then a card with the run's values,
    /// Null's line and a "start new run" button. It draws above the duel HUD and both scorecards and below the
    /// settings button (<see cref="CasinoShell"/>). From the fade until <see cref="Hide"/> the panel UI under
    /// PanelRoot is hidden the same way <see cref="DialogueStage"/> hides it. The play loop director opens and
    /// closes it.
    /// </summary>
    public sealed class RunResultPanel : MonoBehaviour
    {
        // UI Canvas content is sorting order 0, CasinoShell's overlay (settings) is 100.
        const int SortingOrder = 50;
        const float DimAlpha = 0.75f;
        static readonly Color LossTint = new Color(0.32f, 0.015f, 0.03f);
        static readonly Color ClearTint = new Color(0.42f, 0.29f, 0.05f);
        // CasinoTheme.Gold is too light on the cream paper card (Contract style); this darker gold reads on it.
        static readonly Color PaperGold = new Color(0.48f, 0.31f, 0.06f);

        RectTransform _view;
        Image _dim;
        RectTransform _card;
        TMP_Text _title;
        TMP_Text _reached;
        TMP_Text _thisDuel;
        TMP_Text _total;
        TMP_Text _nullLine;
        TMP_Text _newRunLabel;
        RunResultSummary _summary;
        Action _onNewRun;
        bool _listening;

        CanvasGroup _hudGroup;
        float _hudAlphaBefore;
        bool _hudInteractableBefore;
        bool _hudBlocksRaycastsBefore;

        /// <summary>Builds the panel under the scene's UI Canvas; null when there is none.</summary>
        public static RunResultPanel Create()
        {
            var canvas = GameObject.Find("UI Canvas");
            if (canvas == null)
                return null;
            var host = CasinoUI.Rect("Run Result", canvas.transform, Vector2.zero, Vector2.one);
            return host.gameObject.AddComponent<RunResultPanel>();
        }

        void Awake()
        {
            var overlay = gameObject.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = SortingOrder;
            gameObject.AddComponent<GraphicRaycaster>();

            _view = CasinoUI.Rect("View", transform, Vector2.zero, Vector2.one);
            _dim = CasinoUI.Rect("Dim", _view, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            _dim.raycastTarget = true;

            _card = CasinoUI.Panel("Run Result Card", _view, new Vector2(0.30f, 0.15f), new Vector2(0.70f, 0.85f));
            _title = CasinoUI.Label("Run Result Title", _card, new Vector2(0.08f, 0.80f), new Vector2(0.92f, 0.95f),
                string.Empty, 64f, null, TextAlignmentOptions.Center);
            _title.font = CasinoTheme.TitleFont;
            _reached = CasinoUI.Label("Reached", _card, new Vector2(0.12f, 0.67f), new Vector2(0.88f, 0.75f),
                string.Empty, 30f);
            _thisDuel = CasinoUI.Label("This Duel", _card, new Vector2(0.12f, 0.58f), new Vector2(0.88f, 0.66f),
                string.Empty, 30f);
            _total = CasinoUI.Label("Total", _card, new Vector2(0.12f, 0.49f), new Vector2(0.88f, 0.57f),
                string.Empty, 30f);
            _nullLine = CasinoUI.Label("Null Line", _card, new Vector2(0.12f, 0.21f), new Vector2(0.88f, 0.45f),
                string.Empty, 26f, null, TextAlignmentOptions.TopLeft);
            _nullLine.richText = false;

            var newRun = CasinoUI.Button("New Run", _card, new Vector2(0.30f, 0.05f), new Vector2(0.70f, 0.15f),
                string.Empty, OnNewRunClicked);
            _newRunLabel = newRun.GetComponentInChildren<TMP_Text>();

            _view.gameObject.SetActive(false);
        }

        void OnDisable() => StopListening();

        /// <summary>
        /// Hides the panel UI and darkens the screen from clear to the run end tint over
        /// <paramref name="seconds"/> of scaled time (the settings pause holds it).
        /// </summary>
        public IEnumerator FadeIn(bool cleared, float seconds)
        {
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
        }

        void Redraw()
        {
            _title.text = RunResultText.Title(_summary);
            _title.color = !_summary.Cleared ? CasinoTheme.Crimson
                : CasinoTheme.Current == CasinoStyle.Contract ? PaperGold : CasinoTheme.Gold;
            _reached.text = RunResultText.Reached(_summary);
            _thisDuel.text = RunResultText.ThisDuel(_summary);
            _total.text = RunResultText.Total(_summary);
            _nullLine.text = RunResultText.NullLine(_summary);
            _newRunLabel.text = Localization.Get("ui.run_result.new_run");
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
