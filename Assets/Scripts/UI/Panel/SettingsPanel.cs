using DieDiceDie.Dialogue;
using GameLogic.Manager;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// The settings window (Resources/UI/Panel/SettingsPanel): sound, display, dialogue language, reactions and text
    /// size. Opening it pauses the game; closing it restores the pause state and saves the preferences.
    /// <see cref="CasinoShell"/> opens it from its button and from Esc.
    /// </summary>
    public sealed class SettingsPanel : BasePanel
    {
        [SerializeField] RectTransform card;
        [SerializeField] Slider masterVolume;
        [SerializeField] Slider musicVolume;
        [SerializeField] Slider sfxVolume;
        [SerializeField] Slider textSize;
        [SerializeField] TMP_Text masterVolumeValue;
        [SerializeField] TMP_Text musicVolumeValue;
        [SerializeField] TMP_Text sfxVolumeValue;
        [SerializeField] TMP_Text textSizeValue;
        [SerializeField] Button fullscreenButton;
        [SerializeField] Button languageButton;
        [SerializeField] Button reactionsButton;
        [SerializeField] Button closeButton;
        [SerializeField] TMP_Text fullscreenLabel;
        [SerializeField] TMP_Text languageLabel;
        [SerializeField] TMP_Text reactionsLabel;

        float previousTimeScale = 1f;
        bool previousUiPaused;
        GameManager pausedGame;
        bool open;

        public override UIPanelType TypeOfPanel => UIPanelType.SETTINGS_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;
        public override UIPanelLayer Layer => UIPanelLayer.Overlay;

        void Awake()
        {
            BindSlider(masterVolume, masterVolumeValue, value => SetVolume(CasinoShell.MasterVolumeKey, value));
            BindSlider(musicVolume, musicVolumeValue, value => SetVolume(CasinoShell.MusicVolumeKey, value));
            BindSlider(sfxVolume, sfxVolumeValue, value => SetVolume(CasinoShell.SfxVolumeKey, value));
            BindSlider(textSize, textSizeValue, value =>
            {
                GameMasterDialogue.TextScale = value;
                PlayerPrefs.SetFloat(CasinoShell.TextScaleKey, value);
                GameMasterDialogue.RefreshAppearance();
            });
            fullscreenButton.onClick.AddListener(ToggleFullscreen);
            languageButton.onClick.AddListener(CasinoShell.ToggleSavedLanguage);
            reactionsButton.onClick.AddListener(ToggleReactions);
            closeButton.onClick.AddListener(OnClose);
        }

        void OnEnable()
        {
            CasinoTheme.Changed += RefreshTheme;
            Localization.Changed += RefreshControlLabels;
        }

        void OnDisable()
        {
            CasinoTheme.Changed -= RefreshTheme;
            Localization.Changed -= RefreshControlLabels;
        }

        public override void OnEnter(params object[] datas)
        {
            gameObject.SetActive(true);
            if (!open)
            {
                open = true;
                previousTimeScale = Time.timeScale;
                pausedGame = GameManager.Instance;
                previousUiPaused = pausedGame != null && pausedGame.IsUiPaused;
                pausedGame?.SetUiPaused(true);
                Time.timeScale = 0f;
            }

            ShowValue(masterVolume, masterVolumeValue, CasinoShell.LoadUnit(CasinoShell.MasterVolumeKey, 1f));
            ShowValue(musicVolume, musicVolumeValue, CasinoShell.LoadUnit(CasinoShell.MusicVolumeKey, 1f));
            ShowValue(sfxVolume, sfxVolumeValue, CasinoShell.LoadUnit(CasinoShell.SfxVolumeKey, 1f));
            ShowValue(textSize, textSizeValue, GameMasterDialogue.TextScale);
            RefreshControlLabels();
            RefreshTheme();
        }

        public override void OnExit()
        {
            gameObject.SetActive(false);
            if (!open)
                return;
            open = false;
            Time.timeScale = previousTimeScale;
            if (pausedGame != null)
                pausedGame.SetUiPaused(previousUiPaused);
            pausedGame = null;
            PlayerPrefs.Save();
        }

        public override void OnClose() => UIManager.Instance.ClosePanel(TypeOfPanel);

        static void BindSlider(Slider slider, TMP_Text amount, UnityEngine.Events.UnityAction<float> changed)
        {
            slider.onValueChanged.AddListener(current =>
            {
                ShowPercent(amount, current);
                changed(current);
            });
        }

        static void ShowValue(Slider slider, TMP_Text amount, float value)
        {
            slider.SetValueWithoutNotify(value);
            ShowPercent(amount, value);
        }

        static void ShowPercent(TMP_Text amount, float value)
            => amount.GetComponent<LocalizedText>().SetKey("ui.settings.percent", Mathf.RoundToInt(value * 100f));

        static void SetVolume(string key, float value)
        {
            value = Mathf.Clamp01(value);
            var sound = SoundManager.Instance;
            if (sound != null)
            {
                switch (key)
                {
                    case CasinoShell.MasterVolumeKey: sound.GlobalVolume = value; break;
                    case CasinoShell.MusicVolumeKey: sound.GlobalMusicVolume = value; break;
                    case CasinoShell.SfxVolumeKey: sound.GlobalSfxVolume = value; break;
                }
            }
            PlayerPrefs.SetFloat(key, value);
        }

        void ToggleFullscreen()
        {
            bool fullscreen = !Screen.fullScreen;
            Screen.fullScreen = fullscreen;
            PlayerPrefs.SetInt(CasinoShell.FullscreenKey, fullscreen ? 1 : 0);
            fullscreenLabel.GetComponent<LocalizedText>().SetKey(fullscreen ? "ui.settings.fullscreen" : "ui.settings.windowed");
        }

        void ToggleReactions()
        {
            GameMasterDialogue.ReactionsEnabled = !GameMasterDialogue.ReactionsEnabled;
            PlayerPrefs.SetInt(CasinoShell.ReactionsKey, GameMasterDialogue.ReactionsEnabled ? 1 : 0);
            GameMasterDialogue.RefreshAppearance();
            RefreshControlLabels();
        }

        void RefreshControlLabels()
        {
            fullscreenLabel.GetComponent<LocalizedText>().SetKey(Screen.fullScreen ? "ui.settings.fullscreen" : "ui.settings.windowed");
            languageLabel.GetComponent<LocalizedText>().SetKey(Localization.Language == Localization.Korean
                ? "ui.settings.language.ko" : "ui.settings.language.en");
            reactionsLabel.GetComponent<LocalizedText>().SetKey(GameMasterDialogue.ReactionsEnabled
                ? "ui.settings.shown" : "ui.settings.hidden");
        }

        void RefreshTheme()
        {
            if (card.GetComponent<MenuSurface>() != null)
            {
                MenuUiTheme.Apply(card);
                return;
            }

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
