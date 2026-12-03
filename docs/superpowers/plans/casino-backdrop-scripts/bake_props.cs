// Bake "Casino (UModelerX source)" into one prefab per prop (Assets/Art/Casino/Prefabs/Props/)
// and rebuild Casino_Environment.prefab as a container of nested prop prefab instances.
// - Meshes are in meters, in the prop's own pivot space; the env keeps a "Casino" node (pos 10.1,-22.01,0, scale 28).
// - Boxes/cylinders get the same rounded rebuild as bake_casino2.cs; UV3 = position-averaged normals for the outline.
// - Repeated props (pillar, chandelier, stools, slot machine) are baked once and instanced; slot screens are a
//   "Screen" child whose material is overridden per instance (A/B/C repeat every 3 machines).
// - Fix: the Craps table used to stand through Pillar_3 (4.5, 6.8); it now sits by the right wall between pillars.
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
GameObject srcGo = null, envInst = null;
foreach (var r in scene.GetRootGameObjects()) { if (r.name.StartsWith("Casino (UModelerX")) srcGo = r; if (r.name == "Casino_Environment") envInst = r; }
if (srcGo == null || envInst == null) return "missing source or env instance";
var sb = new System.Text.StringBuilder();
var C = srcGo.transform;
W2C = C.worldToLocalMatrix;
var bg = C.Find("Background");
sb.AppendLine("Background local p=" + bg.localPosition + " r=" + bg.localEulerAngles + " s=" + bg.localScale);
// --- craps fix (source is the truth; generator note in the plan doc) ---
var craps = bg.Find("Craps");
craps.localPosition = new Vector3(6.5f, 0f, 4.4f); craps.localEulerAngles = new Vector3(0f, -75f, 0f);
EditorUtility.SetDirty(craps);

R = new System.Collections.Generic.Dictionary<string, MeshRenderer>();
UM = new System.Collections.Generic.Dictionary<MeshRenderer, Mesh>();
Used = new System.Collections.Generic.HashSet<string>();
int rb = 0, rc = 0;
foreach (var mr in srcGo.GetComponentsInChildren<MeshRenderer>(true)) {
  if (mr.GetComponent<TMPro.TMP_Text>() != null) continue;
  var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
  if (R.ContainsKey(mr.name)) sb.AppendLine("DUPLICATE " + mr.name);
  R[mr.name] = mr;
  Mesh use = mf.sharedMesh;
  Component shape = null;
  foreach (var c in mr.GetComponents<Component>()) if (c.GetType().Name == "UMXParametricShape") shape = c;
  if (shape != null && use.subMeshCount == 1) { var rd = Rounded(shape, use, mr.name); if (rd != null) { use = rd; if (rd.name.EndsWith("_rbox")) rb++; else rc++; } }
  UM[mr] = use;
}
sb.AppendLine("renderers=" + R.Count + " roundedBox=" + rb + " roundedCyl=" + rc);

if (!AssetDatabase.IsValidFolder("Assets/Art/Casino/Meshes/Props")) AssetDatabase.CreateFolder("Assets/Art/Casino/Meshes", "Props");
if (!AssetDatabase.IsValidFolder("Assets/Art/Casino/Prefabs/Props")) AssetDatabase.CreateFolder("Assets/Art/Casino/Prefabs", "Props");
var holder = new GameObject("__bake_holder");
holder.transform.position = C.position; holder.transform.rotation = C.rotation; holder.transform.localScale = C.lossyScale;
Holder = holder.transform;

// pivots
Matrix4x4 I = Matrix4x4.identity;
var roul = CM(bg.Find("Roulette")); var bj = CM(bg.Find("Blackjack")); var cr = CM(craps);
var slots = CM(bg.Find("Slots")); var bar = CM(bg.Find("Bar"));
var yt = CM(C.Find("YachtTable")); var gm = CM(C.Find("YachtTable/YT_GMChair"));
var slotsInv = slots.inverse;

