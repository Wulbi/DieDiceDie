// Bake "Casino (UModelerX source)" into Casino_Environment.prefab.
// Boxes and cylinders are rebuilt as rounded shapes (uniform edge radius) at bake time,
// and every combined mesh gets position-averaged normals in UV3 for the toon outline pass.
string root = "Assets/Art/Casino/";
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
GameObject srcGo = null, envInst = null;
foreach (var r in scene.GetRootGameObjects()) { if (r.name.StartsWith("Casino (UModelerX")) srcGo = r; if (r.name == "Casino_Environment") envInst = r; }
if (srcGo == null || envInst == null) return "missing source or env instance";
var groups = new System.Collections.Generic.Dictionary<Material, System.Collections.Generic.List<CombineInstance>>();
int skipped = 0, roundedBox = 0, roundedCyl = 0, kept = 0;
foreach (var mr in srcGo.GetComponentsInChildren<MeshRenderer>(true)) {
  if (mr.GetComponent<TMPro.TMP_Text>() != null) { skipped++; continue; }
  var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) { skipped++; continue; }
  Mesh use = mf.sharedMesh;
  Component shape = null;
  foreach (var c in mr.GetComponents<Component>()) if (c.GetType().Name == "UMXParametricShape") shape = c;
  if (shape != null && use.subMeshCount == 1) {
    var rounded = Rounded(shape, use, mr.name);
    if (rounded != null) { use = rounded; if (rounded.name.EndsWith("_rbox")) roundedBox++; else roundedCyl++; }
    else { kept++; }
  }
  var mats = mr.sharedMaterials;
  for (int s = 0; s < use.subMeshCount; s++) {
    var m = mats[Mathf.Min(s, mats.Length-1)];
    if (!groups.ContainsKey(m)) groups[m] = new System.Collections.Generic.List<CombineInstance>();
    groups[m].Add(new CombineInstance{ mesh = use, subMeshIndex = s, transform = mr.transform.localToWorldMatrix });
  }
}
var prefabRoot = new GameObject("Casino_Environment");
var geo = new GameObject("Geometry"); geo.transform.SetParent(prefabRoot.transform, false);
var sb = new System.Text.StringBuilder(); int totalVerts = 0;
foreach (var kv in groups) {
  var mesh = new Mesh(); mesh.name = "Casino_" + kv.Key.name; mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
  mesh.CombineMeshes(kv.Value.ToArray(), true, true);
  mesh.RecalculateBounds(); mesh.RecalculateTangents();
  SmoothNormalsToUV3(mesh);
  string p = root + "Meshes/" + mesh.name + ".asset";
  var existing = AssetDatabase.LoadAssetAtPath<Mesh>(p);
  if (existing != null) { existing.Clear(); EditorUtility.CopySerialized(mesh, existing); mesh = existing; } else AssetDatabase.CreateAsset(mesh, p);
  var go = new GameObject(kv.Key.name); go.transform.SetParent(geo.transform, false);
  go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
  totalVerts += mesh.vertexCount; sb.Append(kv.Key.name + ":" + mesh.vertexCount + " ");
}
// carry over neon text, lights and post volume from the current prefab instance
foreach (Transform ch in envInst.transform) {
  if (ch.name == "Geometry") continue;
  var copy = UnityEngine.Object.Instantiate(ch.gameObject); copy.name = ch.name;
  copy.transform.SetParent(prefabRoot.transform, false);
  copy.transform.localPosition = ch.localPosition; copy.transform.localRotation = ch.localRotation; copy.transform.localScale = ch.localScale;
}
AssetDatabase.SaveAssets();
string prefabPath = root + "Prefabs/Casino_Environment.prefab";
PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
UnityEngine.Object.DestroyImmediate(prefabRoot);
// replace the scene instance with a clean one
int idx = envInst.transform.GetSiblingIndex();
UnityEngine.Object.DestroyImmediate(envInst);
var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), scene);
inst.transform.SetSiblingIndex(idx);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
return "materials=" + groups.Count + " verts=" + totalVerts + " roundedBox=" + roundedBox + " roundedCyl=" + roundedCyl + " keptShapes=" + kept + " skipped=" + skipped + "\n" + sb;
}

static float S = 1f;      // unit scale: 1 = meters (casino source), 28 = game units (tray)
static float Thin = 0.008f; // parts thinner than this keep their sharp edges

static bool CasinoExclusions = true; // room shell + textured score pad stay sharp

