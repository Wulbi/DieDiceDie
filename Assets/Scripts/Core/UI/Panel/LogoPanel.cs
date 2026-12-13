using DieDiceDie;
using DieDiceDie.PlayLoop;
using DieDiceDie.UI;
using UnityEngine;

/// <summary>
/// The title screen (Resources/UI/LogoPanel): the table with Null behind it (the dialogue camera, a step to the left),
/// a dark shade over the left of the screen and, on it, the logo and the start, tutorial, settings and quit buttons.
/// Where the scene has no dialogue camera the black backdrop stays instead.
/// </summary>
public class LogoPanel : BasePanel
{
    [SerializeField] RectTransform menuRoot;
    [SerializeField] RectTransform blackout;
    [SerializeField] UnityEngine.UI.Button playButton;
    [SerializeField] UnityEngine.UI.Button tutorialButton;
    [SerializeField] UnityEngine.UI.Button settingsButton;
    [SerializeField] UnityEngine.UI.Button quitButton;

    DialogueStage _stage;

    public override UIPanelType TypeOfPanel => UIPanelType.LOGO_PANEL;

    void Awake()
    {
        playButton.onClick.AddListener(() => GameManager.Instance?.StartGame());
        tutorialButton.onClick.AddListener(() => GameManager.Instance?.StartGame(true));
        settingsButton.onClick.AddListener(() => CasinoShell.Instance?.OpenSettings());
        quitButton.onClick.AddListener(Application.Quit);
    }

    void OnEnable() => CasinoTheme.Changed += RefreshTheme;

    void OnDisable()
    {
        CasinoTheme.Changed -= RefreshTheme;
        LeaveTable();
    }

    public override void OnEnter(params object[] datas)
    {
        OnOpenEffect();
        gameObject.SetActive(true);
        _stage = FindAnyObjectByType<DialogueStage>();
        bool table = _stage != null && _stage.EnterTitle();
        blackout.gameObject.SetActive(!table);
        RefreshTheme();
    }

    public override void OnExit()
    {
        LeaveTable();
        gameObject.SetActive(false);
    }

    void LeaveTable()
    {
        if (_stage != null)
            _stage.ExitTitle();
        _stage = null;
    }

    void RefreshTheme() => CasinoTheme.Apply(menuRoot);
}
