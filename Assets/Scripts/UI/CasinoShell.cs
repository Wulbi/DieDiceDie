using DieDiceDie.Dialogue;
using GameLogic.Manager;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DieDiceDie.UI
{
    /// <summary>
    /// Sits on the scene's UI Canvas: keeps the 1920x1080 PanelRoot scaled to the screen, makes the full-screen
    /// OverlayRoot above it, applies the saved preferences, and shows the settings button
    /// (Resources/UI/Hud/SettingsButton). The settings window itself is a UIManager panel (<see cref="SettingsPanel"/>).
    /// </summary>
    public sealed class CasinoShell : MonoBehaviour
    {
        const string PreferencePrefix = "DieDiceDie.UI.";
        public const string LanguagePreferenceKey = PreferencePrefix + "Language";
        internal const string MasterVolumeKey = PreferencePrefix + "MasterVolume";
        internal const string MusicVolumeKey = PreferencePrefix + "MusicVolume";
        internal const string SfxVolumeKey = PreferencePrefix + "SfxVolume";
        internal const string ReactionsKey = PreferencePrefix + "Reactions";
        internal const string TextScaleKey = PreferencePrefix + "TextScale";
        internal const string FullscreenKey = PreferencePrefix + "Fullscreen";
        public const string SettingsButtonPrefabPath = "UI/Hud/SettingsButton";

        public static CasinoShell Instance { get; private set; }

        Button settingsButton;
        RectTransform panelRoot;
        Vector2 lastViewportSize;

        static bool IsSettingsOpen => UIManager.Instance.IsPanelOpen(UIPanelType.SETTINGS_PANEL);

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                enabled = false;
                return;
            }
            Instance = this;
            BuildRoots();
            ApplySavedPreferences();
            CreateSettingsButton();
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
            CasinoTheme.Changed += RefreshButton;
        }

        void OnDisable()
        {
            CasinoTheme.Changed -= RefreshButton;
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
                bool showSettings = GameManager.Instance != null && GameManager.Instance.HasStarted && !IsSettingsOpen;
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
            if (IsSettingsOpen)
                CloseSettings();
            else if (GameManager.Instance != null && GameManager.Instance.HasStarted)
                OpenSettings();
        }

        public void OpenSettings()
        {
            if (IsSettingsOpen || GameManager.Instance == null || !GameManager.Instance.HasStarted)
                return;
            UIManager.Instance.PushPanel(UIPanelType.SETTINGS_PANEL);
            if (settingsButton != null)
                settingsButton.gameObject.SetActive(false);
        }

        public void CloseSettings()
        {
            if (!IsSettingsOpen)
                return;
            UIManager.Instance.ClosePanel(UIPanelType.SETTINGS_PANEL);
            if (settingsButton != null)
                settingsButton.gameObject.SetActive(GameManager.Instance != null && GameManager.Instance.HasStarted);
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
                sound.GlobalVolume = LoadUnit(MasterVolumeKey, 1f);
                sound.GlobalMusicVolume = LoadUnit(MusicVolumeKey, 1f);
                sound.GlobalSfxVolume = LoadUnit(SfxVolumeKey, 1f);
            }
            Localization.Language = PlayerPrefs.GetString(LanguagePreferenceKey, Localization.Korean);
            GameMasterDialogue.ReactionsEnabled = PlayerPrefs.GetInt(ReactionsKey, 1) != 0;
            GameMasterDialogue.TextScale = Mathf.Clamp(PlayerPrefs.GetFloat(TextScaleKey, 1f), 0.8f, 1.35f);
            if (PlayerPrefs.HasKey(FullscreenKey))
                Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) != 0;
            GameMasterDialogue.RefreshAppearance();
        }

        internal static float LoadUnit(string key, float fallback) => Mathf.Clamp01(PlayerPrefs.GetFloat(key, fallback));

        /// <summary>Switches between Korean and English and remembers the choice.</summary>
        public static void ToggleSavedLanguage()
        {
            Localization.Language = Localization.Language == Localization.Korean ? Localization.English : Localization.Korean;
            PlayerPrefs.SetString(LanguagePreferenceKey, Localization.Language);
        }

        // PanelRoot (scaled 1920x1080, first) holds the game panels; OverlayRoot (full screen, after it) holds the
        // overlay panels, so hiding PanelRoot during a dialogue beat or the run result leaves those visible.
        void BuildRoots()
        {
            panelRoot = transform.Find("PanelRoot") as RectTransform;
            if (panelRoot == null)
                panelRoot = CasinoUI.Rect("PanelRoot", transform, Vector2.one * 0.5f, Vector2.one * 0.5f);
            panelRoot.anchorMin = panelRoot.anchorMax = Vector2.one * 0.5f;
            panelRoot.anchoredPosition = Vector2.zero;
            panelRoot.sizeDelta = new Vector2(1920f, 1080f);
            panelRoot.SetAsFirstSibling();

            var overlayRoot = transform.Find("OverlayRoot") as RectTransform;
            if (overlayRoot == null)
                overlayRoot = CasinoUI.Rect("OverlayRoot", transform, Vector2.zero, Vector2.one);
            overlayRoot.SetSiblingIndex(panelRoot.GetSiblingIndex() + 1);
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

        void CreateSettingsButton()
        {
            var prefab = Resources.Load<GameObject>(SettingsButtonPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[CasinoShell] Missing Resources/{SettingsButtonPrefabPath}.", this);
                return;
            }
            var layer = Instantiate(prefab, transform.Find("OverlayRoot"), false);
            layer.name = prefab.name;
            settingsButton = layer.GetComponentInChildren<Button>(true);
            settingsButton.onClick.AddListener(OpenSettings);
            settingsButton.gameObject.SetActive(false);
            RefreshButton();
        }

        void RefreshButton()
        {
            if (settingsButton == null)
                return;
            CasinoTheme.ApplyButton(settingsButton);
            CasinoTheme.ApplyFonts(settingsButton.transform);
        }
    }
}
