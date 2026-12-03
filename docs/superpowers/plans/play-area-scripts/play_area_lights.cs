// execute_code body (MCP for Unity). Creates/updates PlayArea/Lighting (Key_Spot + Fill). Tray-local positions.
var area = GameObject.Find("PlayArea");
if (area == null) return "no PlayArea";
var lt = area.transform.Find("Lighting");
if (lt == null) { var g = new GameObject("Lighting"); g.transform.SetParent(area.transform, false); lt = g.transform; }
float keyInt = 1300f, keyRange = 40f, keyAngle = 60f, keyInner = 35f, keyY = 25f, keyZ = 1.2f;
float fillInt = 100f, fillRange = 30f;
System.Func<string, LightType, Light> Get = (n, t) => {
    var tr = lt.Find(n); GameObject go;
    if (tr == null) { go = new GameObject(n); go.transform.SetParent(lt, false); go.AddComponent<Light>(); } else go = tr.gameObject;
    var l = go.GetComponent<Light>(); l.type = t; return l;
};
var key = Get("Key_Spot", LightType.Spot);
key.transform.localPosition = new Vector3(0f, keyY, keyZ);
key.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
key.color = new Color(1f, 0.86f, 0.66f); key.range = keyRange; key.spotAngle = keyAngle; key.innerSpotAngle = keyInner;
key.intensity = keyInt; key.shadows = LightShadows.Soft;
var fill = Get("Fill", LightType.Point);
fill.transform.localPosition = new Vector3(0f, 18f, -8f);
fill.color = new Color(1f, 0.8f, 0.6f); fill.range = fillRange; fill.intensity = fillInt; fill.shadows = LightShadows.None;
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.EditorUtility.SetDirty(area);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "lights set";
