using DieDiceDie.Dialogue;
using GameLogic.Manager;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DieDiceDie.UI
{
    public sealed class CasinoShell : MonoBehaviour
    {
        const string PreferencePrefix = "DieDiceDie.UI.";
        public const string LanguagePreferenceKey = PreferencePrefix + "Language";
        public static CasinoShell Instance { get; private set; }

        RectTransform shell;
        RectTransform modal;
        RectTransform card;
        Button settingsButton;
        Button fullscreenButton;
        Button languageButton;
        Button reactionsButton;
        TMP_Text fullscreenLabel;
        TMP_Text languageLabel;
        TMP_Text reactionsLabel;
        float previousTimeScale;
        bool previousUiPaused;
        GameManager pausedGame;
        bool subscribed;
        RectTransform panelRoot;
        Vector2 lastViewportSize;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                enabled = false;
                return;
            }
            Instance = this;
            BuildPanelViewport();
            ApplySavedPreferences();
            BuildShell();
        }

        void OnEnable()
        {
            if (Instance == null)
            {
                Instance = this;
                ApplySavedPreferences();
            }
            if (Instance != this)
                return;
            CasinoTheme.Changed += RefreshTheme;
            Localization.Changed += RefreshControlLabels;
            subscribed = true;
        }

        void OnDisable()
        {
            if (subscribed)
            {
                CasinoTheme.Changed -= RefreshTheme;
                Localization.Changed -= RefreshControlLabels;
                subscribed = false;
            }
            if (Instance == this)
                CloseSettings();
        }

        void OnDestroy()
        {
            if (Instance != this)
                return;
            CloseSettings();
            Instance = null;
        }

        void Update()
        {
            FitPanelViewport();
            if (settingsButton != null)
            {
                bool showSettings = GameManager.Instance != null && GameManager.Instance.HasStarted
                    && modal != null && !modal.gameObject.activeSelf;
                if (settingsButton.gameObject.activeSelf != showSettings)
                    settingsButton.gameObject.SetActive(showSettings);
            }
#if ENABLE_INPUT_SYSTEM
            bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (!escape)
                return;
            if (modal != null && modal.gameObject.activeSelf)
                CloseSettings();
            else if (GameManager.Instance != null && GameManager.Instance.HasStarted)
                OpenSettings();
        }

        public void OpenSettings()
        {
            if (modal == null || modal.gameObject.activeSelf || GameManager.Instance == null || !GameManager.Instance.HasStarted)
                return;

            previousTimeScale = Time.timeScale;
            pausedGame = GameManager.Instance;
            previousUiPaused = pausedGame != null && pausedGame.IsUiPaused;
            pausedGame?.SetUiPaused(true);
            Time.timeScale = 0f;
            modal.gameObject.SetActive(true);
            settingsButton.gameObject.SetActive(false);
            RefreshControlLabels();
            RefreshTheme();
        }

        public void CloseSettings()
        {
            if (modal == null || !modal.gameObject.activeSelf)
                return;

            modal.gameObject.SetActive(false);
            settingsButton.gameObject.SetActive(GameManager.Instance != null && GameManager.Instance.HasStarted);
            Time.timeScale = previousTimeScale;
            if (pausedGame != null)
                pausedGame.SetUiPaused(previousUiPaused);
            pausedGame = null;
            PlayerPrefs.Save();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Instance == this)
                PlayerPrefs.Save();
        }

        void ApplySavedPreferences()
        {
            var sound = SoundManager.Instance;
            if (sound != null)
            {
                sound.GlobalVolume = LoadUnit("MasterVolume", 1f);
                sound.GlobalMusicVolume = LoadUnit("MusicVolume", 1f);
                sound.GlobalSfxVolume = LoadUnit("SfxVolume", 1f);
            }
            Localization.Language = PlayerPrefs.GetString(LanguagePreferenceKey, Localization.Korean);
            GameMasterDialogue.ReactionsEnabled = PlayerPrefs.GetInt(PreferencePrefix + "Reactions", 1) != 0;
            GameMasterDialogue.TextScale = Mathf.Clamp(PlayerPrefs.GetFloat(PreferencePrefix + "TextScale", 1f), 0.8f, 1.35f);
            if (PlayerPrefs.HasKey(PreferencePrefix + "Fullscreen"))
                Screen.fullScreen = PlayerPrefs.GetInt(PreferencePrefix + "Fullscreen") != 0;
            GameMasterDialogue.RefreshAppearance();
        }

        static float LoadUnit(string key, float fallback) => Mathf.Clamp01(PlayerPrefs.GetFloat(PreferencePrefix + key, fallback));

        void BuildPanelViewport()
        {
            panelRoot = transform.Find("PanelRoot") as RectTransform;
            if (panelRoot == null)
                panelRoot = CasinoUI.Rect("PanelRoot", transform, Vector2.one * 0.5f, Vector2.one * 0.5f);
            panelRoot.anchorMin = panelRoot.anchorMax = Vector2.one * 0.5f;
            panelRoot.anchoredPosition = Vector2.zero;
            panelRoot.sizeDelta = new Vector2(1920f, 1080f);
            panelRoot.SetAsFirstSibling();
            FitPanelViewport();
        }

        void FitPanelViewport()
        {
            if (panelRoot == null || transform is not RectTransform viewport)
                return;
            Vector2 size = viewport.rect.size;
            if (size.x <= 0f || size.y <= 0f || size == lastViewportSize)
                return;
            lastViewportSize = size;
            panelRoot.localScale = Vector3.one * Mathf.Min(size.x / 1920f, size.y / 1080f);
        }

        void BuildShell()
        {
            shell = CasinoUI.Rect("Casino Shell", transform, Vector2.zero, Vector2.one);
            var overlayCanvas = shell.gameObject.AddComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = 100;
            shell.gameObject.AddComponent<GraphicRaycaster>();

            settingsButton = CasinoUI.Button("Settings", shell, new Vector2(0.885f, 0.915f), new Vector2(0.985f, 0.98f),
                string.Empty, OpenSettings);
            Localize(settingsButton.GetComponentInChildren<TMP_Text>(), "ui.settings.title");
            settingsButton.gameObject.SetActive(false);
            modal = CasinoUI.Rect("Settings Modal", shell, Vector2.zero, Vector2.one);
            var dimmer = modal.gameObject.AddComponent<Image>();
            dimmer.color = new Color(0.015f, 0.008f, 0.012f, 0.86f);
            dimmer.raycastTarget = true;

            card = CasinoUI.Panel("Settings Card", modal, new Vector2(0.23f, 0.10f), new Vector2(0.77f, 0.90f));
            Localize(CasinoUI.Label("Settings Title", card, new Vector2(0.07f, 0.90f), new Vector2(0.93f, 0.98f),
                string.Empty, 36f, CasinoTheme.Gold, TextAlignmentOptions.Center), "ui.settings.title");
            Localize(CasinoUI.Label("Sound Heading", card, new Vector2(0.07f, 0.83f), new Vector2(0.93f, 0.89f),
                string.Empty, 24f, CasinoTheme.Gold), "ui.settings.sound");

            AddSlider("Master Volume", "ui.settings.master_volume", 0.755f, LoadUnit("MasterVolume", 1f), 0f, 1f, value => SetVolume("MasterVolume", value));
            AddSlider("Music Volume", "ui.settings.music_volume", 0.665f, LoadUnit("MusicVolume", 1f), 0f, 1f, value => SetVolume("MusicVolume", value));
            AddSlider("Sfx Volume", "ui.settings.sfx_volume", 0.575f, LoadUnit("SfxVolume", 1f), 0f, 1f, value => SetVolume("SfxVolume", value));

            fullscreenButton = AddOption("Fullscreen", "ui.settings.display_mode", 0.475f, ToggleFullscreen);
            fullscreenLabel = fullscreenButton.GetComponentInChildren<TMP_Text>();
            languageButton = AddOption("Dialogue Language", "ui.settings.language", 0.385f, ToggleLanguage);
            languageLabel = languageButton.GetComponentInChildren<TMP_Text>();
            reactionsButton = AddOption("Dialogue Reactions", "ui.settings.reactions", 0.295f, ToggleReactions);
            reactionsLabel = reactionsButton.GetComponentInChildren<TMP_Text>();
            AddSlider("Dialogue Text Size", "ui.settings.text_size", 0.205f, GameMasterDialogue.TextScale, 0.8f, 1.35f, value =>
            {
                GameMasterDialogue.TextScale = value;
                PlayerPrefs.SetFloat(PreferencePrefix + "TextScale", value);
                GameMasterDialogue.RefreshAppearance();
            });

            var close = CasinoUI.Button("Close Settings", card, new Vector2(0.28f, 0.045f), new Vector2(0.72f, 0.13f),
                string.Empty, CloseSettings);
            Localize(close.GetComponentInChildren<TMP_Text>(), "ui.settings.close");
            RefreshControlLabels();
            RefreshTheme();
            modal.gameObject.SetActive(false);
        }

        static void Localize(TMP_Text label, string key)
            => label.gameObject.AddComponent<LocalizedText>().SetKey(key);

        Button AddOption(string name, string captionKey, float bottom, UnityEngine.Events.UnityAction onClick)
        {
            Localize(CasinoUI.Label(name + " Caption", card, new Vector2(0.07f, bottom), new Vector2(0.46f, bottom + 0.065f),
                string.Empty, 23f), captionKey);
            return CasinoUI.Button(name, card, new Vector2(0.49f, bottom), new Vector2(0.93f, bottom + 0.065f), string.Empty, onClick);
        }

        void AddSlider(string name, string captionKey, float bottom, float value, float min, float max, UnityEngine.Events.UnityAction<float> changed)
        {
            Localize(CasinoUI.Label(name + " Caption", card, new Vector2(0.07f, bottom), new Vector2(0.36f, bottom + 0.065f),
                string.Empty, 23f), captionKey);
            var area = CasinoUI.Rect(name, card, new Vector2(0.40f, bottom), new Vector2(0.81f, bottom + 0.065f));
            area.gameObject.AddComponent<Image>().color = Color.clear;
            var track = CasinoUI.Rect("Track", area, new Vector2(0f, 0.40f), new Vector2(1f, 0.60f));
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = new Color(0.15f, 0.09f, 0.08f);
            var fillArea = CasinoUI.Rect("Fill Area", track, Vector2.zero, Vector2.one);
            var fill = CasinoUI.Rect("Fill", fillArea, Vector2.zero, Vector2.one);
            fill.gameObject.AddComponent<Image>().color = CasinoTheme.Gold;
            var handleArea = CasinoUI.Rect("Handle Area", area, new Vector2(0.035f, 0f), new Vector2(0.965f, 1f));
            var handle = CasinoUI.Rect("Handle", handleArea, new Vector2(0f, 0.15f), new Vector2(0f, 0.85f));
            handle.sizeDelta = new Vector2(22f, 0f);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = CasinoTheme.Paper;
            var slider = area.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handleImage;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(value);
            var amount = CasinoUI.Label(name + " Value", card, new Vector2(0.83f, bottom), new Vector2(0.94f, bottom + 0.065f),
                Mathf.RoundToInt(value * 100f) + "%", 21f, CasinoTheme.Text, TextAlignmentOptions.MidlineRight);
            slider.onValueChanged.AddListener(current =>
            {
                amount.text = Mathf.RoundToInt(current * 100f) + "%";
                changed(current);
            });
        }

        static void SetVolume(string key, float value)
        {
            value = Mathf.Clamp01(value);
            var sound = SoundManager.Instance;
            if (sound != null)
            {
                switch (key)
                {
                    case "MasterVolume": sound.GlobalVolume = value; break;
                    case "MusicVolume": sound.GlobalMusicVolume = value; break;
                    case "SfxVolume": sound.GlobalSfxVolume = value; break;
                }
            }
            PlayerPrefs.SetFloat(PreferencePrefix + key, value);
        }

        void ToggleFullscreen()
        {
            bool fullscreen = !Screen.fullScreen;
            Screen.fullScreen = fullscreen;
            PlayerPrefs.SetInt(PreferencePrefix + "Fullscreen", fullscreen ? 1 : 0);
            fullscreenLabel.text = Localization.Get(fullscreen ? "ui.settings.fullscreen" : "ui.settings.windowed");
        }

        void ToggleLanguage() => ToggleSavedLanguage();

        /// <summary>Switches between Korean and English and remembers the choice.</summary>
        public static void ToggleSavedLanguage()
        {
            Localization.Language = Localization.Language == Localization.Korean ? Localization.English : Localization.Korean;
            PlayerPrefs.SetString(LanguagePreferenceKey, Localization.Language);
        }

        void ToggleReactions()
        {
            GameMasterDialogue.ReactionsEnabled = !GameMasterDialogue.ReactionsEnabled;
            PlayerPrefs.SetInt(PreferencePrefix + "Reactions", GameMasterDialogue.ReactionsEnabled ? 1 : 0);
            GameMasterDialogue.RefreshAppearance();
            RefreshControlLabels();
        }

        void RefreshControlLabels()
        {
            if (fullscreenLabel == null || languageLabel == null || reactionsLabel == null)
                return;
            fullscreenLabel.text = Localization.Get(Screen.fullScreen ? "ui.settings.fullscreen" : "ui.settings.windowed");
            languageLabel.text = Localization.Language == Localization.Korean ? "한국어" : "English";
            reactionsLabel.text = Localization.Get(GameMasterDialogue.ReactionsEnabled ? "ui.settings.shown" : "ui.settings.hidden");
        }

        void RefreshTheme()
        {
            if (card == null)
                return;
            CasinoTheme.ApplyButton(settingsButton);
            Color carnivalGold = new Color(0.95f, 0.70f, 0.26f);
            Color carnivalCrimson = new Color(0.55f, 0.025f, 0.07f);
            var background = card.GetComponent<Image>();
            background.sprite = CasinoTheme.PanelSprite;
            background.type = background.sprite != null && background.sprite.border.sqrMagnitude > 0f
                ? Image.Type.Sliced : Image.Type.Simple;
            background.color = background.sprite != null ? Color.white : new Color(0.07f, 0.025f, 0.025f);
            var border = card.GetComponent<Outline>();
            if (border == null)
                border = card.gameObject.AddComponent<Outline>();
            border.effectColor = carnivalGold;
            border.effectDistance = new Vector2(2f, -2f);
            foreach (var label in card.GetComponentsInChildren<TMP_Text>(true))
            {
                label.font = CasinoTheme.FontFor(label.name);
                label.color = label.name == "Settings Title" || label.name == "Sound Heading"
                    ? carnivalGold : new Color(0.99f, 0.95f, 0.84f);
            }
            foreach (var button in card.GetComponentsInChildren<Button>(true))
            {
                CasinoTheme.ApplyButton(button);
                var colors = button.colors;
                colors.normalColor = CasinoTheme.ButtonSprite != null ? Color.white : carnivalCrimson;
                colors.highlightedColor = CasinoTheme.ButtonSprite != null
                    ? new Color(1.16f, 1.06f, 0.92f) : Color.Lerp(carnivalCrimson, carnivalGold, 0.35f);
                colors.selectedColor = colors.highlightedColor;
                colors.pressedColor = CasinoTheme.ButtonSprite != null
                    ? new Color(0.72f, 0.63f, 0.58f) : carnivalCrimson * 0.65f;
                button.colors = colors;
            }
            foreach (var slider in card.GetComponentsInChildren<Slider>(true))
            {
                slider.fillRect.GetComponent<Image>().color = carnivalGold;
                slider.handleRect.GetComponent<Image>().color = new Color(0.92f, 0.89f, 0.80f);
            }
        }
    }
}
