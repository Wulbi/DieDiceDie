using DieDiceDie.UI;
using TMPro;
using UnityEngine;

public class LogoPanel : BasePanel
{
    RectTransform menuRoot;
    TMP_Text title;
    RectTransform blackout;

    public override UIPanelType TypeOfPanel => UIPanelType.LOGO_PANEL;

    void OnEnable()
    {
        CasinoTheme.Changed += RefreshTheme;
        if (blackout != null)
            blackout.gameObject.SetActive(true);
    }

    void OnDisable()
    {
        CasinoTheme.Changed -= RefreshTheme;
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
            "DIE\nDICE\nDIE", 112f, CasinoTheme.Gold, TextAlignmentOptions.Center);
        title.fontStyle = FontStyles.Bold;
        title.lineSpacing = -12f;
        title.characterSpacing = 8f;

        CasinoUI.Button("Start Game", menuRoot, new Vector2(0.36f, 0.335f), new Vector2(0.64f, 0.435f),
            "PLAY", () => GameManager.Instance?.StartGame());
        CasinoUI.Button("Start Tutorial", menuRoot, new Vector2(0.36f, 0.205f), new Vector2(0.64f, 0.305f),
            "TUTORIAL", () => GameManager.Instance?.StartGame(true));
        CasinoUI.Button("Quit Game", menuRoot, new Vector2(0.36f, 0.075f), new Vector2(0.64f, 0.175f),
            "QUIT", Application.Quit);
    }

    void RefreshTheme()
    {
        if (menuRoot == null)
            return;
        CasinoTheme.Apply(menuRoot);
        title.color = new Color(0.98f, 0.79f, 0.40f);
    }
}
