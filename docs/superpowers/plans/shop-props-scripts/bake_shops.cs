// Bake "Shops (UModelerX source)/<Shop>" (DiceWorkshop scene) into Assets/Art/Shops/Prefabs/<Shop>.prefab.
// EDIT BELOW THE MAIN METHOD: `Targets` (shops to bake), `ColliderExclude` (parts the root BoxCollider must not cover)
// and `CapsuleParts` (direct parts that get their own Y-axis CapsuleCollider fitted to their bounds, e.g. clickable pencils).
// - Source contract: <Shop>/<Part>[/<SubPart>...]; groups are parts, shapes are leaves. A part's mesh = its DIRECT shape
//   children merged in the part's local space (one submesh per material). A part without direct shapes is an empty GameObject.
// - Prefab: root at the shop group's origin, one child per part (same local TRS), MeshFilter/MeshRenderer only, plus one BoxCollider on the root.
// - Re-bake keeps GUIDs: meshes are CopySerialized into the existing asset, prefabs are saved over the same path.
// - box/cylinder get the casino rounded-corner rebuild; UV3 = position-averaged normals (outline continuity).
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.name != "DiceWorkshop") return "active scene is " + scene.name + ", expected DiceWorkshop";
GameObject srcGo = null;
foreach (var r in scene.GetRootGameObjects()) if (r.name.StartsWith("Shops (UModelerX")) srcGo = r;
if (srcGo == null) return "missing 'Shops (UModelerX source)'";
srcGo.SetActive(true);
var sb = new System.Text.StringBuilder();
foreach (var f in new string[] { "Assets/Art/Shops", "Assets/Art/Shops/Meshes", "Assets/Art/Shops/Prefabs" })
  if (!AssetDatabase.IsValidFolder(f)) { var i = f.LastIndexOf('/'); AssetDatabase.CreateFolder(f.Substring(0, i), f.Substring(i + 1)); }
TotalVerts = 0; RoundedCount = 0;
int baked = 0;
GameObject go = null;
try {
  foreach (var shopName in Targets) {
    var shopT = srcGo.transform.Find(shopName);
    if (shopT == null) { sb.AppendLine("MISSING SOURCE " + shopName); continue; }
    { string[] pre; if (ColliderExclude.TryGetValue(shopName, out pre)) foreach (var en in pre) if (shopT.Find(en) == null) { srcGo.SetActive(false); return sb + "FAIL " + shopName + ": exclude part not found: " + en + " (nothing written for this shop)"; } }
    go = new GameObject(shopName);
    foreach (Transform part in shopT) BakePart(part, go.transform, shopName + "_" + part.name);
    // root BoxCollider = union of every renderer except the excluded parts, in root-local space
    var excl = new System.Collections.Generic.List<Transform>();
    string[] exNames; if (ColliderExclude.TryGetValue(shopName, out exNames)) foreach (var en in exNames) { var et = go.transform.Find(en); if (et != null) excl.Add(et); else { UnityEngine.Object.DestroyImmediate(go); srcGo.SetActive(false); return sb + "FAIL " + shopName + ": exclude part not found: " + en + " (prefab not saved)"; } }
    bool any = false; Bounds cb = new Bounds();
    foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) {
      bool skip = false; foreach (var et in excl) if (mf.transform == et || mf.transform.IsChildOf(et)) skip = true;
      if (skip || mf.sharedMesh == null) continue;
      var m = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix; var mb = mf.sharedMesh.bounds;
      for (int k = 0; k < 8; k++) {
        var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
        if (!any) { cb = new Bounds(p, Vector3.zero); any = true; } else cb.Encapsulate(p);
      }
    }
    if (any) { var bc = go.AddComponent<BoxCollider>(); bc.center = cb.center; bc.size = cb.size; }
    string[] capNames; if (CapsuleParts.TryGetValue(shopName, out capNames)) foreach (var cn in capNames) {
      var ct = go.transform.Find(cn);
      if (ct == null) { UnityEngine.Object.DestroyImmediate(go); srcGo.SetActive(false); return sb + "FAIL " + shopName + ": capsule part not found: " + cn + " (prefab not saved)"; }
      bool ca = false; Bounds lb = new Bounds();
      foreach (var mf in ct.GetComponentsInChildren<MeshFilter>(true)) {
        if (mf.sharedMesh == null) continue;
        var m = ct.worldToLocalMatrix * mf.transform.localToWorldMatrix; var mb = mf.sharedMesh.bounds;
        for (int k = 0; k < 8; k++) {
          var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
          if (!ca) { lb = new Bounds(p, Vector3.zero); ca = true; } else lb.Encapsulate(p);
        }
      }
      var cc = ct.gameObject.AddComponent<CapsuleCollider>(); cc.direction = 1;
      cc.center = lb.center; cc.height = lb.size.y; cc.radius = Mathf.Max(lb.size.x, lb.size.z) * 0.5f;
      sb.AppendLine(shopName + "/" + cn + " capsule " + lb.center.ToString("F4") + " h " + lb.size.y.ToString("F4") + " r " + cc.radius.ToString("F4"));
    }
    PrefabUtility.SaveAsPrefabAsset(go, "Assets/Art/Shops/Prefabs/" + shopName + ".prefab");
    UnityEngine.Object.DestroyImmediate(go); go = null;
    baked++;
    sb.AppendLine(shopName + " collider " + cb.center.ToString("F4") + " size " + cb.size.ToString("F4"));
  }
} finally {
  // a temporary Shop_* root must never survive an exception; the source root always goes back to inactive
  if (go != null) UnityEngine.Object.DestroyImmediate(go);
  srcGo.SetActive(false);
}
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
AssetDatabase.SaveAssets();
sb.AppendLine("rounded=" + RoundedCount);
sb.AppendLine("baked=" + baked + " verts=" + TotalVerts);
return sb.ToString();
}