var P = new System.Collections.Generic.Dictionary<string, GameObject>();
P["Casino_RoomShell"] = Prop("Casino_RoomShell", I, Names(n => R[n].transform.parent.name == "Room" && !n.StartsWith("Pillar")), null, null);
P["Casino_Pillar"] = Prop("Casino_Pillar", Pos(R["Pillar_0"]), new string[]{"Pillar_0","PillarBase_0","PillarCap_0","PillarRing_0"}, null, null);
for (int i = 1; i < 4; i++) foreach (var nm in new string[]{"Pillar_","PillarBase_","PillarCap_","PillarRing_"}) Used.Add(nm + i);
P["Casino_Chandelier"] = Prop("Casino_Chandelier", Matrix4x4.Translate(new Vector3(0f, 0.85f, 0f)) * Pos(R["Chain_0"]), new string[]{"Chain_0","ChRing_0","ChRing2_0","ChBulbs_0","ChBulbs2_0","ChBowl_0"}, null, null);
for (int i = 1; i < 3; i++) foreach (var nm in new string[]{"Chain_","ChRing_","ChRing2_","ChBulbs_","ChBulbs2_","ChBowl_"}) Used.Add(nm + i);
P["Casino_RouletteTable"] = Prop("Casino_RouletteTable", roul, Names(n => n.StartsWith("RL_") && !n.Contains("Stool")), null, null);
P["Casino_BlackjackTable"] = Prop("Casino_BlackjackTable", bj, Names(n => n.StartsWith("BJ_") && !n.Contains("Stool")), null, null);
P["Casino_CrapsTable"] = Prop("Casino_CrapsTable", cr, Names(n => n.StartsWith("CR_")), null, null);
P["Casino_Stool"] = Prop("Casino_Stool", TRn(CM(R["RL_StoolStem_0"].transform)), new string[]{"RL_StoolSeat_0","RL_StoolStem_0","RL_StoolBase_0"}, null, null);
foreach (var nm in Names(n => (n.StartsWith("RL_Stool") || n.StartsWith("BJ_Stool")))) Used.Add(nm);
P["Casino_BarStool"] = Prop("Casino_BarStool", TRn(CM(R["BR_StoolStem_0"].transform)), new string[]{"BR_StoolSeat_0","BR_StoolStem_0","BR_StoolBase_0"}, null, null);
foreach (var nm in Names(n => n.StartsWith("BR_Stool"))) Used.Add(nm);
P["Casino_Bar"] = Prop("Casino_Bar", bar, Names(n => n.StartsWith("BR_") && !n.Contains("Stool")), null, null);
System.Func<Vector3, bool> slot0 = cc => Mathf.Abs(slotsInv.MultiplyPoint3x4(cc).x) < 0.45f;
P["Casino_SlotMachine"] = Prop("Casino_SlotMachine", slots, new string[]{"SL_Cabinet","SL_Trim","SL_Topper","SL_TopperCap","SL_Panel","SL_Lever","SL_LeverKnob"}, slot0, "SL_Screen_0");
foreach (var nm in Names(n => n.StartsWith("SL_Screen_"))) Used.Add(nm);
P["Casino_SlotStool"] = Prop("Casino_SlotStool", TRn(CM(R["SL_StoolStem_0"].transform)), new string[]{"SL_Stool_0","SL_StoolStem_0"}, null, null);
foreach (var nm in Names(n => n.StartsWith("SL_Stool"))) Used.Add(nm);
P["Casino_Stanchions"] = Prop("Casino_Stanchions", Matrix4x4.Translate(new Vector3(0f, 0f, 1.65f)), Names(n => n.StartsWith("ST_")), null, null);
P["Casino_YachtTable"] = Prop("Casino_YachtTable", yt, Names(n => n.StartsWith("YT_") && !n.StartsWith("YT_Lamp") && !n.StartsWith("YT_Cup") && !n.StartsWith("YT_Chips") && n != "YT_ScorePad" && n != "YT_Pencil"), null, null);
P["Casino_PendantLamp"] = Prop("Casino_PendantLamp", yt * Matrix4x4.Translate(new Vector3(0f, 4.5f, 0f)), Names(n => n.StartsWith("YT_Lamp")), null, null);
P["Casino_DiceCup"] = Prop("Casino_DiceCup", yt * Matrix4x4.Translate(new Vector3(0.5f, 0.78f, 0.17f)), Names(n => n.StartsWith("YT_Cup")), null, null);
P["Casino_ScorePad"] = Prop("Casino_ScorePad", yt * Matrix4x4.Translate(new Vector3(0.22f, 0.78f, 0f)), new string[]{"YT_ScorePad","YT_Pencil"}, null, null);
P["Casino_ChipStacks"] = Prop("Casino_ChipStacks", yt * Matrix4x4.Translate(new Vector3(0.51f, 0.78f, -0.17f)), Names(n => n.StartsWith("YT_Chips")), null, null);
P["Casino_Armchair"] = Prop("Casino_Armchair", gm, Names(n => n.StartsWith("GMChair_")), null, null);
// neon sign: frame + underline + the TMP text from the current env instance
var signPivot = Matrix4x4.Translate(new Vector3(0f, 2.98f, 9.9f));
var signGo = PropObject("Casino_NeonSign", signPivot, Names(n => n.StartsWith("NS_")), null, null);
var oldText = envInst.transform.Find("NeonSign_Text");
var txt = UnityEngine.Object.Instantiate(oldText.gameObject); txt.name = "NeonSign_Text";
txt.transform.position = oldText.position; txt.transform.rotation = oldText.rotation; txt.transform.localScale = oldText.lossyScale;
txt.transform.SetParent(signGo.transform, true);
P["Casino_NeonSign"] = SavePrefab(signGo);

