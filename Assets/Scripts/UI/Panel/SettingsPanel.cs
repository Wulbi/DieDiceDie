using DieDiceDie.Dialogue;
using GameLogic.Manager;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DieDiceDie.UI
{
    /// <summary>
    /// The settings window (Resources/UI/Panel/SettingsPanel), a paper sheet: sound sliders, display mode and language,
    /// short lines and dialogue text size. Each two-way setting is a <see cref="SegmentedToggle"/> showing both values.
    /// Opening it pauses the game; closing it restores the pause state and saves the preferences.
    /// <see cref="CasinoShell"/> opens it from its button, from the title menu and from Esc.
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
        [Tooltip("Left: windowed. Right: fullscreen.")]
        [SerializeField] SegmentedToggle fullscreenToggle;
        [Tooltip("Left: Korean. Right: English.")]
        [SerializeField] SegmentedToggle languageToggle;
        [Tooltip("Left: short lines shown. Right: hidden.")]
        [SerializeField] SegmentedToggle reactionsToggle;
        [SerializeField] Button closeButton;

        float previousTimeScale = 1f;
        bool previousUiPaused;
        GameManager pausedGame;
        bool open;
        bool wired;

        public override UIPanelType TypeOfPanel => UIPanelType.SETTINGS_PANEL;
        public override UIPanelStyleType TypeOfPanelStyle => UIPanelStyleType.WINDOW;
        public override UIPanelLayer Layer => UIPanelLayer.Overlay;

        void Awake() => Wire();

        internal void Wire()
        {
            if (wired)
                return;
            wired = true;
            BindSlider(masterVolume, masterVolumeValue, value => SetVolume(CasinoShell.MasterVolumeKey, value));
            BindSlider(musicVolume, musicVolumeValue, value => SetVolume(CasinoShell.MusicVolumeKey, value));
            BindSlider(sfxVolume, sfxVolumeValue, value => SetVolume(CasinoShell.SfxVolumeKey, value));
            BindSlider(textSize, textSizeValue, value =>
            {
                GameMasterDialogue.TextScale = value;
                PlayerPrefs.SetFloat(CasinoShell.TextScaleKey, value);
                GameMasterDialogue.RefreshAppearance();
            });
            // The existing setters flip the value, so each runs only when the side picked differs from it.
            fullscreenToggle.Changed += fullscreen =>
            {
                if (fullscreen != Screen.fullScreen)
                    ToggleFullscreen();
            };
            languageToggle.Changed += english =>
            {
                if (english != (Localization.Language == Localization.English))
                    CasinoShell.ToggleSavedLanguage();
            };
            reactionsToggle.Changed += hidden =>
            {
                if (hidden == GameMasterDialogue.ReactionsEnabled)
                    ToggleReactions();
            };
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
            // Screen.fullScreen itself only changes at the end of the frame.
            fullscreenToggle.Select(fullscreen);
        }

        void ToggleReactions()
        {
            GameMasterDialogue.ReactionsEnabled = !GameMasterDialogue.ReactionsEnabled;
            PlayerPrefs.SetInt(CasinoShell.ReactionsKey, GameMasterDialogue.ReactionsEnabled ? 1 : 0);
            GameMasterDialogue.RefreshAppearance();
            RefreshControlLabels();
        }

        /// <summary>Shows the current value on each toggle. Their words are localized labels in the prefab.</summary>
        internal void RefreshControlLabels()
        {
            fullscreenToggle.Select(Screen.fullScreen);
            languageToggle.Select(Localization.Language == Localization.English);
            reactionsToggle.Select(!GameMasterDialogue.ReactionsEnabled);
        }

        // Colours and sprites are the prefab's own; only the fonts follow the theme.
        void RefreshTheme() => CasinoTheme.ApplyFonts(card);
    }
}
