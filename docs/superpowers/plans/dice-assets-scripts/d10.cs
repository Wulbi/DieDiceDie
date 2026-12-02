float H = 0.62f, R = 0.55f; int n = 5;
float c = Mathf.Cos(Mathf.PI / n);
float z = H * (1f - c) / (1f + c);
var top = new Vector3(0, H, 0); var bot = new Vector3(0, -H, 0);
var U = new Vector3[n]; var L = new Vector3[n];
for (int k = 0; k < n; k++) {
  float a = 2f * Mathf.PI * k / n, b = a + Mathf.PI / n;
  U[k] = new Vector3(R * Mathf.Cos(a), z, R * Mathf.Sin(a));
  L[k] = new Vector3(R * Mathf.Cos(b), -z, R * Mathf.Sin(b));
}
var verts = new System.Collections.Generic.List<Vector3>(); var norms = new System.Collections.Generic.List<Vector3>();
var uvs = new System.Collections.Generic.List<Vector2>(); var tris = new System.Collections.Generic.List<int>();
float maxPlanarErr = 0f;
System.Action<Vector3,Vector3,Vector3,Vector3> kite = (p0,p1,p2,p3) => {
  // p0 apex, p2 opposite; quad p0,p1,p2,p3
  var nrm = Vector3.Cross(p1 - p0, p3 - p0).normalized;
  var center = (p0+p1+p2+p3)/4f;
  if (Vector3.Dot(nrm, center) < 0) { var t = p1; p1 = p3; p3 = t; nrm = -nrm; }
  maxPlanarErr = Mathf.Max(maxPlanarErr, Mathf.Abs(Vector3.Dot(p2 - p0, nrm)));
  var ax = (p2 - p0).normalized; var ay = Vector3.Cross(nrm, ax);
  int i0 = verts.Count;
  foreach (var p in new[]{p0,p1,p2,p3}) { verts.Add(p); norms.Add(nrm); var d = p - center; uvs.Add(new Vector2(Vector3.Dot(d, ay)/ (2f*R) + 0.5f, Vector3.Dot(d, ax)/(2f*H) + 0.5f)); }
  // Unity front face = clockwise seen from outside -> outward normal = cross(b-a, c-a) pointing out means CCW; reverse winding
  tris.AddRange(new[]{ i0, i0+1, i0+2, i0, i0+2, i0+3 });
};
for (int k = 0; k < n; k++) {
  kite(top, U[k], L[k], U[(k+1)%n]);
  kite(bot, L[k], U[(k+1)%n], L[(k+1)%n]);
}
var mesh = new Mesh(); mesh.name = "D10_Trapezohedron";
mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
mesh.RecalculateBounds(); mesh.RecalculateTangents();
// verify winding: triangle normal from winding (Unity CW) should match stored normal
int bad = 0; var tv = mesh.triangles;
for (int i = 0; i < tv.Length; i += 3) { var wn = Vector3.Cross(verts[tv[i+1]]-verts[tv[i]], verts[tv[i+2]]-verts[tv[i]]); if (Vector3.Dot(wn, norms[tv[i]]) < 0) bad++; }
string path = "Assets/Art/Dice/Meshes/D10_Trapezohedron.asset";
var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
if (existing != null) { existing.Clear(); EditorUtility.CopySerialized(mesh, existing); mesh = existing; } else AssetDatabase.CreateAsset(mesh, path);
AssetDatabase.SaveAssets();
var parent = GameObject.Find("Dice_Source").transform;
var specs = new[]{ new object[]{"D10_Source", "Dice_D10_Green", 0f}, new object[]{"D100_Source", "Dice_D100_Onyx", 4.8f} };
foreach (var s in specs) {
  var old = GameObject.Find((string)s[0]); if (old) UnityEngine.Object.DestroyImmediate(old);
  var go = new GameObject((string)s[0]); go.transform.SetParent(parent, false); go.transform.localPosition = new Vector3((float)s[2], 0.7f, 0);
  go.AddComponent<MeshFilter>().sharedMesh = mesh;
  go.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Dice/Materials/"+s[1]+".mat");
}
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(parent.gameObject.scene);
return "z="+z+" planarErr="+maxPlanarErr+" badWinding="+bad+" tris="+tv.Length/3+" bounds="+mesh.bounds.size.ToString("F3");
