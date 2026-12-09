using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BasePanel : MonoBehaviour {

    public virtual UIPanelType TypeOfPanel
    {
        get { return UIPanelType.LOGO_PANEL; }
        private set { }
    }
    public virtual UIPanelStyleType TypeOfPanelStyle
    {
        get { return UIPanelStyleType.PANEL; }
        private set { }
    }
    public virtual UIPanelLayer Layer => UIPanelLayer.Panel;
    
    public virtual void OnEnter(params object[] datas)
    {
        var theme = GetComponent<DieDiceDie.UI.CasinoPanelTheme>();
        if (theme == null)
            theme = gameObject.AddComponent<DieDiceDie.UI.CasinoPanelTheme>();
        theme.Refresh();
        OnOpenEffect();
    }
    public virtual void OnPause() { }
    public virtual void OnResume() { }
    public virtual void OnExit() { }
    public virtual void OnClose() { UIManager.Instance.PopPanel(); }
    
    public virtual void OnOpenEffect() { }
    public virtual void OnBackButton() { }
}