var missing = new System.Collections.Generic.List<string>();
foreach (var nm in R.Keys) if (!Used.Contains(nm)) missing.Add(nm);
sb.AppendLine("unassigned=" + missing.Count + " " + string.Join(",", missing.ToArray()));

// --- assemble the environment ---
var env = new GameObject("Casino_Environment");
var cas = new GameObject("Casino"); cas.transform.SetParent(env.transform, false);
cas.transform.localPosition = C.position; cas.transform.localRotation = C.rotation; cas.transform.localScale = C.lossyScale;
var gRoom = Group(cas, "Room"); var gGames = Group(cas, "GameTables"); var gSlots = Group(cas, "Slots");
var gBar = Group(cas, "Bar"); var gYacht = Group(cas, "YachtArea"); var gDeco = Group(cas, "Decor");
Place(P["Casino_RoomShell"], gRoom, I, "RoomShell");
for (int i = 0; i < 4; i++) Place(P["Casino_Pillar"], gRoom, Pos(R["Pillar_" + i]), "Pillar_" + i);
for (int i = 0; i < 3; i++) Place(P["Casino_Chandelier"], gDeco, Matrix4x4.Translate(new Vector3(0f, 0.85f, 0f)) * Pos(R["Chain_" + i]), "Chandelier_" + i);
Place(P["Casino_NeonSign"], gDeco, signPivot, "NeonSign");
Place(P["Casino_RouletteTable"], gGames, roul, "RouletteTable");
for (int i = 0; i < 3; i++) Place(P["Casino_Stool"], gGames, TRn(CM(R["RL_StoolStem_" + i].transform)), "RouletteStool_" + i);
Place(P["Casino_BlackjackTable"], gGames, bj, "BlackjackTable");
for (int i = 0; i < 4; i++) Place(P["Casino_Stool"], gGames, TRn(CM(R["BJ_StoolStem_" + i].transform)), "BlackjackStool_" + i);
Place(P["Casino_CrapsTable"], gGames, cr, "CrapsTable");
var screens = new Material[3];
for (int i = 0; i < 3; i++) screens[i] = R["SL_Screen_" + i].sharedMaterial;
for (int k = 0; k < 10; k++) {
  var s = Place(P["Casino_SlotMachine"], gSlots, slots * Matrix4x4.Translate(new Vector3(0.9f * k, 0f, 0f)), "SlotMachine_" + k);
  if (k % 3 != 0) s.transform.Find("Screen").GetComponent<MeshRenderer>().sharedMaterial = screens[k % 3];
  Place(P["Casino_SlotStool"], gSlots, TRn(CM(R["SL_StoolStem_" + k].transform)), "SlotStool_" + k);
}
Place(P["Casino_Bar"], gBar, bar, "BarCounter");
for (int i = 0; i < 5; i++) Place(P["Casino_BarStool"], gBar, TRn(CM(R["BR_StoolStem_" + i].transform)), "BarStool_" + i);
Place(P["Casino_YachtTable"], gYacht, yt, "YachtTable");
Place(P["Casino_Armchair"], gYacht, gm, "DealerArmchair");
Place(P["Casino_PendantLamp"], gYacht, yt * Matrix4x4.Translate(new Vector3(0f, 4.5f, 0f)), "PendantLamp");
Place(P["Casino_DiceCup"], gYacht, yt * Matrix4x4.Translate(new Vector3(0.5f, 0.78f, 0.17f)), "DiceCup");
Place(P["Casino_ScorePad"], gYacht, yt * Matrix4x4.Translate(new Vector3(0.22f, 0.78f, 0f)), "ScorePad");
Place(P["Casino_ChipStacks"], gYacht, yt * Matrix4x4.Translate(new Vector3(0.51f, 0.78f, -0.17f)), "ChipStacks");
Place(P["Casino_Stanchions"], gYacht, Matrix4x4.Translate(new Vector3(0f, 0f, 1.65f)), "Stanchions");
foreach (Transform ch in envInst.transform) {
  if (ch.name == "Geometry" || ch.name == "NeonSign_Text") continue;
  var copy = UnityEngine.Object.Instantiate(ch.gameObject); copy.name = ch.name;
  copy.transform.SetParent(env.transform, false);
  copy.transform.localPosition = ch.localPosition; copy.transform.localRotation = ch.localRotation; copy.transform.localScale = ch.localScale;
}
UnityEngine.Object.DestroyImmediate(holder);
string envPath = "Assets/Art/Casino/Prefabs/Casino_Environment.prefab";
PrefabUtility.SaveAsPrefabAsset(env, envPath);
UnityEngine.Object.DestroyImmediate(env);
int idx = envInst.transform.GetSiblingIndex();
UnityEngine.Object.DestroyImmediate(envInst);
var inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(envPath), scene);
inst.transform.SetSiblingIndex(idx);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
AssetDatabase.SaveAssets();
sb.AppendLine("props=" + P.Count + " verts=" + TotalVerts);
return sb.ToString();
}

