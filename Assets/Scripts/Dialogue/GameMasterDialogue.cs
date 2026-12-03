using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DieDiceDie.UI;

namespace DieDiceDie.Dialogue
{
    public sealed class GameMasterDialogue : MonoBehaviour
    {
        static GameMasterDialogue _view;
        static Dictionary<string, List<DialogueTable.Line>> _events;
        static bool _loadAttempted;
        static TMP_FontAsset _koreanFont;
        static string _language = "en";
        static float _textScale = 1f;

        public static bool ReactionsEnabled { get; set; } = true;
        public static float TextScale
        {
            get => _textScale;
            set => _textScale = float.IsNaN(value) ? 1f : Mathf.Clamp(value, 0.8f, 1.35f);
        }

        public static string Language
        {
            get => _language;
            set => _language = string.Equals(value, "ko", StringComparison.OrdinalIgnoreCase) ? "ko" : "en";
        }

        public static bool IsBlocking => _view != null && _view._blocking;

        bool _blocking;
        bool _tutorial;
        Vector2Int _tutorialViewSize;
        List<DialogueTable.Line> _lines;
        int _lineIndex;
        float _reactionEnds;
        Action _onComplete;
        RectTransform _card;
        TMP_Text _speaker;
        TMP_Text _line;
        Button _advance;
        TMP_Text _advanceLabel;
        Button _languageToggle;
        TMP_Text _languageLabel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _view = null;
            _events = null;
            _loadAttempted = false;
            _koreanFont = null;
            _language = "en";
            _textScale = 1f;
            ReactionsEnabled = true;
        }

        public static bool TryPlay(string eventId, Action onComplete = null)
            => TryShow(eventId, true, onComplete);

        public static bool TryReact(string eventId) => ReactionsEnabled
            && (_view == null || !_view._tutorial) && TryShow(eventId, false, null);

        public static void ShowTutorial()
        {
            var game = GameManager.Instance;
            if (game == null || !game.TutorialActive || IsBlocking || !EnsureView())
                return;

            _view._tutorial = true;
            _view._blocking = false;
            _view._lines = null;
            _view._onComplete = null;
            Layout(_view._card, new Vector2(0.15f, 0.14f), new Vector2(0.85f, 0.365f));
            _view._card.GetComponent<Image>().raycastTarget = false;
            _view._advance.gameObject.SetActive(true);
            _view._languageToggle.gameObject.SetActive(true);
            _view.transform.SetAsLastSibling();
            _view._card.gameObject.SetActive(true);
            _view.ApplyTheme();
            _view.ShowLine();
        }

        public static void HideTutorial()
        {
            if (_view == null || !_view._tutorial)
                return;
            _view._tutorial = false;
            _view._card.gameObject.SetActive(false);
        }

        public static void RefreshAppearance()
        {
            if (_view == null || _view._card == null)
                return;
            if (!ReactionsEnabled && !_view._blocking && !_view._tutorial)
            {
                _view._card.gameObject.SetActive(false);
                return;
            }
            _view.ApplyTheme();
            if (_view._tutorial || _view._lines != null && _view._lines.Count > 0)
                _view.ShowLine();
        }

        static bool TryShow(string eventId, bool block, Action onComplete)
        {
            if (IsBlocking || string.IsNullOrWhiteSpace(eventId))
                return false;
            if (!_loadAttempted)
            {
                _loadAttempted = true;
                try { _events = DialogueTable.Load(); }
                catch (Exception exception) { Debug.LogError(exception.Message); }
            }
            if (_events == null || !_events.TryGetValue(eventId, out var lines))
                return false;

            if (!EnsureView())
                return false;

            _view.Open(lines, block, onComplete);
            return true;
        }

        static bool EnsureView()
        {
            if (_view == null)
            {
                var canvas = GameObject.Find("UI Canvas");
                if (canvas == null)
                    return false;
                var host = new GameObject("Game Master Dialogue", typeof(RectTransform));
                host.transform.SetParent(canvas.transform, false);
                _view = host.AddComponent<GameMasterDialogue>();
                _view.BuildView();
            }

            return true;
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
                _card.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            if (_view == null)
                _view = this;
            CasinoTheme.Changed += ApplyTheme;
        }
        void OnDisable() => CasinoTheme.Changed -= ApplyTheme;

        void ApplyTheme()
        {
            if (_card == null)
                return;
            CasinoTheme.Apply(_card);
            if (_speaker != null)
                _speaker.color = CasinoTheme.Current == CasinoStyle.Contract ? CasinoTheme.Crimson : CasinoTheme.Gold;
        }