static bool Excluded(string n) {
  if (!CasinoExclusions) return false;
  return n == "Floor" || n == "Ceiling" || n.StartsWith("Wall_") || n.StartsWith("Wainscot_") || n == "YT_ScorePad";
}

static Mesh Rounded(Component shape, Mesh src, string name) {
  if (Excluded(name)) return null;
  var so = new SerializedObject(shape);
  int type = so.FindProperty("shapeType").intValue;
  if (type != 0 && type != 2) return null;
  var mrot = so.FindProperty("meshRotation").vector3Value; if (mrot.sqrMagnitude > 1e-6f) return null;
  var single = so.FindProperty("sourceAABB").boundsValue;
  int disk = 0;
  var it = so.GetIterator();
  while (it.Next(true)) { if (it.propertyType == SerializedPropertyType.Integer && it.name.ToLower().Contains("disk")) { disk = it.intValue; break; } }
  var verts = src.vertices;
  int per = type == 0 ? 24 : disk * 6;
  if (per <= 0 || verts.Length % per != 0) return null;
  int copies = verts.Length / per;
  var V = new System.Collections.Generic.List<Vector3>(); var N = new System.Collections.Generic.List<Vector3>(); var U = new System.Collections.Generic.List<Vector2>(); var T = new System.Collections.Generic.List<int>();
  for (int k = 0; k < copies; k++) {
    Vector3 mn = verts[k*per], mx = verts[k*per];
    for (int i = k*per; i < (k+1)*per; i++) { mn = Vector3.Min(mn, verts[i]); mx = Vector3.Max(mx, verts[i]); }
    Vector3 size = mx - mn;
    if ((size - single.size).magnitude > 1e-3f) return null; // chunk is not one axis-aligned copy
    float minDim = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
    if (type == 0) {
      if (minDim < Thin) return null;
      float r = Mathf.Clamp(0.25f * minDim, 0.003f * S, 0.03f * S); r = Mathf.Min(r, 0.45f * minDim);
      AddRoundedBox(V, N, U, T, (mn + mx) * 0.5f, size * 0.5f, r, 3);
    } else {
      float R = size.x * 0.5f, H = size.y;
      if (Mathf.Min(R, H) < 0.75f * Thin) return null;
      float c = Mathf.Clamp(0.25f * Mathf.Min(R, H), 0.002f * S, 0.02f * S); c = Mathf.Min(c, 0.45f * Mathf.Min(R, H));
      AddRoundedCylinder(V, N, U, T, new Vector3((mn.x + mx.x) * 0.5f, mn.y, (mn.z + mx.z) * 0.5f), R, H, c, Mathf.Max(disk, 8), 3);
    }
  }
  var m = new Mesh(); m.name = name + (type == 0 ? "_rbox" : "_rcyl");
  m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
  m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0); m.RecalculateBounds();
  return m;
}

static void AddRoundedBox(System.Collections.Generic.List<Vector3> V, System.Collections.Generic.List<Vector3> N, System.Collections.Generic.List<Vector2> U, System.Collections.Generic.List<int> T, Vector3 C, Vector3 E, float r, int n) {
  Vector3 I = E - new Vector3(r, r, r);
  var S = new float[3][];
  for (int a = 0; a < 3; a++) {
    var l = new System.Collections.Generic.List<float>();
    for (int k = n; k >= 1; k--) l.Add(-(I[a] + r * Mathf.Tan(Mathf.PI * 0.25f * k / n)));
    l.Add(-I[a]); l.Add(I[a]);
    for (int k = 1; k <= n; k++) l.Add(I[a] + r * Mathf.Tan(Mathf.PI * 0.25f * k / n));
    S[a] = l.ToArray();
  }
  for (int axis = 0; axis < 3; axis++) for (int sg = -1; sg <= 1; sg += 2) {
    int t1 = (axis + 1) % 3, t2 = (axis + 2) % 3;
    int baseIdx = V.Count; int c1 = S[t1].Length, c2 = S[t2].Length;
    for (int j = 0; j < c2; j++) for (int i = 0; i < c1; i++) {
      Vector3 p = Vector3.zero; p[axis] = sg * E[axis]; p[t1] = S[t1][i]; p[t2] = S[t2][j];
      Vector3 inner = new Vector3(Mathf.Clamp(p.x, -I.x, I.x), Mathf.Clamp(p.y, -I.y, I.y), Mathf.Clamp(p.z, -I.z, I.z));
      Vector3 nn = (p - inner).normalized;
      V.Add(C + inner + nn * r); N.Add(nn);
      U.Add(new Vector2(p[t1], p[t2]));
    }
    // winding: Unity front faces satisfy Cross(b-a, c-a) pointing outward
    Vector3 fn = Vector3.zero; fn[axis] = sg;
    Vector3 a0 = V[baseIdx], b0 = V[baseIdx + 1], d0 = V[baseIdx + c1];
    bool flip = Vector3.Dot(Vector3.Cross(d0 - a0, b0 - a0), fn) < 0;
    for (int j = 0; j < c2 - 1; j++) for (int i = 0; i < c1 - 1; i++) {
      int q = baseIdx + j * c1 + i, qb = q + 1, qc = q + c1, qd = qc + 1;
      if (!flip) { T.Add(q); T.Add(qc); T.Add(qb); T.Add(qb); T.Add(qc); T.Add(qd); }
      else { T.Add(q); T.Add(qb); T.Add(qc); T.Add(qb); T.Add(qd); T.Add(qc); }
    }
  }
}

