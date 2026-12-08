using DieDiceDie;
using DieDiceDie.UI;
using TMPro;
using UnityEngine;

public class LogoPanel : BasePanel
{
    RectTransform menuRoot;
    TMP_Text title;
    RectTransform blackout;
    readonly System.Collections.Generic.List<(TMP_Text label, string key)> localized = new();

    public override UIPanelType TypeOfPanel => UIPanelType.LOGO_PANEL;

    void OnEnable()
    {
        CasinoTheme.Changed += RefreshTheme;
        Localization.Changed += RefreshText;
        if (blackout != null)
            blackout.gameObject.SetActive(true);
    }

    void OnDisable()
    {
        CasinoTheme.Changed -= RefreshTheme;
        Localization.Changed -= RefreshText;
        if (blackout != null)
            blackout.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (blackout != null)
            Destroy(blackout.gameObject);
    }

    public override void OnEnter(params object[] datas)
    {
        OnOpenEffect();
        if (menuRoot == null)
            BuildMenu();
        gameObject.SetActive(true);
        blackout.gameObject.SetActive(true);
        RefreshTheme();
    }

    public override void OnExit() => gameObject.SetActive(false);

    void BuildMenu()
    {
        foreach (Transform child in transform)
            child.gameObject.SetActive(false);

        blackout = CasinoUI.Rect("Title Blackout", GetComponentInParent<Canvas>().rootCanvas.transform,
            Vector2.zero, Vector2.one);
        blackout.SetAsFirstSibling();
        var backdrop = blackout.gameObject.AddComponent<UnityEngine.UI.Image>();
        backdrop.color = Color.black;
        backdrop.raycastTarget = true;

        menuRoot = CasinoUI.Rect("Title Menu", transform, Vector2.zero, Vector2.one);
        title = CasinoUI.Label("Game Title", menuRoot, new Vector2(0.23f, 0.48f), new Vector2(0.77f, 0.93f),
            "Die\nDice\nDie", 128f, CasinoTheme.Gold, TextAlignmentOptions.Center);
        title.lineSpacing = -28f;

        var play = CasinoUI.Button("Start Game", menuRoot, new Vector2(0.36f, 0.335f), new Vector2(0.64f, 0.435f),
            Localization.Get("ui.logo.play"), () => GameManager.Instance?.StartGame());
        var tutorial = CasinoUI.Button("Start Tutorial", menuRoot, new Vector2(0.36f, 0.205f), new Vector2(0.64f, 0.305f),
            Localization.Get("ui.logo.tutorial"), () => GameManager.Instance?.StartGame(true));
        var quit = CasinoUI.Button("Quit Game", menuRoot, new Vector2(0.36f, 0.075f), new Vector2(0.64f, 0.175f),
            Localization.Get("ui.logo.quit"), Application.Quit);
        localized.Clear();
        localized.Add((play.GetComponentInChildren<TMP_Text>(), "ui.logo.play"));
        localized.Add((tutorial.GetComponentInChildren<TMP_Text>(), "ui.logo.tutorial"));
        localized.Add((quit.GetComponentInChildren<TMP_Text>(), "ui.logo.quit"));
    }

    void RefreshText()
    {
        foreach (var (label, key) in localized)
            if (label != null)
                label.text = Localization.Get(key);
    }

    void RefreshTheme()
    {
        if (menuRoot == null)
            return;
        CasinoTheme.Apply(menuRoot);
        title.color = new Color(0.98f, 0.79f, 0.40f);
    }
}
