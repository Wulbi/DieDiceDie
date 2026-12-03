// execute_code body (MCP for Unity): lays out YachtPaperPanel as the tall left scorecard.
// Panel-relative y: heading 0.86-0.97 (YachtPaperPanel.Awake), StickerZone strip 0.825-0.855,
// PointZone 0.19-0.82, Forfeit 0.145-0.185, Total 0.04-0.14. Top and bottom offsets of 80 keep the Settings button and the
// bottom HUD (reroll icons + action buttons) free.

const string path = "Assets/Resources/UI/Panel/YachtPaperPanel.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
System.Func<string, UnityEngine.RectTransform> R = n => (UnityEngine.RectTransform)(n == null ? root.transform : root.transform.Find(n));
System.Action<UnityEngine.RectTransform, float, float, float, float> Place = (r, x0, y0, x1, y1) =>
{
    r.anchorMin = new UnityEngine.Vector2(x0, y0); r.anchorMax = new UnityEngine.Vector2(x1, y1);
    r.pivot = new UnityEngine.Vector2(0.5f, 0.5f);
    r.offsetMin = r.offsetMax = UnityEngine.Vector2.zero;
};
var rt = R(null);
rt.anchorMin = new UnityEngine.Vector2(0f, 0f); rt.anchorMax = new UnityEngine.Vector2(0.22f, 1f);
rt.offsetMin = new UnityEngine.Vector2(16f, 80f); rt.offsetMax = new UnityEngine.Vector2(0f, -80f);
Place(R("PointZone"), 0.06f, 0.19f, 0.94f, 0.82f);
Place(R("StickerZone"), 0.06f, 0.825f, 0.94f, 0.855f);
Place(R("TotalLabel"), 0.06f, 0.04f, 0.46f, 0.14f);
Place(R("TotalNumber"), 0.46f, 0.04f, 0.94f, 0.14f);
Place(R("GameEndButton"), 0.06f, 0.145f, 0.94f, 0.185f);
foreach (var n in new[] { "TotalLabel", "TotalNumber" })
{
    var t = R(n).GetComponent<TMPro.TMP_Text>();
    t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = 40f;
}
R("TotalLabel").GetComponent<TMPro.TMP_Text>().alignment = TMPro.TextAlignmentOptions.Left;
R("TotalNumber").GetComponent<TMPro.TMP_Text>().alignment = TMPro.TextAlignmentOptions.Right;
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
return "saved";