static System.Collections.Generic.Dictionary<string, MeshRenderer> R;
static System.Collections.Generic.Dictionary<MeshRenderer, Mesh> UM;
static System.Collections.Generic.HashSet<string> Used;
static Matrix4x4 W2C;
static Transform Holder;
static int TotalVerts = 0;

static Matrix4x4 CM(Transform t) { return W2C * t.localToWorldMatrix; }
static Matrix4x4 TRn(Matrix4x4 m) { return Matrix4x4.TRS(m.GetColumn(3), m.rotation, Vector3.one); }
static Matrix4x4 Pos(MeshRenderer mr) { return Matrix4x4.Translate(CM(mr.transform).GetColumn(3)); }
static string[] Names(System.Func<string, bool> pred) { var l = new System.Collections.Generic.List<string>(); foreach (var n in R.Keys) if (pred(n)) l.Add(n); l.Sort(); return l.ToArray(); }

static GameObject Group(GameObject parent, string name) { var g = new GameObject(name); g.transform.SetParent(parent.transform, false); return g; }

static GameObject Place(GameObject prefab, GameObject parent, Matrix4x4 m, string name) {
  var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
  go.name = name; go.transform.SetParent(parent.transform, false);
  go.transform.localPosition = m.GetColumn(3); go.transform.localRotation = m.rotation; go.transform.localScale = Vector3.one;
  return go;
}

static GameObject Prop(string name, Matrix4x4 pivot, string[] members, System.Func<Vector3, bool> filter, string screen) {
  return SavePrefab(PropObject(name, pivot, members, filter, screen));
}

static GameObject SavePrefab(GameObject go) {
  var p = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Art/Casino/Prefabs/Props/" + go.name + ".prefab");
  UnityEngine.Object.DestroyImmediate(go);
  return p;
}

static GameObject PropObject(string name, Matrix4x4 pivot, string[] members, System.Func<Vector3, bool> filter, string screen) {
  var go = new GameObject(name);
  go.transform.SetParent(Holder, false);
  go.transform.localPosition = pivot.GetColumn(3); go.transform.localRotation = pivot.rotation;
  Material[] mats;
  var mesh = BuildMesh(name, pivot, members, filter, out mats);
  go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterials = mats;
  if (screen != null) {
    var sc = new GameObject("Screen"); sc.transform.SetParent(go.transform, false);
    Material[] sm;
    var smesh = BuildMesh(name + "_Screen", pivot, new string[]{ screen }, filter, out sm);
    sc.AddComponent<MeshFilter>().sharedMesh = smesh; sc.AddComponent<MeshRenderer>().sharedMaterials = sm;
  }
  return go;
}

static Mesh BuildMesh(string name, Matrix4x4 pivot, string[] members, System.Func<Vector3, bool> filter, out Material[] matsOut) {
  var pinv = pivot.inverse;
  var mats = new System.Collections.Generic.List<Material>();
  var tris = new System.Collections.Generic.List<System.Collections.Generic.List<int>>();
  var V = new System.Collections.Generic.List<Vector3>(); var N = new System.Collections.Generic.List<Vector3>(); var U = new System.Collections.Generic.List<Vector2>();
  foreach (var nm in members) {
    var mr = R[nm]; Used.Add(nm);
    var mesh = UM[mr];
    var M = CM(mr.transform); var L = pinv * M;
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
        if (filter != null && !filter(M.MultiplyPoint3x4((v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f))) continue;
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
  string p = "Assets/Art/Casino/Meshes/Props/" + name + ".asset";
  var existing = AssetDatabase.LoadAssetAtPath<Mesh>(p);
  if (existing != null) { existing.Clear(); EditorUtility.CopySerialized(outM, existing); outM = existing; } else AssetDatabase.CreateAsset(outM, p);
  TotalVerts += outM.vertexCount;
  matsOut = mats.ToArray();
  return outM;
}

static float S = 1f;
static float Thin = 0.008f;
static bool CasinoExclusions = true;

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