static void AddRoundedCylinder(System.Collections.Generic.List<Vector3> V, System.Collections.Generic.List<Vector3> N, System.Collections.Generic.List<Vector2> U, System.Collections.Generic.List<int> T, Vector3 B, float R, float H, float c, int seg, int n) {
  var px = new System.Collections.Generic.List<float>(); var py = new System.Collections.Generic.List<float>();
  var nx = new System.Collections.Generic.List<float>(); var ny = new System.Collections.Generic.List<float>();
  px.Add(0); py.Add(0); nx.Add(0); ny.Add(-1);
  px.Add(R - c); py.Add(0); nx.Add(0); ny.Add(-1);
  for (int k = 1; k <= n; k++) { float a = Mathf.Deg2Rad * (-90f + 90f * k / n); px.Add(R - c + c * Mathf.Cos(a)); py.Add(c + c * Mathf.Sin(a)); nx.Add(Mathf.Cos(a)); ny.Add(Mathf.Sin(a)); }
  for (int k = 0; k <= n; k++) { float a = Mathf.Deg2Rad * (90f * k / n); px.Add(R - c + c * Mathf.Cos(a)); py.Add(H - c + c * Mathf.Sin(a)); nx.Add(Mathf.Cos(a)); ny.Add(Mathf.Sin(a)); }
  px.Add(0); py.Add(H); nx.Add(0); ny.Add(1);
  int P = px.Count; float total = 0; var acc = new float[P];
  for (int j = 1; j < P; j++) { total += Mathf.Sqrt((px[j]-px[j-1])*(px[j]-px[j-1]) + (py[j]-py[j-1])*(py[j]-py[j-1])); acc[j] = total; }
  int baseIdx = V.Count;
  for (int j = 0; j < P; j++) for (int i = 0; i <= seg; i++) {
    float th = 2f * Mathf.PI * i / seg; float cs = Mathf.Cos(th), sn = Mathf.Sin(th);
    V.Add(B + new Vector3(px[j] * cs, py[j], px[j] * sn));
    N.Add(new Vector3(nx[j] * cs, ny[j], nx[j] * sn).normalized);
    U.Add(new Vector2((float)i / seg, acc[j] / total));
  }
  for (int j = 0; j < P - 1; j++) for (int i = 0; i < seg; i++) {
    int a = baseIdx + j * (seg + 1) + i, b = a + 1, cc = a + seg + 1, d = cc + 1;
    T.Add(a); T.Add(cc); T.Add(b); T.Add(b); T.Add(cc); T.Add(d);
  }
}

static void SmoothNormalsToUV3(Mesh mesh) {
  var v = mesh.vertices; var nrm = mesh.normals;
  var acc = new System.Collections.Generic.Dictionary<Vector3Int, Vector3>();
  var keys = new Vector3Int[v.Length];
  for (int i = 0; i < v.Length; i++) {
    var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 1000f), Mathf.RoundToInt(v[i].y * 1000f), Mathf.RoundToInt(v[i].z * 1000f));
    keys[i] = k; Vector3 s; acc.TryGetValue(k, out s); acc[k] = s + nrm[i];
  }
  var outN = new System.Collections.Generic.List<Vector3>(v.Length);
  for (int i = 0; i < v.Length; i++) { var s = acc[keys[i]]; outN.Add(s.sqrMagnitude > 1e-8f ? s.normalized : nrm[i]); }
  mesh.SetUVs(3, outN);
