using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DieDiceDie.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DieDiceDie.Dialogue
{
    /// <summary>
    /// Null's dialogue card (Resources/UI/Panel/DialoguePanel), an overlay panel UIManager opens while a line, a
    /// reaction or the tutorial is on screen. The static calls are the API; layouts per mode stay in code.
    /// A blocking line steps on with any key (Escape stays the settings key) or a click that does not land on a
    /// button; the language switch is in the settings panel.
    /// </summary>
    public sealed class GameMasterDialogue : BasePanel
    {
        static GameMasterDialogue _view;
        static float _textScale = 1f;
        static Sprite _popupSprite;

        public static bool ReactionsEnabled { get; set; } = true;
        public static float TextScale
        {
            get => _textScale;
            set => _textScale = float.IsNaN(value) ? 1f : Mathf.Clamp(value, 0.8f, 1.35f);
        }

        public static bool IsBlocking => _view != null && _view._blocking;

        bool _blocking;
        bool _tutorial;
        Vector2Int _tutorialViewSize;
        string _eventId;
        int _lineCount;
        int _lineIndex;
        int _lineShownFrame = -1;
        bool _wasInputPaused;
        float _reactionEnds;
        Action _onComplete;
        [SerializeField] RectTransform _card;
        [SerializeField] TMP_Text _speaker;
        [SerializeField] TMP_Text _line;
        [SerializeField] Button _advance;
        [SerializeField] TMP_Text _advanceLabel;
        [SerializeField] CanvasGroup _lineEndIndicator;

        public override UIPanelType TypeOfPanel => UIPanelType.DIALOGUE_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;
        public override UIPanelLayer Layer => UIPanelLayer.Overlay;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _view = null;
            _popupSprite = null;
            _textScale = 1f;
            ReactionsEnabled = true;
        }

        public static bool TryPlay(string eventId, Action onComplete = null)
            => TryShow(eventId, true, onComplete);

        public static bool TryReact(string eventId) => ReactionsEnabled
            && (_view == null || !_view._tutorial) && TryShow(eventId, false, null);

        public static bool HasEvent(string eventId) =>
            !string.IsNullOrEmpty(eventId) && Localization.Has(LineKey(eventId, 1));

        public static string GetEventText(string eventId)
        {
            if (!HasEvent(eventId))
                return string.Empty;
            var lines = new List<string>();
            for (int n = 1; Localization.Has(LineKey(eventId, n)); n++)
                lines.Add(Localization.Get(LineKey(eventId, n)));
            return string.Join("\n", lines);
        }

        public static void ShowTutorial()
        {
            var game = GameManager.Instance;
            if (game == null || !game.TutorialActive || IsBlocking || !EnsureView())
                return;

            _view._tutorial = true;
            _view._blocking = false;
            _view._eventId = null;
            _view._lineCount = 0;
            _view._onComplete = null;
            _view.SetLinePresentation(false);
            Layout(_view._card, new Vector2(0.15f, 0.14f), new Vector2(0.85f, 0.365f));
            _view._card.GetComponent<Image>().raycastTarget = false;
            _view._advance.gameObject.SetActive(true);
            _view.ShowCard();
            _view.ApplyTheme();
            _view.ShowLine();
        }

        public static void HideTutorial()
        {
            if (_view == null || !_view._tutorial)
                return;
            _view._tutorial = false;
            _view.HideCard();
        }

        public static void RefreshAppearance()
        {
            if (_view == null || _view._card == null)
                return;
            if (!ReactionsEnabled && !_view._blocking && !_view._tutorial)
            {
                _view.HideCard();
                return;
            }
            _view.ApplyTheme();
            // A finished dialogue has stepped past its last line; there is nothing left to redraw.
            if (_view._tutorial || (_view._lineCount > 0 && _view._lineIndex < _view._lineCount))
                _view.ShowLine();
        }

        static bool TryShow(string eventId, bool block, Action onComplete)
        {
            if (IsBlocking || string.IsNullOrWhiteSpace(eventId))
                return false;
            int lineCount = 0;
            while (Localization.Has(LineKey(eventId, lineCount + 1)))
                lineCount++;
            if (lineCount == 0)
                return false;

            if (!EnsureView())
                return false;

            _view.Open(eventId, lineCount, block, onComplete);
            return true;
        }

        static string LineKey(string eventId, int line) => $"dlg.{eventId}.{line}";

        static bool EnsureView()
        {
            if (_view == null)
            {
                if (GameObject.Find("UI Canvas") == null)
                    return false;
                _view = UIManager.Instance.GetPanel(UIPanelType.DIALOGUE_PANEL) as GameMasterDialogue;
            }

            return _view != null;
        }

        public override void OnEnter(params object[] datas) => gameObject.SetActive(true);

        public override void OnExit()
        {
            SetLinePresentation(false);
            gameObject.SetActive(false);
        }

        public override void OnClose() => HideCard();

        // The panel is open exactly while the card shows; UIManager puts it above the other overlay panels.
        void ShowCard()
        {
            if (UIManager.Instance.IsPanelOpen(TypeOfPanel))
                transform.SetAsLastSibling();
            else
                UIManager.Instance.PushPanel(TypeOfPanel);
            _card.gameObject.SetActive(true);
        }

        void HideCard()
        {
            SetLinePresentation(false);
            _card.gameObject.SetActive(false);
            if (UIManager.Instance.IsPanelOpen(TypeOfPanel))
                UIManager.Instance.ClosePanel(TypeOfPanel);
        }

        void Awake()
        {
            _advance.onClick.AddListener(Advance);
        }

        void Update()
        {
            if (InputPaused)
            {
                _wasInputPaused = true;
                _reactionEnds += Time.unscaledDeltaTime;
                return;
            }
            if (_wasInputPaused)
            {
                _wasInputPaused = false;
                _lineShownFrame = Time.frameCount;
            }
            if (_tutorial)
            {
                if (GameManager.Instance == null || !GameManager.Instance.TutorialActive)
                    HideTutorial();
                else if (_tutorialViewSize != new Vector2Int(Screen.width, Screen.height))
                    ShowLine();
                return;
            }
            if (_blocking && AdvancePressed())
                Advance();
            if (!_blocking && _card.gameObject.activeSelf && Time.unscaledTime >= _reactionEnds)
                HideCard();
        }

        void OnEnable()
        {
            if (_view == null)
                _view = this;
            CasinoTheme.Changed += ApplyTheme;
            Localization.Changed += RefreshAppearance;
        }

        void OnDisable()
        {
            SetLinePresentation(false);
            CasinoTheme.Changed -= ApplyTheme;
            Localization.Changed -= RefreshAppearance;
        }

        void ApplyTheme()
        {
            if (_card == null)
                return;
            CasinoTheme.Apply(_card);
            bool popup = !_blocking && !_tutorial;
            var background = _card.GetComponent<Image>();
            Sprite dialoguePanel = CasinoArt.DialoguePanel;
            if (popup)
            {
                if (_popupSprite == null)
                    _popupSprite = Resources.Load<Sprite>("UI/Art/Toon/brush-popup");
                background.sprite = _popupSprite;
                background.type = Image.Type.Simple;
                background.color = _popupSprite != null ? new Color(1f, 1f, 1f, 0.86f)
                    : new Color(0.07f, 0.025f, 0.035f, 0.86f);
            }
            else if (dialoguePanel != null)
            {
                background.sprite = dialoguePanel;
                background.type = Image.Type.Simple;
                background.color = Color.white;
            }
            var outline = _card.GetComponent<Outline>();
            if (outline != null)
                outline.enabled = !popup && dialoguePanel == null;
            if (_line != null)
            {
                Layout(_line.rectTransform, popup ? new Vector2(0.12f, 0.22f) : new Vector2(0.065f, 0.21f),
                    popup ? new Vector2(0.88f, 0.59f) : new Vector2(0.935f, 0.77f));
                _line.color = popup || dialoguePanel != null ? CasinoTheme.Text
                    : CasinoTheme.Current == CasinoStyle.Contract ? CasinoTheme.Ink : CasinoTheme.Text;
            }
            if (_speaker != null)
            {
                Layout(_speaker.rectTransform, popup ? new Vector2(0.12f, 0.60f) : new Vector2(0.065f, 0.80f),
                    popup ? new Vector2(0.88f, 0.82f) : new Vector2(0.25f, 0.97f));
                _speaker.alignment = popup ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
                _speaker.color = popup ? CasinoTheme.Gold : dialoguePanel != null ? CasinoTheme.Text
                    : CasinoTheme.Current == CasinoStyle.Contract ? CasinoTheme.Crimson : CasinoTheme.Gold;
            }
            ConfigureAdvance();
        }

        void ConfigureAdvance()
        {
            if (_advance == null || _advanceLabel == null)
                return;

            _advance.gameObject.SetActive(_tutorial);
            if (!_tutorial)
                return;

            var image = (Image)_advance.targetGraphic;
            _advanceLabel.gameObject.SetActive(true);
            image.preserveAspect = false;
            Layout((RectTransform)_advance.transform, new Vector2(0.73f, 0.025f), new Vector2(0.96f, 0.15f));
            CasinoTheme.ApplyButton(_advance);
        }

        void SetLinePresentation(bool visible)
        {
            if (_lineEndIndicator != null)
            {
                _lineEndIndicator.interactable = false;
                _lineEndIndicator.blocksRaycasts = false;
                _lineEndIndicator.gameObject.SetActive(visible);
            }
        }

        // Any key but Escape (which opens the settings), or a mouse/touch press that is not on a button such as the
        // settings or menu button.
        static bool AdvancePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame && !keyboard.escapeKey.wasPressedThisFrame)
                return true;
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                return !PointerOnButton(mouse.position.ReadValue());
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                return !PointerOnButton(touch.primaryTouch.position.ReadValue());
            return false;
