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
    /// OverlayRoot above it, applies the saved preferences, and shows the settings and main-menu buttons.
    /// Both windows are UIManager overlay panels.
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
        public const string BackToMenuButtonPrefabPath = "UI/Hud/BackToMenuButton";

        public static CasinoShell Instance { get; private set; }

        Button settingsButton;
        Button backToMenuButton;
        RectTransform panelRoot;
        Vector2 lastViewportSize;

        static bool IsSettingsOpen => UIManager.Instance.IsPanelOpen(UIPanelType.SETTINGS_PANEL);
        static bool IsReturnToMenuOpen => UIManager.Instance.IsPanelOpen(UIPanelType.RETURN_TO_MENU_PANEL);
        static bool IsMenuOpen => IsSettingsOpen || IsReturnToMenuOpen;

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
            settingsButton = CreateNavigationButton(SettingsButtonPrefabPath, OpenSettings);
            backToMenuButton = CreateNavigationButton(BackToMenuButtonPrefabPath, OpenReturnToMenu);
            RefreshButton();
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
                CloseMenusForTeardown();
        }

        void OnDestroy()
        {
            if (Instance != this)
                return;
            CloseMenusForTeardown();
            Instance = null;
        }

        static void CloseMenusForTeardown()
        {
            if (!UIManager.TryGetInstance(out var manager))
                return;
            manager.ClosePanel(UIPanelType.SETTINGS_PANEL);
            manager.ClosePanel(UIPanelType.RETURN_TO_MENU_PANEL);
        }

        void Update()
        {
            FitPanelViewport();
            RefreshNavigationVisibility();
#if ENABLE_INPUT_SYSTEM
            bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (!escape)
                return;
            // An open sticker list takes the Esc: it closes, and settings do not open on the same press.
            if (StickerSheetView.CloseOpenSheet())
                return;
            if (IsReturnToMenuOpen)
                CloseReturnToMenu();
            else if (IsSettingsOpen)
                CloseSettings();
            else if (GameManager.Instance != null && GameManager.Instance.HasStarted)
                OpenSettings();
        }

        /// <summary>Settings open from the title as well as during a run; only another open menu stops them.</summary>
        internal static bool CanOpenSettings(bool menuOpen, bool gameExists) => !menuOpen && gameExists;

        public void OpenSettings()
        {
            if (!CanOpenSettings(IsMenuOpen, GameManager.Instance != null))
                return;
            UIManager.Instance.PushPanel(UIPanelType.SETTINGS_PANEL);
            RefreshNavigationVisibility();
        }

        public void CloseSettings()
        {
            if (!IsSettingsOpen)
                return;
            UIManager.Instance.ClosePanel(UIPanelType.SETTINGS_PANEL);
            RefreshNavigationVisibility();
        }

        public void OpenReturnToMenu()
        {
            if (IsMenuOpen || GameManager.Instance == null || !GameManager.Instance.HasStarted)
                return;
            UIManager.Instance.PushPanel(UIPanelType.RETURN_TO_MENU_PANEL);
            RefreshNavigationVisibility();
        }

        public void CloseReturnToMenu()
        {
            if (!IsReturnToMenuOpen)
                return;
            UIManager.Instance.ClosePanel(UIPanelType.RETURN_TO_MENU_PANEL);
            RefreshNavigationVisibility();
        }

        void RefreshNavigationVisibility()
        {
            bool visible = GameManager.Instance != null && GameManager.Instance.HasStarted && !IsMenuOpen;
            SetButtonVisible(settingsButton, visible);
            SetButtonVisible(backToMenuButton, visible);
        }

        static void SetButtonVisible(Button button, bool visible)
        {
            if (button != null && button.gameObject.activeSelf != visible)
                button.gameObject.SetActive(visible);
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

        Button CreateNavigationButton(string prefabPath, UnityEngine.Events.UnityAction onClick)
        {
            var prefab = Resources.Load<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[CasinoShell] Missing Resources/{prefabPath}.", this);
                return null;
            }
            var layer = Instantiate(prefab, transform.Find("OverlayRoot"), false);
            layer.name = prefab.name;
            var button = layer.GetComponentInChildren<Button>(true);
            button.onClick.AddListener(onClick);
            button.gameObject.SetActive(false);
            return button;
        }

        void RefreshButton()
        {
            if (settingsButton != null)
                MenuUiTheme.Apply(settingsButton.transform);
            if (backToMenuButton != null)
                MenuUiTheme.Apply(backToMenuButton.transform);
        }
    }
}
