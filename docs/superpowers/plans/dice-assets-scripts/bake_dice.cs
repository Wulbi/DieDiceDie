string root = "Assets/Art/Dice/";
var specs = new string[][]{
  new[]{"D4","D4_Source","Dice_D4_Red","faces"},
  new[]{"D6","D6_Source","Dice_D6_Ivory","axis"},
  new[]{"D8","D8_Source","Dice_D8_Indigo","faces"},
  new[]{"D10","D10_Source","Dice_D10_Green","faces"},
  new[]{"D12","D12_Source","Dice_D12_Amber","faces"},
  new[]{"D20","D20_Source","Dice_D20_Violet","faces"},
};
var sb = new System.Text.StringBuilder();
Mesh d10Baked = null;
System.Func<Mesh, System.Collections.Generic.List<Vector3>> faceNormals = m => {
  var list = new System.Collections.Generic.List<Vector3>(); var v = m.vertices; var t = m.triangles;
  for (int i = 0; i < t.Length; i += 3) {
    var n = Vector3.Cross(v[t[i+1]]-v[t[i]], v[t[i+2]]-v[t[i]]).normalized;
    bool found = false; foreach (var q in list) if (Vector3.Dot(q, n) > 0.999f) { found = true; break; }
    if (!found) list.Add(n);
  }
  return list;
};
foreach (var s in specs) {
  var src = GameObject.Find(s[1]);
  var srcMesh = src.GetComponent<MeshFilter>().sharedMesh;
  var m = UnityEngine.Object.Instantiate(srcMesh); m.name = s[0];
  var v = m.vertices; var nn = m.normals;
  // center on mean of unique positions
  var uniq = new System.Collections.Generic.List<Vector3>();
  foreach (var p in v) { bool f = false; foreach (var q in uniq) if ((q-p).sqrMagnitude < 1e-8f) { f = true; break; } if (!f) uniq.Add(p); }
  var c = Vector3.zero; foreach (var p in uniq) c += p; c /= uniq.Count;
  if (s[3] == "axis") c = m.bounds.center;
  for (int i = 0; i < v.Length; i++) v[i] -= c;
  m.vertices = v; m.RecalculateBounds();
  Quaternion rot = Quaternion.identity;
  if (s[3] == "faces") {
    var fn = faceNormals(m); Vector3 best = fn[0];
    foreach (var q in fn) if (q.y < best.y) best = q;
    rot = Quaternion.FromToRotation(best, Vector3.down);
  }
  for (int i = 0; i < v.Length; i++) { v[i] = rot * v[i]; }
  for (int i = 0; i < nn.Length; i++) { nn[i] = rot * nn[i]; }
  m.vertices = v; m.normals = nn; m.RecalculateBounds(); m.RecalculateTangents();
  string mpath = root+"Meshes/"+s[0]+".asset";
  var existing = AssetDatabase.LoadAssetAtPath<Mesh>(mpath);
  if (existing != null) { existing.Clear(); EditorUtility.CopySerialized(m, existing); m = existing; } else AssetDatabase.CreateAsset(m, mpath);
  if (s[0] == "D10") d10Baked = m;
  var fnFinal = s[3] == "axis" ? new System.Collections.Generic.List<Vector3>{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back} : faceNormals(m);
  var go = new GameObject(s[0]);
  go.AddComponent<MeshFilter>().sharedMesh = m;
  go.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(root+"Materials/"+s[2]+".mat");
  if (s[3] == "axis") go.AddComponent<BoxCollider>().size = m.bounds.size;
  else { var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = m; mc.convex = true; }
  PrefabUtility.SaveAsPrefabAsset(go, root+"Prefabs/"+s[0]+".prefab");
  UnityEngine.Object.DestroyImmediate(go);
  var ns = new System.Text.StringBuilder(); foreach (var q in fnFinal) ns.Append("("+q.x.ToString("F3")+","+q.y.ToString("F3")+","+q.z.ToString("F3")+") ");
  sb.AppendLine(s[0]+"|faces="+fnFinal.Count+"|verts="+m.vertexCount+"|bounds="+m.bounds.size.ToString("F3")+"|"+ns);
}
// D100: same mesh as D10, onyx material
{
  var go = new GameObject("D100");
  go.AddComponent<MeshFilter>().sharedMesh = d10Baked;
  go.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(root+"Materials/Dice_D100_Onyx.mat");
  var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = d10Baked; mc.convex = true;
  PrefabUtility.SaveAsPrefabAsset(go, root+"Prefabs/D100.prefab");
  UnityEngine.Object.DestroyImmediate(go);
  sb.AppendLine("D100|uses D10 mesh");
}
AssetDatabase.SaveAssets();
return sb.ToString();
