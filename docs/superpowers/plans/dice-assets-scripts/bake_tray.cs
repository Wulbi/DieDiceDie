string root = "Assets/Art/Dice/";
var trayRoot = GameObject.Find("DiceTray_Source").transform;
var matOrder = new[]{"Tray_Felt","Tray_BlackLacquer","Tray_Gold"};
var parts = new System.Collections.Generic.List<CombineInstance>[3];
for (int i = 0; i < 3; i++) parts[i] = new System.Collections.Generic.List<CombineInstance>();
var w2l = trayRoot.worldToLocalMatrix;
foreach (var mr in trayRoot.GetComponentsInChildren<MeshRenderer>()) {
  int idx = System.Array.IndexOf(matOrder, mr.sharedMaterial.name);
  if (idx < 0) return "unknown material " + mr.sharedMaterial.name + " on " + mr.name;
  var mf = mr.GetComponent<MeshFilter>();
  for (int sm = 0; sm < mf.sharedMesh.subMeshCount; sm++)
    parts[idx].Add(new CombineInstance{ mesh = mf.sharedMesh, subMeshIndex = sm, transform = w2l * mr.transform.localToWorldMatrix });
}
var subs = new CombineInstance[3];
for (int i = 0; i < 3; i++) {
  var sub = new Mesh(); sub.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
  sub.CombineMeshes(parts[i].ToArray(), true, true);
  subs[i] = new CombineInstance{ mesh = sub, transform = Matrix4x4.identity };
}
var tray = new Mesh(); tray.name = "DiceTray_Casino"; tray.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
tray.CombineMeshes(subs, false, false);
tray.RecalculateBounds(); tray.RecalculateTangents();
string mpath = root+"Meshes/DiceTray_Casino.asset";
var existing = AssetDatabase.LoadAssetAtPath<Mesh>(mpath);
if (existing != null) { EditorUtility.CopySerialized(tray, existing); tray = existing; } else AssetDatabase.CreateAsset(tray, mpath);

var go = new GameObject("DiceTray_Casino");
go.AddComponent<MeshFilter>().sharedMesh = tray;
var mats = new Material[3]; for (int i = 0; i < 3; i++) mats[i] = AssetDatabase.LoadAssetAtPath<Material>(root+"Materials/"+matOrder[i]+".mat");
go.AddComponent<MeshRenderer>().sharedMaterials = mats;
var cols = new GameObject("Colliders"); cols.transform.SetParent(go.transform, false);
var boxes = new object[][]{
  new object[]{"Floor",  new Vector3(0,-0.1f,0),      new Vector3(10.5f,0.2f,10.5f)},
  new object[]{"Wall_N", new Vector3(0,0.59f,5.125f), new Vector3(10.5f,1.22f,0.25f)},
  new object[]{"Wall_S", new Vector3(0,0.59f,-5.125f),new Vector3(10.5f,1.22f,0.25f)},
  new object[]{"Wall_E", new Vector3(5.125f,0.59f,0), new Vector3(0.25f,1.22f,10f)},
  new object[]{"Wall_W", new Vector3(-5.125f,0.59f,0),new Vector3(0.25f,1.22f,10f)},
};
foreach (var b in boxes) {
  var c = new GameObject((string)b[0]); c.transform.SetParent(cols.transform, false);
  var bc = c.AddComponent<BoxCollider>(); bc.center = (Vector3)b[1]; bc.size = (Vector3)b[2];
}
PrefabUtility.SaveAsPrefabAsset(go, root+"Prefabs/DiceTray_Casino.prefab");
UnityEngine.Object.DestroyImmediate(go);
AssetDatabase.SaveAssets();
return "verts="+tray.vertexCount+" submeshes="+tray.subMeshCount+" bounds="+tray.bounds.size.ToString("F3")+" center="+tray.bounds.center.ToString("F3");
