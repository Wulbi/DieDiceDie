// Outline-ready meshes for the gameplay dice prefabs (toon outline reads smoothed normals from UV3).
// Dice_d6_LP lives in a third-party FBX, so a copy with UV3 is saved to Assets/Art/Dice/Meshes/Dice_d6_Outline.asset
// and EmptyDice / BlackEmptyDice point their MeshFilter at it (BoxCollider untouched).
// D8Octahedron.asset is the project's own mesh asset, so UV3 is added in place (its MeshCollider keeps using it).
var sb = new System.Text.StringBuilder();
var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/EmptyDice.prefab").GetComponent<MeshFilter>().sharedMesh;
var copy = UnityEngine.Object.Instantiate(src); copy.name = "Dice_d6_Outline";
Smooth(copy);
string outPath = "Assets/Art/Dice/Meshes/Dice_d6_Outline.asset";
var existing = AssetDatabase.LoadAssetAtPath<Mesh>(outPath);
if (existing != null) { existing.Clear(); EditorUtility.CopySerialized(copy, existing); copy = existing; } else AssetDatabase.CreateAsset(copy, outPath);
sb.AppendLine("d6 copy v=" + copy.vertexCount + " sub=" + copy.subMeshCount + " uv3=" + copy.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord3));
foreach (var p in new string[]{"Assets/Prefab/EmptyDice.prefab", "Assets/Prefab/BlackEmptyDice.prefab"}) {
  var root = PrefabUtility.LoadPrefabContents(p);
  root.GetComponent<MeshFilter>().sharedMesh = copy;
  PrefabUtility.SaveAsPrefabAsset(root, p);
  PrefabUtility.UnloadPrefabContents(root);
  sb.AppendLine("repointed " + p);
}
var d8 = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Prefab/D8Octahedron.asset");
Smooth(d8); EditorUtility.SetDirty(d8);
sb.AppendLine("d8 uv3=" + d8.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord3));
AssetDatabase.SaveAssets();
return sb.ToString();
}
static void Smooth(Mesh mesh) {
  var v = mesh.vertices; var nrm = mesh.normals;
  var b = mesh.bounds; float q = 1000f / Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
  var acc = new System.Collections.Generic.Dictionary<Vector3Int, Vector3>();
  var keys = new Vector3Int[v.Length];
  for (int i = 0; i < v.Length; i++) {
    var k = new Vector3Int(Mathf.RoundToInt(v[i].x * q), Mathf.RoundToInt(v[i].y * q), Mathf.RoundToInt(v[i].z * q));
    keys[i] = k; Vector3 s; acc.TryGetValue(k, out s); acc[k] = s + nrm[i];
  }
  var outN = new System.Collections.Generic.List<Vector3>(v.Length);
  for (int i = 0; i < v.Length; i++) { var s = acc[keys[i]]; outN.Add(s.sqrMagnitude > 1e-8f ? s.normalized : nrm[i]); }
  mesh.SetUVs(3, outN);