#else
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
                return !PointerOnButton(Input.mousePosition);
            return Input.anyKeyDown && !Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        static readonly List<RaycastResult> PointerHits = new();

        static bool PointerOnButton(Vector2 screenPosition)
        {
            var events = EventSystem.current;
            if (events == null)
                return false;
            PointerHits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = screenPosition }, PointerHits);
            return PointerHits.Count > 0 && PointerHits[0].gameObject.GetComponentInParent<Selectable>() != null;
        }

        static bool InputPaused => (GameManager.Instance != null && GameManager.Instance.IsUiPaused)
            || (UIManager.TryGetInstance(out var manager)
                && (manager.IsPanelOpen(UIPanelType.SETTINGS_PANEL)
                    || manager.IsPanelOpen(UIPanelType.RETURN_TO_MENU_PANEL)));

        bool CanAdvanceLine => _blocking && !_tutorial && !_wasInputPaused && _card.gameObject.activeInHierarchy
            && Time.frameCount > _lineShownFrame
            && !InputPaused;

        void Open(string eventId, int lineCount, bool block, Action onComplete)
        {
            _eventId = eventId;
            _lineCount = lineCount;
            _tutorial = false;
            _lineIndex = 0;
            _blocking = block;
            _onComplete = onComplete;
            _reactionEnds = Time.unscaledTime + 2.6f;
            SetLinePresentation(false);
            Layout(_card, block ? new Vector2(0.12f, 0.08f) : new Vector2(0.32f, 0.74f),
                block ? new Vector2(0.88f, 0.40f) : new Vector2(0.68f, 0.92f));
            _card.GetComponent<Image>().raycastTarget = block;
            _advance.gameObject.SetActive(false);
            ShowCard();
            ApplyTheme();
            ShowLine();
        }

        void ShowLine()
        {
            if (_tutorial)
            {
                ShowTutorialLine();
                return;
            }
            _speaker.fontStyle = FontStyles.Normal;
            _speaker.fontSizeMin = 15f;
            _speaker.fontSizeMax = 28f;
            _line.font = CasinoTheme.Font;
            _speaker.font = CasinoTheme.TitleFont;
            _speaker.text = "Null";
            _line.text = Localization.Get(LineKey(_eventId, _lineIndex + 1));
            _line.fontSizeMax = (_blocking ? 34f : 26f) * TextScale;
            _line.fontSizeMin = (_blocking ? 24f : 15f) * TextScale;
            _lineShownFrame = Time.frameCount;
            SetLinePresentation(_blocking);
        }

        void Advance()
        {
            if (InputPaused)
                return;
            if (_tutorial)
            {
                GameManager.Instance?.ToggleTutorial();
                return;
            }
            if (!CanAdvanceLine)
                return;
            if (++_lineIndex < _lineCount)
            {
                ShowLine();
                return;
            }

            var complete = _onComplete;
            _onComplete = null;
            _blocking = false;
            HideCard();
            complete?.Invoke();
        }

        void ShowTutorialLine()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;

            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1920f, Screen.height / 1080f), 0.8f, 1.5f);
            _tutorialViewSize = new Vector2Int(Screen.width, Screen.height);
            _line.font = _advanceLabel.font = CasinoTheme.Font;
            _speaker.font = CasinoTheme.TitleFont;
            _speaker.text = Localization.Get("ui.dialogue.tutorial_title");
            _speaker.fontSizeMin = 24f * scale;
            _speaker.fontSizeMax = 30f * scale;
            _speaker.fontStyle = FontStyles.Bold;
            _line.text = game.TutorialInstruction;
            _line.fontSizeMin = 30f * TextScale * scale;
            _line.fontSizeMax = 36f * TextScale * scale;
            _line.color = CasinoArt.DialoguePanel != null ? CasinoTheme.Text
                : CasinoTheme.Current == CasinoStyle.Contract ? CasinoTheme.Ink : CasinoTheme.Text;
            _advanceLabel.text = Localization.Get(game.TutorialComplete ? "ui.dialogue.start_duel" : "ui.dialogue.skip");
            _advanceLabel.fontSizeMin = 15f * scale;
            _advanceLabel.fontSizeMax = 22f * scale;
        }

        static void Layout(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
