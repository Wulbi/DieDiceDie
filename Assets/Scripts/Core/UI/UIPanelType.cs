
public enum UIPanelType
{
    LOGO_PANEL,
    YACHT_PANEL,
    GAME_PANEL,
    SHOP_PANEL,
    DICE_SHOP_PANEL,
    PENCIL_SHOP_PANEL,
    STICKER_SHOP_PANEL,
    OPPONENT_SCORE_PANEL,
    SETTINGS_PANEL,
    DIALOGUE_PANEL,
    RUN_RESULT_PANEL,
    RETURN_TO_MENU_PANEL,
}

public enum UIPanelStyleType
{
    PANEL,
    WINDOW
}

/// <summary>Where UIManager parents a panel: the scaled 1920x1080 PanelRoot (hidden during dialogue beats and the
/// run result) or the full-screen OverlayRoot drawn above it.</summary>
public enum UIPanelLayer
{
    Panel,
    Overlay
}
