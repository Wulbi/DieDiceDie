using DieDiceDie;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;

/// <summary>
/// The title screen (Resources/UI/LogoPanel): a black backdrop over the whole screen, the game title and the start,
/// tutorial and quit buttons, all in the prefab.
/// </summary>
public class LogoPanel : BasePanel
{
    [SerializeField] RectTransform menuRoot;
    [SerializeField] TMP_Text title;
    [SerializeField] RectTransform blackout;
    [SerializeField] UnityEngine.UI.Button playButton;
    [SerializeField] UnityEngine.UI.Button tutorialButton;
    [SerializeField] UnityEngine.UI.Button quitButton;

    public override UIPanelType TypeOfPanel => UIPanelType.LOGO_PANEL;

    void Awake()
    {
        playButton.onClick.AddListener(() => GameManager.Instance?.StartGame());
        tutorialButton.onClick.AddListener(() => GameManager.Instance?.StartGame(true));
        quitButton.onClick.AddListener(Application.Quit);
    }

    void OnEnable() => CasinoTheme.Changed += RefreshTheme;

    void OnDisable() => CasinoTheme.Changed -= RefreshTheme;

    public override void OnEnter(params object[] datas)
    {
        OnOpenEffect();
        gameObject.SetActive(true);
        blackout.gameObject.SetActive(true);
        RefreshTheme();
    }

    public override void OnExit() => gameObject.SetActive(false);

    void RefreshTheme()
    {
        CasinoTheme.Apply(menuRoot);
        title.color = new Color(0.98f, 0.79f, 0.40f);
    }
}