        void Open(List<DialogueTable.Line> lines, bool block, Action onComplete)
        {
            _lines = lines;
            _tutorial = false;
            _lineIndex = 0;
            _blocking = block;
            _onComplete = onComplete;
            _reactionEnds = Time.unscaledTime + 2.6f;
            Layout(_card, block ? new Vector2(0.20f, 0.14f) : new Vector2(0.35f, 0.76f),
                block ? new Vector2(0.80f, 0.33f) : new Vector2(0.65f, 0.91f));
            _card.GetComponent<Image>().raycastTarget = block;
            _advance.gameObject.SetActive(block);
            _languageToggle.gameObject.SetActive(block);
            transform.SetAsLastSibling();
            _card.gameObject.SetActive(true);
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
            bool korean = Language == "ko";
            if ((korean || _blocking) && _koreanFont == null)
            {
                var source = Resources.Load<Font>("Dialogue/NotoSansKR-Regular");
                if (source != null)
                    _koreanFont = CasinoTheme.Font;
            }
            var font = CasinoTheme.Font;
            _line.font = _advanceLabel.font = font;
            _speaker.font = CasinoTheme.TitleFont;
            _languageLabel.font = korean || _koreanFont == null ? TMP_Settings.defaultFontAsset : _koreanFont;
            _languageLabel.text = korean ? "EN" : _koreanFont == null ? "KO" : "한국어";
            bool translated = korean && _koreanFont != null;
            _speaker.text = "Null";
            _line.text = _lines[_lineIndex].Translate(translated ? "ko" : "en");
            _line.fontSizeMax = 26f * TextScale;
            _line.fontSizeMin = 15f * TextScale;
            bool lastLine = _lineIndex == _lines.Count - 1;
            _advanceLabel.text = translated ? (lastLine ? "닫기" : "다음") : (lastLine ? "Close" : "Next");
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
            if (++_lineIndex < _lines.Count)
            {
                ShowLine();
                return;
            }

            var complete = _onComplete;
            _onComplete = null;
            _blocking = false;
            _card.gameObject.SetActive(false);
            complete?.Invoke();
        }

        void ShowTutorialLine()
        {
            var game = GameManager.Instance;
            if (game == null)
                return;

            bool korean = Language == "ko";
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1920f, Screen.height / 1080f), 0.8f, 1.5f);
            _tutorialViewSize = new Vector2Int(Screen.width, Screen.height);
            _line.font = _advanceLabel.font = _languageLabel.font = CasinoTheme.Font;
            _speaker.font = CasinoTheme.TitleFont;
            _speaker.text = korean ? "튜토리얼" : "TUTORIAL";
            _speaker.fontSizeMin = 24f * scale;
            _speaker.fontSizeMax = 30f * scale;
            _speaker.fontStyle = FontStyles.Bold;
            _line.text = game.TutorialInstruction;
            _line.fontSizeMin = 30f * TextScale * scale;
            _line.fontSizeMax = 36f * TextScale * scale;
            _line.color = CasinoTheme.Current == CasinoStyle.Contract ? CasinoTheme.Ink : CasinoTheme.Text;
            _languageLabel.text = korean ? "EN" : "한국어";
            _advanceLabel.text = korean
                ? (game.TutorialComplete ? "본게임 시작" : "연습 건너뛰기")
                : (game.TutorialComplete ? "START DUEL" : "SKIP");
            _advanceLabel.fontSizeMin = 15f * scale;
            _advanceLabel.fontSizeMax = 22f * scale;
        }

        void BuildView()
        {
            Layout((RectTransform)transform, Vector2.zero, Vector2.one);
            _card = MakeRect("Dialogue Card", transform, new Vector2(0.20f, 0.14f), new Vector2(0.80f, 0.33f));
            CasinoTheme.ApplySurface(_card.gameObject.AddComponent<Image>());
            _speaker = MakeLabel("Speaker", _card, new Vector2(0.05f, 0.68f), new Vector2(0.80f, 0.94f), 28f);
            _speaker.color = CasinoTheme.Gold;
            _line = MakeLabel("Line", _card, new Vector2(0.05f, 0.13f), new Vector2(0.80f, 0.67f), 26f);

            var button = MakeRect("Advance", _card, new Vector2(0.82f, 0.12f), new Vector2(0.95f, 0.42f));
            var advanceImage = button.gameObject.AddComponent<Image>();
            _advance = button.gameObject.AddComponent<Button>();
            _advance.targetGraphic = advanceImage;
            CasinoTheme.ApplyButton(_advance);
            _advance.onClick.AddListener(Advance);
            _advanceLabel = MakeLabel("Label", button, Vector2.zero, Vector2.one, 22f);
            _advanceLabel.alignment = TextAlignmentOptions.Center;

            var toggle = MakeRect("Language", _card, new Vector2(0.82f, 0.63f), new Vector2(0.95f, 0.91f));
            var toggleImage = toggle.gameObject.AddComponent<Image>();
            _languageToggle = toggle.gameObject.AddComponent<Button>();
            _languageToggle.targetGraphic = toggleImage;
            CasinoTheme.ApplyButton(_languageToggle);
            _languageToggle.onClick.AddListener(() =>
            {
                Language = Language == "ko" ? "en" : "ko";
                ShowLine();
            });
            _languageLabel = MakeLabel("Label", toggle, Vector2.zero, Vector2.one, 20f);
            _languageLabel.alignment = TextAlignmentOptions.Center;
            ApplyTheme();
        }

        static TMP_Text MakeLabel(string objectName, Transform parent, Vector2 min, Vector2 max, float size)
        {
            var rect = MakeRect(objectName, parent, min, max);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = CasinoTheme.FontFor(objectName);
            label.fontSizeMin = 15f;
            label.fontSizeMax = size;
            label.enableAutoSizing = true;
            label.richText = false;
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.color = CasinoTheme.Text;
            return label;
        }

        static RectTransform MakeRect(string objectName, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(objectName, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            Layout(rect, min, max);
            return rect;
        }

        static void Layout(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
