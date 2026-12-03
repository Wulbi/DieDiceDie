// Builds Assets/Art/Characters/Null/Props/CensorBox.prefab.
// Run via the MCP for Unity `execute_code` tool (action execute, compiler codedom) — the body is a method body;
// static helpers after the closing brace.
// The box is a small black board the dealer holds by its end (2026-12-04 rework; it was 0.5x0.22x0.04 and hid the
// whole head). Parts (meters, scale 1, front = local -Z):
//   Body    black rounded board 0.36 x 0.12 x 0.02
//   Frame   red stamp border round the text (4 thin bars) + two pairs of short red dashes, flat on the front face
//   Label   TextMeshPro "CENSORED", cream; Stencil = thin black strips across the letters (stencil bridges)
//   Grip    right-hand wrist point (CensorBoxAim puts the IK target here): just outside the -X end, below the
//           bottom edge, a little in front of the front face. Box +X is the camera's right = the dealer's left.
// The text block sits right of centre (LabelX): the hand covers the -X end of the board.
// AddRoundedBox / SmoothNormalsToUV3 are copied from casino-backdrop-scripts/bake_props.cs.
const float HalfW = 0.18f, HalfH = 0.06f, HalfT = 0.01f;
const float LabelX = 0.03f;            // centre of the text block
const float StampHalfW = 0.128f, StampHalfH = 0.04f, StampBar = 0.005f;
var GripLocal = new Vector3(-0.24f, -0.075f, -0.03f);
string dir = "Assets/Art/Characters/Null/Props";
string[] parts = new string[] { "Assets/Art", "Assets/Art/Characters", "Assets/Art/Characters/Null", dir };
for (int i = 1; i < parts.Length; i++)
  if (!AssetDatabase.IsValidFolder(parts[i])) AssetDatabase.CreateFolder(parts[i - 1], System.IO.Path.GetFileName(parts[i]));

var lacquer = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Dice/Materials/Tray_BlackLacquer.mat");
if (lacquer == null) return "Tray_BlackLacquer missing";
// Both materials copy Tray_BlackLacquer (DieDiceDie/Toon); the frame then gets red base + emission.
// Existing assets are updated in place so the prefab and the scene instance keep their references.
var black = AssetDatabase.LoadAssetAtPath<Material>(dir + "/CensorBox_Black.mat");
if (black == null) { black = new Material(lacquer); black.name = "CensorBox_Black"; AssetDatabase.CreateAsset(black, dir + "/CensorBox_Black.mat"); }
var frameM = AssetDatabase.LoadAssetAtPath<Material>(dir + "/CensorBox_Frame.mat");
if (frameM == null) { frameM = new Material(lacquer); frameM.name = "CensorBox_Frame"; AssetDatabase.CreateAsset(frameM, dir + "/CensorBox_Frame.mat"); }
frameM.SetColor("_BaseColor", new Color(0.62f, 0.07f, 0.09f, 1f));
frameM.SetColor("_Color", new Color(0.62f, 0.07f, 0.09f, 1f));
frameM.SetColor("_EmissionColor", new Color(0.45f, 0.05f, 0.06f, 1f));
frameM.SetColor("_OutlineColor", new Color(0.12f, 0.01f, 0.02f, 1f));
EditorUtility.SetDirty(frameM);

var V = new System.Collections.Generic.List<Vector3>(); var N = new System.Collections.Generic.List<Vector3>();
var U = new System.Collections.Generic.List<Vector2>(); var T = new System.Collections.Generic.List<int>();
AddRoundedBox(V, N, U, T, Vector3.zero, new Vector3(HalfW, HalfH, HalfT), 0.004f, 3);
var bodyMesh = SaveMesh(Finish(V, N, U, T, "CensorBox_Body"), dir + "/CensorBox_Body.asset");

// Stamp border + dashes: 1.2 mm proud of the front face.
V = new System.Collections.Generic.List<Vector3>(); N = new System.Collections.Generic.List<Vector3>();
U = new System.Collections.Generic.List<Vector2>(); T = new System.Collections.Generic.List<int>();
float fz = -HalfT - 0.0002f, ft = 0.001f, hb = StampBar * 0.5f;
AddRoundedBox(V, N, U, T, new Vector3(LabelX, StampHalfH - hb, fz), new Vector3(StampHalfW, hb, ft), 0.0008f, 2);
AddRoundedBox(V, N, U, T, new Vector3(LabelX, -StampHalfH + hb, fz), new Vector3(StampHalfW, hb, ft), 0.0008f, 2);
AddRoundedBox(V, N, U, T, new Vector3(LabelX + StampHalfW - hb, 0f, fz), new Vector3(hb, StampHalfH - StampBar, ft), 0.0008f, 2);
AddRoundedBox(V, N, U, T, new Vector3(LabelX - StampHalfW + hb, 0f, fz), new Vector3(hb, StampHalfH - StampBar, ft), 0.0008f, 2);
// Dashes: top-left and bottom-right corners outside the border, as on the concept sheet.
for (int k = 0; k < 2; k++) {
  float dy = 0.007f * k;
  AddRoundedBox(V, N, U, T, new Vector3(LabelX - StampHalfW + 0.012f, StampHalfH + 0.007f + dy, fz), new Vector3(0.011f, 0.0018f, ft), 0.0006f, 2);
  AddRoundedBox(V, N, U, T, new Vector3(LabelX + StampHalfW - 0.012f, -StampHalfH - 0.007f - dy, fz), new Vector3(0.011f, 0.0018f, ft), 0.0006f, 2);
}
var frameMesh = SaveMesh(Finish(V, N, U, T, "CensorBox_Frame"), dir + "/CensorBox_FrameMesh.asset");

