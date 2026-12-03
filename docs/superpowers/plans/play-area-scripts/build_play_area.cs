// execute_code body (MCP for Unity). Builds the separate PlayArea in Game.unity.
var sb = new System.Text.StringBuilder();
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.name != "Game") return "active scene is " + scene.name;
if (GameObject.Find("PlayArea") != null) return "already built";

var tableSrc = GameObject.Find("Casino_Environment").transform.Find("Casino/YachtArea/YachtTable");
var tray = GameObject.Find("DiceTray");
var cam = GameObject.Find("Main Camera");
Vector3 trayOld = tray.transform.position;                       // (-1.1,0,0)
var tableR = tableSrc.GetComponentsInChildren<Renderer>(true);
Bounds tb = tableR[0].bounds; foreach (var r in tableR) tb.Encapsulate(r.bounds);
Vector3 offset = trayOld - tb.center; offset.y = 0f;             // table centre -> tray centre (horizontal)

// 1. root
var area = new GameObject("PlayArea");
area.transform.position = new Vector3(1000f, 0f, 0f);

// 2. table copy (renderer only)
var table = (GameObject)UnityEngine.Object.Instantiate(tableSrc.gameObject);
table.name = "PlayTable";
table.transform.SetParent(area.transform, true);
foreach (var l in table.GetComponentsInChildren<Light>(true)) UnityEngine.Object.DestroyImmediate(l.gameObject);
var kids = new System.Collections.Generic.List<Transform>();
foreach (Transform c in table.transform) kids.Add(c);
foreach (var c in kids) if (c.GetComponentsInChildren<Renderer>(true).Length == 0) UnityEngine.Object.DestroyImmediate(c.gameObject);

// 3. place table so tray centre sits at table centre; keep world y/rotation/scale
Vector3 p = tableSrc.position;
// table bounds centre goes to the tray centre (= PlayArea origin); bounds centre-to-pivot offset is kept
table.transform.position = new Vector3(area.transform.position.x + (p.x - tb.center.x), p.y, area.transform.position.z + (p.z - tb.center.z));
table.transform.rotation = tableSrc.rotation;
table.transform.localScale = tableSrc.lossyScale;   // Instantiate drops the Casino parent's x28 scale (PlayArea scale is 1)
table.SetActive(true);

// 5 (prep). background tray prefab path from the existing instance
var casinoChild = tray.transform.Find("DiceTray_Casino");
var prefabSrc = PrefabUtility.GetCorrespondingObjectFromSource(casinoChild.gameObject);
if (prefabSrc == null) return "DiceTray_Casino is not a prefab instance";

// 4. move DiceTray
tray.transform.SetParent(area.transform, false);
tray.transform.localPosition = Vector3.zero;

// 5. background tray (mesh only)
var bg = new GameObject("DiceTray_Background");
bg.transform.position = trayOld;
var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefabSrc, bg.transform);
inst.transform.localPosition = Vector3.zero;
var cols = inst.transform.Find("Colliders");
if (cols != null) UnityEngine.Object.DestroyImmediate(cols.gameObject);

// 6. camera
cam.transform.position = new Vector3(1000f, 14f, 1.2f);
cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

UnityEditor.EditorUtility.SetDirty(area);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
sb.AppendLine("built; table pos " + table.transform.position + " tray " + tray.transform.position + " bg " + bg.transform.position);
return sb.ToString();