static readonly string[] Targets = { "Shop_DiceGacha", "Shop_PencilSharpener", "Shop_StickerPrinter" };
static readonly System.Collections.Generic.Dictionary<string, string[]> ColliderExclude = new System.Collections.Generic.Dictionary<string, string[]> {
  { "Shop_PencilSharpener", new string[] { "ScoreSheet", "Pencil_Number", "Pencil_Special", "Pencil_Face" } },
  { "Shop_StickerPrinter", new string[] { "PaperStrip" } },
};
static readonly System.Collections.Generic.Dictionary<string, string[]> CapsuleParts = new System.Collections.Generic.Dictionary<string, string[]> {
  { "Shop_PencilSharpener", new string[] { "Pencil_Number", "Pencil_Special", "Pencil_Face" } },
};
static int TotalVerts = 0;
static int RoundedCount = 0;

static GameObject BakePart(Transform srcGroup, Transform dstParent, string meshName) {
  var go = new GameObject(srcGroup.name);
  go.transform.SetParent(dstParent, false);
  go.transform.localPosition = srcGroup.localPosition; go.transform.localRotation = srcGroup.localRotation; go.transform.localScale = srcGroup.localScale;
  var shapes = new System.Collections.Generic.List<MeshRenderer>();
  foreach (Transform c in srcGroup) {
    var mr = c.GetComponent<MeshRenderer>(); var mf = c.GetComponent<MeshFilter>();
    if (mr != null && mf != null && mf.sharedMesh != null) shapes.Add(mr);
  }
  if (shapes.Count > 0) {
    Material[] mats;
    var mesh = BuildMesh(meshName, srcGroup, shapes, out mats);
    go.AddComponent<MeshFilter>().sharedMesh = mesh;
    go.AddComponent<MeshRenderer>().sharedMaterials = mats;
  }
  foreach (Transform c in srcGroup) if (c.GetComponent<MeshRenderer>() == null) BakePart(c, go.transform, meshName + "_" + c.name);
  return go;
}

