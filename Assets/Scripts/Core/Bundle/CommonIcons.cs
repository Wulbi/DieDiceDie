using System;
using UnityEngine;
using GameLogic.Enum;

[Serializable]
public struct IconData      
{
    public Sprite               Spr;
}

/// <summary>
/// 아이콘 관련 데이터를 넣는 부분
/// </summary>
[CreateAssetMenu(fileName = "CommonIconsAsset", menuName = "GameKit/Data/Common/CommonIcons", order = 2)]
public class CommonIcons : ScriptableObject
{
    [Header("[Common Icon]")]
    [Space()]
    [SerializeField] private CommonIcons.IconTypeToData         _iconTypeToData;
    
    
    private static CommonIcons _commonIconsInstance;

    private Sprite FindIcon(IconType iconType)
    {
        IconData iconData;
        return this._iconTypeToData.TryGetValue(iconType, out iconData) ? iconData.Spr : null;
    }
    
    public static Sprite GetMissingGraphicsIcon() => CommonIcons.GetIcon(IconType.MissingGraphics);
    public static Sprite GetIcon(IconType iconType)
    {
        if (CommonIcons._commonIconsInstance == null)
            CommonIcons._commonIconsInstance = (CommonIcons)Resources.Load<CommonIcons>("CommonIconsAsset");

        return CommonIcons._commonIconsInstance.FindIcon(iconType);
    }
   

    public CommonIcons()
    {
    }

    [Serializable]
    public class IconTypeToData : SerializableDictionary<IconType, IconData>
    {
        public IconTypeToData()
        {
        }
    }
}