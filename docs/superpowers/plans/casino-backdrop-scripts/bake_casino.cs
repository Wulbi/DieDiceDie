string root = "Assets/Art/Casino/";
var casino = GameObject.Find("Casino").transform;
var groups = new System.Collections.Generic.Dictionary<Material, System.Collections.Generic.List<CombineInstance>>();
int skipped = 0;
foreach (var mr in casino.GetComponentsInChildren<MeshRenderer>()) {
  if (mr.GetComponent<TMPro.TMP_Text>() != null) { skipped++; continue; }
  var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) { skipped++; continue; }
  var mats = mr.sharedMaterials;
  for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) {
    var m = mats[Mathf.Min(s, mats.Length-1)];
    if (!groups.ContainsKey(m)) groups[m] = new System.Collections.Generic.List<CombineInstance>();
    groups[m].Add(new CombineInstance{ mesh = mf.sharedMesh, subMeshIndex = s, transform = mr.transform.localToWorldMatrix });
  }
}
var prefabRoot = new GameObject("Casino_Environment");
var geo = new GameObject("Geometry"); geo.transform.SetParent(prefabRoot.transform, false);
var sb = new System.Text.StringBuilder(); int totalVerts = 0;
foreach (var kv in groups) {
  var mesh = new Mesh(); mesh.name = "Casino_" + kv.Key.name; mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
  mesh.CombineMeshes(kv.Value.ToArray(), true, true);
  mesh.RecalculateBounds(); mesh.RecalculateTangents();
  string p = root + "Meshes/" + mesh.name + ".asset";
  var existing = AssetDatabase.LoadAssetAtPath<Mesh>(p);
  if (existing != null) { existing.Clear(); EditorUtility.CopySerialized(mesh, existing); mesh = existing; } else AssetDatabase.CreateAsset(mesh, p);
  var go = new GameObject(kv.Key.name); go.transform.SetParent(geo.transform, false);
  go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
  totalVerts += mesh.vertexCount; sb.Append(kv.Key.name + ":" + mesh.vertexCount + " ");
}
// neon text, lights, post volume
var nt = UnityEngine.Object.Instantiate(GameObject.Find("NS_Text")); nt.name = "NeonSign_Text"; nt.transform.SetParent(prefabRoot.transform, true);
var src = GameObject.Find("NS_Text").transform; nt.transform.position = src.position; nt.transform.rotation = src.rotation; nt.transform.localScale = src.lossyScale;
var lights = UnityEngine.Object.Instantiate(GameObject.Find("Casino_Lighting")); lights.name = "Lighting"; lights.transform.SetParent(prefabRoot.transform, true);
var vol = UnityEngine.Object.Instantiate(GameObject.Find("Casino_PostFX")); vol.name = "PostFX (global, needs camera post-processing)"; vol.transform.SetParent(prefabRoot.transform, true);
AssetDatabase.SaveAssets();
PrefabUtility.SaveAsPrefabAsset(prefabRoot, root + "Prefabs/Casino_Environment.prefab");
UnityEngine.Object.DestroyImmediate(prefabRoot);
return "materials=" + groups.Count + " verts=" + totalVerts + " skipped=" + skipped + "\n" + sb;
