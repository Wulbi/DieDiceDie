using UnityEngine;

public class LogoPanel : BasePanel
{
    public override UIPanelType TypeOfPanel => UIPanelType.LOGO_PANEL;

    public override void OnEnter(params object[] datas)
    {
        base.OnEnter(datas);
        gameObject.SetActive(true);
    }

    public override void OnExit()
    {
        gameObject.SetActive(false);
    }
}
