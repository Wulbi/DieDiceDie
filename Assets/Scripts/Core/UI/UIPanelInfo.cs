using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable] 
public class UIPanelInfo :ISerializationCallbackReceiver
{

    [System.NonSerialized]  
    public UIPanelType panelType;

    public string panelTypeString;

    public string path;
    
    public void OnBeforeSerialize()
    {
        
    }
    public void OnAfterDeserialize()
    {
        if (string.IsNullOrEmpty(panelTypeString))
            return;

        if (System.Enum.TryParse(panelTypeString, out UIPanelType type))
            panelType = type;
    }
}
