// Updates only the five BoxColliders of DiceTray_Casino.prefab (10x10 felt). Values match bake_tray.cs.
string path = "Assets/Art/Dice/Prefabs/DiceTray_Casino.prefab";
var table = new System.Collections.Generic.Dictionary<string, Vector3[]> {
  {"Floor",  new[]{ new Vector3(0,-0.1f,0),         new Vector3(10.5f,0.2f,10.5f) }},
  {"Wall_N", new[]{ new Vector3(0,0.59f,5.125f),    new Vector3(10.5f,1.22f,0.25f) }},
  {"Wall_S", new[]{ new Vector3(0,0.59f,-5.125f),   new Vector3(10.5f,1.22f,0.25f) }},
  {"Wall_E", new[]{ new Vector3(5.125f,0.59f,0),    new Vector3(0.25f,1.22f,10f) }},
  {"Wall_W", new[]{ new Vector3(-5.125f,0.59f,0),   new Vector3(0.25f,1.22f,10f) }},
};
var root = PrefabUtility.LoadPrefabContents(path);
var sb = new System.Text.StringBuilder();
try {
  var cols = root.transform.Find("Colliders");
  foreach (var kv in table) {
    var bc = cols.Find(kv.Key).GetComponent<BoxCollider>();
    bc.center = kv.Value[0]; bc.size = kv.Value[1];
  }
  PrefabUtility.SaveAsPrefabAsset(root, path);
} finally { PrefabUtility.UnloadPrefabContents(root); }
var chk = PrefabUtility.LoadPrefabContents(path);
foreach (var bc in chk.GetComponentsInChildren<BoxCollider>(true)) sb.AppendLine(bc.name + " c=" + bc.center.ToString("F3") + " s=" + bc.size.ToString("F3"));
PrefabUtility.UnloadPrefabContents(chk);
return sb.ToString();