static Mesh BuildMesh(string name, Transform space, System.Collections.Generic.List<MeshRenderer> shapes, out Material[] matsOut) {
  var mats = new System.Collections.Generic.List<Material>();
  var tris = new System.Collections.Generic.List<System.Collections.Generic.List<int>>();
  var V = new System.Collections.Generic.List<Vector3>(); var N = new System.Collections.Generic.List<Vector3>(); var U = new System.Collections.Generic.List<Vector2>();
  foreach (var mr in shapes) {
    var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
    Component shape = null;
    foreach (var c in mr.GetComponents<Component>()) if (c != null && c.GetType().Name == "UMXParametricShape") shape = c;
    if (shape != null && mesh.subMeshCount == 1) { var rd = Rounded(shape, mesh, mr.name); if (rd != null) { mesh = rd; RoundedCount++; } }
    var L = space.worldToLocalMatrix * mr.transform.localToWorldMatrix;
    bool flip = L.determinant < 0f;
    var v = mesh.vertices; var n = mesh.normals; var uv = mesh.uv;
    bool hasN = n.Length == v.Length, hasUV = uv.Length == v.Length;
    var sm = mr.sharedMaterials;
    for (int s = 0; s < mesh.subMeshCount; s++) {
      var mat = sm[Mathf.Min(s, sm.Length - 1)];
      int mi = mats.IndexOf(mat);
      if (mi < 0) { mi = mats.Count; mats.Add(mat); tris.Add(new System.Collections.Generic.List<int>()); }
      var map = new System.Collections.Generic.Dictionary<int, int>();
      var t = mesh.GetTriangles(s);
      for (int i = 0; i < t.Length; i += 3) {
        for (int k = 0; k < 3; k++) {
          int oi = t[i + (flip ? 2 - k : k)]; int ni;
          if (!map.TryGetValue(oi, out ni)) {
            ni = V.Count; map[oi] = ni;
            V.Add(L.MultiplyPoint3x4(v[oi]));
            N.Add(hasN ? L.MultiplyVector(n[oi]).normalized : Vector3.up);
            U.Add(hasUV ? uv[oi] : Vector2.zero);
          }
          tris[mi].Add(ni);
        }
      }
    }
  }
  var outM = new Mesh(); outM.name = name;
  if (V.Count > 65000) outM.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
  outM.SetVertices(V); outM.SetNormals(N); outM.SetUVs(0, U);
  outM.subMeshCount = mats.Count;
  for (int i = 0; i < mats.Count; i++) outM.SetTriangles(tris[i], i);
  outM.RecalculateBounds(); outM.RecalculateTangents();
  SmoothNormalsToUV3(outM, 28000f);
  string p = "Assets/Art/Shops/Meshes/" + name + ".asset";
  var existing = AssetDatabase.LoadAssetAtPath<Mesh>(p);
  if (existing != null) { existing.Clear(); EditorUtility.CopySerialized(outM, existing); outM = existing; } else AssetDatabase.CreateAsset(outM, p);
  TotalVerts += outM.vertexCount;
  matsOut = mats.ToArray();
  return outM;
}

static float S = 1f;
static float Thin = 0.008f;
static bool CasinoExclusions = false;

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
    if ((size - single.size).magnitude > 1e-3f) return null;
    float minDim = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
    if (type == 0) {
      if (minDim < Thin) return null;
      float r = Mathf.Clamp(0.25f * minDim, 0.003f * S, 0.03f * S); r = Mathf.Min(r, 0.45f * minDim);
      AddRoundedBox(V, N, U, T, (mn + mx) * 0.5f, size * 0.5f, r, 3);
    } else {
      float Rr = size.x * 0.5f, H = size.y;
      if (Mathf.Min(Rr, H) < 0.75f * Thin) return null;
      float c = Mathf.Clamp(0.25f * Mathf.Min(Rr, H), 0.002f * S, 0.02f * S); c = Mathf.Min(c, 0.45f * Mathf.Min(Rr, H));
      AddRoundedCylinder(V, N, U, T, new Vector3((mn.x + mx.x) * 0.5f, mn.y, (mn.z + mx.z) * 0.5f), Rr, H, c, Mathf.Max(disk, 8), 3);
    }
  }
  var m = new Mesh(); m.name = name + (type == 0 ? "_rbox" : "_rcyl");
  m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
  m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0); m.RecalculateBounds();
  return m;
}

