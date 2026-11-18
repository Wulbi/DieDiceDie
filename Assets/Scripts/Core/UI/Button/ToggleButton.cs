using GameLogic.Enum;
using UnityEngine;

public class ToggleButton : SimpleButton
{
    [SerializeField] private GameObject     OnGrp;
    [SerializeField] private GameObject     OffGrp;

    public void SetToggle(bool toggled)
    {
        if (OnGrp)
            OnGrp.SetActive(toggled);

        if (OffGrp)
            OffGrp.SetActive(!toggled);
    }
    public void SetToggle(bool toggled, string toggleText, string normalText)
    {
        if (buttonText)
        {
            if (toggled)
                buttonText.text = toggleText;
            else
                buttonText.text = normalText;
        }
    }
}
