using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DieDiceDie.UI;

namespace DieDiceDie.Dialogue
{
    /// <summary>
    /// Null's dialogue card (Resources/UI/Panel/DialoguePanel), an overlay panel UIManager opens while a line, a
    /// reaction or the tutorial is on screen. The static calls are the API; layouts per mode stay in code.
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
        float _reactionEnds;
        Action _onComplete;
        [SerializeField] RectTransform _card;
        [SerializeField] TMP_Text _speaker;
        [SerializeField] TMP_Text _line;
        [SerializeField] Button _advance;
        [SerializeField] TMP_Text _advanceLabel;
        [SerializeField] Button _languageToggle;
        [SerializeField] TMP_Text _languageLabel;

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
            Layout(_view._card, new Vector2(0.15f, 0.14f), new Vector2(0.85f, 0.365f));
            _view._card.GetComponent<Image>().raycastTarget = false;
            _view._advance.gameObject.SetActive(true);
            _view._languageToggle.gameObject.SetActive(true);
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

        public override void OnExit() => gameObject.SetActive(false);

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
            _card.gameObject.SetActive(false);
            if (UIManager.Instance.IsPanelOpen(TypeOfPanel))
                UIManager.Instance.ClosePanel(TypeOfPanel);
        }

        void Awake()
        {
            _advance.onClick.AddListener(Advance);
            _languageToggle.onClick.AddListener(CasinoShell.ToggleSavedLanguage);
        }

        void Update()
        {
            if (_tutorial)
            {
                if (GameManager.Instance == null || !GameManager.Instance.TutorialActive)
                    HideTutorial();
                else if (_tutorialViewSize != new Vector2Int(Screen.width, Screen.height))
                    ShowLine();
                return;
            }
            if (GameManager.Instance != null && GameManager.Instance.IsUiPaused)
            {
                _reactionEnds += Time.unscaledDeltaTime;
                return;
            }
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
            if (_languageToggle != null)
                Layout((RectTransform)_languageToggle.transform, new Vector2(0.035f, 0.025f), new Vector2(0.13f, 0.15f));
            ConfigureAdvance();
        }

        void ConfigureAdvance()
        {
            if (_advance == null || _advanceLabel == null)
                return;

            var image = (Image)_advance.targetGraphic;
            Sprite icon = CasinoArt.DialogueAdvance;
            bool dieIndicator = !_tutorial && icon != null;
            _advanceLabel.gameObject.SetActive(!dieIndicator);
            image.preserveAspect = dieIndicator;
            if (dieIndicator)
            {
                Layout((RectTransform)_advance.transform, new Vector2(0.92f, 0.015f), new Vector2(0.98f, 0.18f));
                image.sprite = icon;
                image.type = Image.Type.Simple;
                image.color = Color.white;
                var colors = _advance.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = colors.selectedColor = new Color(1f, 0.94f, 0.75f);
                colors.pressedColor = new Color(0.80f, 0.72f, 0.56f);
                colors.disabledColor = new Color(1f, 1f, 1f, 0.4f);
                _advance.colors = colors;
            }
            else
            {
                Layout((RectTransform)_advance.transform, new Vector2(0.73f, 0.025f), new Vector2(0.96f, 0.15f));
                CasinoTheme.ApplyButton(_advance);
            }
        }

        void Open(string eventId, int lineCount, bool block, Action onComplete)
        {
            _eventId = eventId;
            _lineCount = lineCount;
            _tutorial = false;
            _lineIndex = 0;
            _blocking = block;
            _onComplete = onComplete;
            _reactionEnds = Time.unscaledTime + 2.6f;
            Layout(_card, block ? new Vector2(0.12f, 0.08f) : new Vector2(0.32f, 0.74f),
                block ? new Vector2(0.88f, 0.40f) : new Vector2(0.68f, 0.92f));
            _card.GetComponent<Image>().raycastTarget = block;
            _advance.gameObject.SetActive(block);
            _languageToggle.gameObject.SetActive(block);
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
            _advanceLabel.fontSizeMin = 15f;
            _advanceLabel.fontSizeMax = 22f;
            bool korean = Localization.Language == Localization.Korean;
            _line.font = _advanceLabel.font = _languageLabel.font = CasinoTheme.Font;
            _speaker.font = CasinoTheme.TitleFont;
            _languageLabel.text = korean ? "EN" : "한국어";
            _speaker.text = "Null";
            _line.text = Localization.Get(LineKey(_eventId, _lineIndex + 1));
            _line.fontSizeMax = (_blocking ? 34f : 26f) * TextScale;
            _line.fontSizeMin = (_blocking ? 24f : 15f) * TextScale;
            bool lastLine = _lineIndex == _lineCount - 1;
            _advanceLabel.text = Localization.Get(lastLine ? "ui.dialogue.close" : "ui.dialogue.next");
        }

        void Advance()
        {
            if (_tutorial)
            {
                GameManager.Instance?.ToggleTutorial();
                return;
            }
            if (!_blocking)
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

            bool korean = Localization.Language == Localization.Korean;
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1920f, Screen.height / 1080f), 0.8f, 1.5f);
            _tutorialViewSize = new Vector2Int(Screen.width, Screen.height);
            _line.font = _advanceLabel.font = _languageLabel.font = CasinoTheme.Font;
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
            _languageLabel.text = korean ? "EN" : "한국어";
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