var root = new GameObject("CensorBox");
var body = new GameObject("Body"); body.transform.SetParent(root.transform, false);
body.AddComponent<MeshFilter>().sharedMesh = bodyMesh; body.AddComponent<MeshRenderer>().sharedMaterial = black;
var fr = new GameObject("Frame"); fr.transform.SetParent(root.transform, false);
fr.AddComponent<MeshFilter>().sharedMesh = frameMesh; fr.AddComponent<MeshRenderer>().sharedMaterial = frameM;
var label = new GameObject("Label"); label.transform.SetParent(root.transform, false);
label.transform.localPosition = new Vector3(LabelX, 0f, -HalfT - 0.0015f);
var tmp = label.AddComponent<TMPro.TextMeshPro>();
tmp.font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
tmp.text = "CENSORED"; tmp.color = new Color(0.93f, 0.9f, 0.82f, 1f);
tmp.alignment = TMPro.TextAlignmentOptions.Center; tmp.fontStyle = TMPro.FontStyles.Bold;
tmp.enableWordWrapping = false; tmp.overflowMode = TMPro.TextOverflowModes.Overflow;
tmp.rectTransform.sizeDelta = new Vector2(StampHalfW * 2f, StampHalfH * 2f);
tmp.characterSpacing = 4f;
tmp.fontSize = 0.5f;
tmp.ForceMeshUpdate();
// Fit the text to the stamp border: 0.232 wide.
float want = (StampHalfW - StampBar - 0.007f) * 2f;
tmp.fontSize = 0.5f * want / Mathf.Max(tmp.textBounds.size.x, 1e-4f);
tmp.ForceMeshUpdate();
var tb = tmp.textBounds;

// Stencil bridges: a thin black strip down the middle of every letter, on top of the text.
V = new System.Collections.Generic.List<Vector3>(); N = new System.Collections.Generic.List<Vector3>();
U = new System.Collections.Generic.List<Vector2>(); T = new System.Collections.Generic.List<int>();
var info = tmp.textInfo;
for (int i = 0; i < info.characterCount; i++) {
  var ci = info.characterInfo[i];
  if (!ci.isVisible) continue;
  float cx = (ci.bottomLeft.x + ci.topRight.x) * 0.5f;
  float h = ci.topRight.y - ci.bottomLeft.y;
  AddRoundedBox(V, N, U, T, new Vector3(LabelX + cx, (ci.bottomLeft.y + ci.topRight.y) * 0.5f, -HalfT - 0.0019f),
    new Vector3(0.0011f, h * 0.5f + 0.001f, 0.0003f), 0.0002f, 1);
}
var stencilMesh = SaveMesh(Finish(V, N, U, T, "CensorBox_Stencil"), dir + "/CensorBox_StencilMesh.asset");
var st = new GameObject("Stencil"); st.transform.SetParent(root.transform, false);
st.AddComponent<MeshFilter>().sharedMesh = stencilMesh; st.AddComponent<MeshRenderer>().sharedMaterial = black;

var grip = new GameObject("Grip"); grip.transform.SetParent(root.transform, false);
grip.transform.localPosition = GripLocal;

PrefabUtility.SaveAsPrefabAsset(root, dir + "/CensorBox.prefab");
UnityEngine.Object.DestroyImmediate(root);
AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
return "ok text bounds=" + tb.size.ToString("F3") + " fontSize=" + tmp.fontSize.ToString("F3") + " body bounds=" + bodyMesh.bounds.size.ToString("F3");
}

// Overwrites the mesh asset in place (same GUID) so prefab/scene references survive a re-run.
static Mesh SaveMesh(Mesh m, string path) {
  var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
  if (old == null) { AssetDatabase.CreateAsset(m, path); return m; }
  string n = m.name;
  EditorUtility.CopySerialized(m, old); old.name = n;
  EditorUtility.SetDirty(old);
  UnityEngine.Object.DestroyImmediate(m);
  return old;
}

static Mesh Finish(System.Collections.Generic.List<Vector3> V, System.Collections.Generic.List<Vector3> N, System.Collections.Generic.List<Vector2> U, System.Collections.Generic.List<int> T, string name) {
  var m = new Mesh(); m.name = name;
  m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
  m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0); m.RecalculateBounds();
  SmoothNormalsToUV3(m, 28000f);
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