static void AddRoundedBox(System.Collections.Generic.List<Vector3> V, System.Collections.Generic.List<Vector3> N, System.Collections.Generic.List<Vector2> U, System.Collections.Generic.List<int> T, Vector3 Cc, Vector3 E, float r, int n) {
  Vector3 I = E - new Vector3(r, r, r);
  var Sx = new float[3][];
  for (int a = 0; a < 3; a++) {
    var l = new System.Collections.Generic.List<float>();
    for (int k = n; k >= 1; k--) l.Add(-(I[a] + r * Mathf.Tan(Mathf.PI * 0.25f * k / n)));
    l.Add(-I[a]); l.Add(I[a]);
    for (int k = 1; k <= n; k++) l.Add(I[a] + r * Mathf.Tan(Mathf.PI * 0.25f * k / n));
    Sx[a] = l.ToArray();
  }
  for (int axis = 0; axis < 3; axis++) for (int sg = -1; sg <= 1; sg += 2) {
    int t1 = (axis + 1) % 3, t2 = (axis + 2) % 3;
    int baseIdx = V.Count; int c1 = Sx[t1].Length, c2 = Sx[t2].Length;
    for (int j = 0; j < c2; j++) for (int i = 0; i < c1; i++) {
      Vector3 p = Vector3.zero; p[axis] = sg * E[axis]; p[t1] = Sx[t1][i]; p[t2] = Sx[t2][j];
      Vector3 inner = new Vector3(Mathf.Clamp(p.x, -I.x, I.x), Mathf.Clamp(p.y, -I.y, I.y), Mathf.Clamp(p.z, -I.z, I.z));
      Vector3 nn = (p - inner).normalized;
      V.Add(Cc + inner + nn * r); N.Add(nn);
      U.Add(new Vector2(p[t1], p[t2]));
    }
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

static void AddRoundedCylinder(System.Collections.Generic.List<Vector3> V, System.Collections.Generic.List<Vector3> N, System.Collections.Generic.List<Vector2> U, System.Collections.Generic.List<int> T, Vector3 B, float Rr, float H, float c, int seg, int n) {
  var px = new System.Collections.Generic.List<float>(); var py = new System.Collections.Generic.List<float>();
  var nx = new System.Collections.Generic.List<float>(); var ny = new System.Collections.Generic.List<float>();
  px.Add(0); py.Add(0); nx.Add(0); ny.Add(-1);
  px.Add(Rr - c); py.Add(0); nx.Add(0); ny.Add(-1);
  for (int k = 1; k <= n; k++) { float a = Mathf.Deg2Rad * (-90f + 90f * k / n); px.Add(Rr - c + c * Mathf.Cos(a)); py.Add(c + c * Mathf.Sin(a)); nx.Add(Mathf.Cos(a)); ny.Add(Mathf.Sin(a)); }
  for (int k = 0; k <= n; k++) { float a = Mathf.Deg2Rad * (90f * k / n); px.Add(Rr - c + c * Mathf.Cos(a)); py.Add(H - c + c * Mathf.Sin(a)); nx.Add(Mathf.Cos(a)); ny.Add(Mathf.Sin(a)); }
  px.Add(0); py.Add(H); nx.Add(0); ny.Add(1);
  int Pc = px.Count; float total = 0; var acc = new float[Pc];
  for (int j = 1; j < Pc; j++) { total += Mathf.Sqrt((px[j]-px[j-1])*(px[j]-px[j-1]) + (py[j]-py[j-1])*(py[j]-py[j-1])); acc[j] = total; }
  int baseIdx = V.Count;
  for (int j = 0; j < Pc; j++) for (int i = 0; i <= seg; i++) {
    float th = 2f * Mathf.PI * i / seg; float cs = Mathf.Cos(th), sn = Mathf.Sin(th);
    V.Add(B + new Vector3(px[j] * cs, py[j], px[j] * sn));
    N.Add(new Vector3(nx[j] * cs, ny[j], nx[j] * sn).normalized);
    U.Add(new Vector2((float)i / seg, acc[j] / total));
  }
  for (int j = 0; j < Pc - 1; j++) for (int i = 0; i < seg; i++) {
    int a = baseIdx + j * (seg + 1) + i, b = a + 1, cc = a + seg + 1, d = cc + 1;
    T.Add(a); T.Add(cc); T.Add(b); T.Add(b); T.Add(cc); T.Add(d);
  }
}

// q = quantization per mesh unit (28000 for meters == the old 1e-3 world-unit grid at scale 28)
static void SmoothNormalsToUV3(Mesh mesh, float q) {
  var v = mesh.vertices; var nrm = mesh.normals;
  var acc = new System.Collections.Generic.Dictionary<Vector3Int, Vector3>();
  var keys = new Vector3Int[v.Length];
  for (int i = 0; i < v.Length; i++) {
    var k = new Vector3Int(Mathf.RoundToInt(v[i].x * q), Mathf.RoundToInt(v[i].y * q), Mathf.RoundToInt(v[i].z * q));
    keys[i] = k; Vector3 s; acc.TryGetValue(k, out s); acc[k] = s + nrm[i];
  }
  var outN = new System.Collections.Generic.List<Vector3>(v.Length);
  for (int i = 0; i < v.Length; i++) { var s = acc[keys[i]]; outN.Add(s.sqrMagnitude > 1e-8f ? s.normalized : nrm[i]); }
  mesh.SetUVs(3, outN);
