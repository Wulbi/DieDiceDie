using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// UI 패널들을 관리하는 클래스
/// </summary>
public class UIManager
{
    private static UIManager _instance;

    /// <summary>Releases scene object references after the old scene finishes unloading, before the new scene starts.</summary>
    public static void ResetForSceneReload()
    {
        // Keep the current manager alive for old-scene OnDisable/OnDestroy callbacks. Clearing it here
        // would let those callbacks create a new manager and scan objects while Unity unloads them.
        SceneManager.sceneLoaded -= OnSceneReloaded;
        SceneManager.sceneLoaded += OnSceneReloaded;
    }

    static void OnSceneReloaded(Scene scene, LoadSceneMode mode)
    {
        _instance = null;
        SceneManager.sceneLoaded -= OnSceneReloaded;
    }

    /// <summary>Queries the live manager without finding scene objects or constructing one during teardown.</summary>
    public static bool TryGetInstance(out UIManager manager)
    {
        manager = _instance;
        return manager != null;
    }

    public static UIManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new UIManager();
            }
            return _instance;
        }
    }

    private UIManager()
    {
        ParseUIPanelTypeJson();
        panelDict = new Dictionary<UIPanelType, BasePanel>();
        panelStack = new Stack<BasePanel>();
        var canvas = GameObject.Find("UI Canvas");
        if (canvas == null)
            return;

        // Reuse scene panels when Unity reloads scripts during Play mode (under PanelRoot and OverlayRoot).
        foreach (var panel in canvas.GetComponentsInChildren<BasePanel>(true))
        {
            panelDict[panel.TypeOfPanel] = panel;
            if (panel.gameObject.activeInHierarchy)
                panelStack.Push(panel);
        }
    }

    private Transform canvasTransform;
    public Transform CanvasTransform
    {
        get
        {
            if (canvasTransform == null)
            {
                Transform canvasTrans = GameObject.Find("UI Canvas").transform;
                if (canvasTrans == null)
                {
                    Debug.LogWarning("<b>[UIManager]</b> Canvas 이름을 설정이 필요합니다 [Canvas -> UI Canvas]");
                    return null;
                }

                Transform panelRoot = canvasTrans.Find("PanelRoot");
                if (panelRoot != null)
                    canvasTransform = panelRoot;
                else
                    canvasTransform = canvasTrans;
            }
            return canvasTransform;
        }
    }

    /// <summary>
    /// Full-screen root above PanelRoot for overlay panels (settings, dialogue, run result). CasinoShell creates it;
    /// without one the canvas itself is used.
    /// </summary>
    public Transform OverlayTransform
    {
        get
        {
            if (overlayTransform != null)
                return overlayTransform;

            var canvas = GameObject.Find("UI Canvas");
            if (canvas == null)
                return null;

            Transform overlayRoot = canvas.transform.Find("OverlayRoot");
            if (overlayRoot == null)
                return canvas.transform;
            overlayTransform = overlayRoot;
            return overlayTransform;
        }
    }
    private Transform overlayTransform;

    private Dictionary<UIPanelType, string>         panelPathDict;
    private Dictionary<UIPanelType, BasePanel>      panelDict;
    private Stack<BasePanel>                        panelStack;

    static readonly UIPanelType[] ShopPanelTypes =
    {
        UIPanelType.SHOP_PANEL,
        UIPanelType.DICE_SHOP_PANEL,
        UIPanelType.PENCIL_SHOP_PANEL,
        UIPanelType.STICKER_SHOP_PANEL,
    };

    public bool IsAnyShopPanelOpen()
    {
        foreach (UIPanelType panelType in ShopPanelTypes)
        {
            if (IsPanelOpen(panelType))
                return true;
        }

        return false;
    }

    public void CloseAllShopPanels()
    {
        foreach (UIPanelType panelType in ShopPanelTypes)
        {
            if (IsPanelOpen(panelType))
                ClosePanel(panelType);
        }
    }
    
    /// <summary>
    /// 패널을 여는 메소드
    /// </summary>
    public void PushPanel(UIPanelType panelType, params object[] _datas)
    {
        if (panelStack == null)
            panelStack = new Stack<BasePanel>();

        BasePanel panel = GetPanel(panelType);
        if (panel == null)
            return;

        if (panelStack.Count > 0)
        {
            BasePanel topPanel = panelStack.Peek();
            if (panel.TypeOfPanelStyle != UIPanelStyleType.WINDOW)
                topPanel.OnPause(); 
        }
        
        panel.transform.SetAsLastSibling();
        panel.OnEnter(_datas); 
        
        panelStack.Push(panel);   
    }

    /// <summary>
    /// 패널을 닫거나 없앨 때 사용하는 메소드
    /// </summary>
    public void PopPanel()
    {
        if (panelStack == null)
            panelStack = new Stack<BasePanel>();

        if (panelStack.Count <= 0) return;

        BasePanel topPanel = panelStack.Pop(); 
        topPanel.OnExit();

        if (panelStack.Count <= 0) return;

        BasePanel topPanel2 = panelStack.Peek(); 
        
        if (topPanel.TypeOfPanelStyle != UIPanelStyleType.WINDOW)
            topPanel2.OnResume(); 
    }

    public void TogglePanel(UIPanelType panelType)
    {
        BasePanel panel = GetPanel(panelType);
        if (panel == null)
            return;

        if (panel.gameObject.activeSelf)
            ClosePanel(panelType);
        else
            PushPanel(panelType);
    }

    public bool IsPanelOpen(UIPanelType panelType)
    {
        if (panelDict == null || !panelDict.TryGetValue(panelType, out BasePanel panel))
            return false;

        return panel != null && panel.gameObject.activeSelf;
    }

    public void ClosePanel(UIPanelType panelType)
    {
        if (panelDict == null || !panelDict.TryGetValue(panelType, out BasePanel panel) || panel == null)
            return;

        panel.OnExit();
        RemoveFromStack(panelType);
    }

    void RemoveFromStack(UIPanelType panelType)
    {
        if (panelStack == null || panelStack.Count == 0)
            return;

        var remaining = new Stack<BasePanel>();
        while (panelStack.Count > 0)
        {
            BasePanel stackedPanel = panelStack.Pop();
            if (stackedPanel.TypeOfPanel != panelType)
                remaining.Push(stackedPanel);
        }

        while (remaining.Count > 0)
            panelStack.Push(remaining.Pop());
    }

    /// <summary>
    /// 특정 패널에 대한 오브젝트 정보를 가져오기 위한 메소드
    /// </summary>
    /// <param name="panelType">어떤 타입의 패널</param>
    /// <returns></returns>
    public BasePanel GetPanel(UIPanelType panelType)
    {
        if(panelDict == null)
        {
            panelDict = new Dictionary<UIPanelType, BasePanel>();
        }

        BasePanel panel = panelDict.TryGet(panelType);

        if (panel == null) 
        {
            string path = panelPathDict.TryGet(panelType);
            var prefab = string.IsNullOrEmpty(path) ? null : Resources.Load<GameObject>(path);
            var prefabPanel = prefab != null ? prefab.GetComponent<BasePanel>() : null;
            if (prefabPanel == null)
            {
                Debug.LogError($"<b>[UIManager]</b> No panel prefab for {panelType} (path '{path}').");
                return null;
            }

            Transform parent = prefabPanel.Layer == UIPanelLayer.Overlay ? OverlayTransform : CanvasTransform;
            GameObject insPanel = GameObject.Instantiate(prefab, parent, false);
            insPanel.name = prefab.name;

            BasePanel newPanel = insPanel.GetComponent<BasePanel>();
            insPanel.SetActive(false);

            if (panelDict.ContainsKey(panelType))
            {
                panelDict[panelType] = newPanel;
            }
            else
            {
                panelDict.Add(panelType, newPanel);
            }

            return newPanel; 
        }
        else 
        {
            return panel;
        }
    }

    [System.Serializable] 
    class UIPanelTypeJson
    {
        public List<UIPanelInfo> infoList;
    }

    /// <summary>
    /// 최초 리소스 폴더에 있는 UIPanelType 파일을 가지고 패널들을 구성하는 메소드
    /// </summary>
    private void ParseUIPanelTypeJson()
    {
        panelPathDict = new Dictionary<UIPanelType, string>(); 

        TextAsset ta = Resources.Load<TextAsset>("UIPanelType");
        if (ta == null)
        {
            Debug.LogError("UIManager: UIPanelType.json not found in Resources.");
            return;
        }

        UIPanelTypeJson jsonObject = JsonUtility.FromJson<UIPanelTypeJson>(ta.text);
        if (jsonObject?.infoList == null)
            return;

        foreach (UIPanelInfo info in jsonObject.infoList)
        {
            if (info == null || string.IsNullOrEmpty(info.path))
                continue;

            if (!System.Enum.TryParse(info.panelTypeString, true, out UIPanelType panelType))
            {
                Debug.LogWarning($"UIManager: unknown panel type '{info.panelTypeString}'.");
                continue;
            }

            if (panelPathDict.ContainsKey(panelType))
            {
                Debug.LogWarning($"UIManager: duplicate panel type '{panelType}'. Skipping.");
                continue;
            }

            panelPathDict.Add(panelType, info.path);
        }
    }
}
