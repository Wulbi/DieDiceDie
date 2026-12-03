System.Func<float,float,float,Vector3> W = (x,y,z) => new Vector3(10.1f+28f*x, -22.01f+28f*y, 28f*z);
var old = GameObject.Find("Yacht_PlaySet"); if (old) UnityEngine.Object.DestroyImmediate(old);
var set = new GameObject("Yacht_PlaySet");
var tray = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Dice/Prefabs/DiceTray_Casino.prefab"));
tray.transform.SetParent(set.transform, false); tray.transform.position = new Vector3(-1.1f, 0, 0);
var diePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/EmptyDice.prefab");
var poses = new Vector3[]{ new Vector3(-3.4f,0,-1.2f), new Vector3(-1.6f,0,0.9f), new Vector3(0.2f,0,-0.6f), new Vector3(1.9f,0,1.3f), new Vector3(2.6f,0,-1.6f) };
var yaw = new float[]{ 12f, -25f, 40f, 5f, -60f };
var rots = new Vector3[]{ Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero, new Vector3(90,0,0) };
for (int i = 0; i < 5; i++) {
  var d = (GameObject)PrefabUtility.InstantiatePrefab(diePrefab); d.name = "DisplayDie_"+i; d.transform.SetParent(set.transform, false);
  d.transform.position = new Vector3(-1.1f,0,0) + poses[i] + new Vector3(0, 0.42f, 0);
  d.transform.rotation = Quaternion.Euler(0, yaw[i], 0) * Quaternion.Euler(rots[i]);
}
var lightRoot = GameObject.Find("Casino_Lighting");
var sOld = GameObject.Find("Table_Spot"); if (sOld) UnityEngine.Object.DestroyImmediate(sOld);
var sp = new GameObject("Table_Spot"); sp.transform.SetParent(lightRoot.transform, false); sp.transform.position = W(0,1.69f,0); sp.transform.rotation = Quaternion.Euler(90,0,0);
var l = sp.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 95; l.innerSpotAngle = 55; l.range = 2.6f*28f; l.intensity = 2000f; l.color = new Color(1f,0.86f,0.66f); l.shadows = LightShadows.Soft;
var cam = GameObject.Find("Presentation Camera");
cam.transform.position = W(0.2f, 1.2f, -0.95f); cam.transform.LookAt(W(-0.28f, 0.8f, 0.3f));
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(set.scene);
return "ok";
