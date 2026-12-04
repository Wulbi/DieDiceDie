// Verify the three shop prefabs (Assets/Art/Shops/Prefabs). Prints PASS / FAIL <why>; / MISSING per prefab.
var sb = new System.Text.StringBuilder();
string[] names = new string[] { "Shop_DiceGacha", "Shop_PencilSharpener", "Shop_StickerPrinter" };
foreach (var n in names) {
  string path = "Assets/Art/Shops/Prefabs/" + n + ".prefab";
  if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { sb.AppendLine("MISSING " + n); continue; }
  var root = PrefabUtility.LoadPrefabContents(path);
  var fails = new System.Collections.Generic.List<string>();
  try { CheckCommon(root, n, fails); if (n == "Shop_DiceGacha") CheckGacha(root, fails); if (n == "Shop_PencilSharpener") CheckSharpener(root, fails); if (n == "Shop_StickerPrinter") CheckPrinter(root, fails); }
  catch (System.Exception e) { fails.Add("exception " + e.Message); }
  PrefabUtility.UnloadPrefabContents(root);
  sb.AppendLine(fails.Count == 0 ? "PASS " + n : "FAIL " + n + ": " + string.Join("; ", fails.ToArray()));
}
return sb.ToString();
}

static string Excl(string shop) {
  if (shop == "Shop_PencilSharpener") return "ScoreSheet";
  if (shop == "Shop_StickerPrinter") return "PaperStrip";
  return null;
}

// Union of mesh bounds (8 corners) of the given renderers, expressed in 'space' local coordinates.
static bool BoundsIn(Transform space, System.Collections.Generic.IEnumerable<MeshFilter> mfs, out Bounds b) {
  b = new Bounds(); bool any = false;
  foreach (var mf in mfs) {
    if (mf.sharedMesh == null) continue;
    var m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
    var mb = mf.sharedMesh.bounds;
    for (int i = 0; i < 8; i++) {
      var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
      var p = m.MultiplyPoint3x4(c);
      if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
    }
  }
  return any;
}

static System.Collections.Generic.List<MeshFilter> Filters(Transform t, Transform exclude) {
  var l = new System.Collections.Generic.List<MeshFilter>();
  foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) {
    if (mf.GetComponent<MeshRenderer>() == null) continue;
    if (exclude != null && (mf.transform == exclude || mf.transform.IsChildOf(exclude))) continue;
    l.Add(mf);
  }
  return l;
}

static bool Near(Vector3 a, Vector3 b, float tol) {
  return Mathf.Abs(a.x - b.x) <= tol && Mathf.Abs(a.y - b.y) <= tol && Mathf.Abs(a.z - b.z) <= tol;
}

static void CheckCommon(GameObject go, string shop, System.Collections.Generic.List<string> f) {
  var root = go.transform;
  int rootBox = 0, childBox = 0;
  foreach (var t in go.GetComponentsInChildren<Transform>(true)) {
    foreach (var c in t.GetComponents<Component>()) {
      if (c == null) { f.Add("missing script on " + t.name); continue; }
      var ty = c.GetType();
      if (ty != typeof(Transform) && ty != typeof(MeshFilter) && ty != typeof(MeshRenderer) && ty != typeof(BoxCollider)) f.Add("component " + ty.Name + " on " + t.name);
      if (ty == typeof(BoxCollider)) { if (t == root) rootBox++; else childBox++; }
    }
    var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>();
    if (mf != null) {
      var mesh = mf.sharedMesh;
      if (mesh == null) f.Add("null mesh on " + t.name);
      else {
        string mp = AssetDatabase.GetAssetPath(mesh);
        if (!mp.StartsWith("Assets/Art/Shops/Meshes/")) f.Add("mesh path " + mp + " on " + t.name);
        var uv3 = new System.Collections.Generic.List<Vector3>(); mesh.GetUVs(3, uv3);
        if (uv3.Count != mesh.vertexCount) f.Add("uv3 " + uv3.Count + "/" + mesh.vertexCount + " on " + t.name);
        if (mr != null && mr.sharedMaterials.Length < mesh.subMeshCount) f.Add("materials<submeshes on " + t.name);
      }
    }
    if (mr != null) foreach (var m in mr.sharedMaterials) if (m == null) { f.Add("null material on " + t.name); break; }
  }
  if (rootBox != 1) f.Add("root BoxCollider count " + rootBox);
  if (childBox != 0) f.Add("child BoxCollider count " + childBox);

  Bounds all;
  if (!BoundsIn(root, Filters(root, null), out all)) { f.Add("no renderers"); return; }
  if (all.min.y < -0.001f || all.min.y > 0.003f) f.Add("min.y " + all.min.y.ToString("F4"));
  var body = root.Find("Body");
  if (body == null) f.Add("no Body");
  else {
    Bounds bb;
    if (BoundsIn(root, Filters(body, null), out bb)) {
      if (Mathf.Abs(bb.center.x) > 0.01f || Mathf.Abs(bb.center.z) > 0.01f) f.Add("Body center " + bb.center.ToString("F4"));
    } else f.Add("Body has no mesh");
  }
  string ex = Excl(shop); Transform exT = ex != null ? root.Find(ex) : null;
  if (ex != null && exT == null) f.Add("missing excluded part " + ex);
  Bounds cb;
  var bc = go.GetComponent<BoxCollider>();
  if (bc != null && BoundsIn(root, Filters(root, exT), out cb)) {
    Vector3 cmin = bc.center - bc.size * 0.5f, cmax = bc.center + bc.size * 0.5f;
    if (!Near(cmin, cb.min, 0.001f) || !Near(cmax, cb.max, 0.001f))
      f.Add("collider " + cmin.ToString("F4") + ".." + cmax.ToString("F4") + " vs renderers " + cb.min.ToString("F4") + ".." + cb.max.ToString("F4"));
  }
}

static void CheckGacha(GameObject go, System.Collections.Generic.List<string> f) {
  var root = go.transform;
  foreach (var part in new string[] { "Body", "Dome", "DiceInside", "Handle", "Outlet" }) if (root.Find(part) == null) f.Add("no child " + part);
  if (f.Count > 0) return;
  Bounds all; BoundsIn(root, Filters(root, null), out all);
  if (all.size.y < 0.28f || all.size.y > 0.36f) f.Add("height " + all.size.y.ToString("F3"));
  if (all.size.x < 0.14f || all.size.x > 0.20f || all.size.z < 0.14f || all.size.z > 0.20f) f.Add("footprint " + all.size.x.ToString("F3") + "x" + all.size.z.ToString("F3"));

  var dome = root.Find("Dome"); Bounds db; BoundsIn(root, Filters(dome, null), out db);
  Vector3 domeC = root.InverseTransformPoint(dome.position); float domeR = db.extents.x;
  var inside = root.Find("DiceInside"); int dice = 0;
  foreach (Transform d in inside) {
    if (!d.name.StartsWith("Die_")) continue;
    dice++;
    var dmf = d.GetComponent<MeshFilter>();
    if (dmf == null) { f.Add(d.name + " has no MeshFilter"); continue; }
    Bounds dlb; BoundsIn(d, new System.Collections.Generic.List<MeshFilter> { dmf }, out dlb);
    if (dlb.center.magnitude > 0.002f) f.Add(d.name + " pivot is not the die centre (local mesh centre " + dlb.center.ToString("F4") + ")");
    Bounds dbb; BoundsIn(root, Filters(d, null), out dbb);
    if ((dbb.center - domeC).magnitude > domeR - 0.01f) f.Add(d.name + " outside dome by " + ((dbb.center - domeC).magnitude - (domeR - 0.01f)).ToString("F4"));
  }
  if (dice < 6 || dice > 8) f.Add("dice count " + dice);

  var handle = root.Find("Handle"); Bounds hb;
  BoundsIn(handle, Filters(handle, null), out hb); // handle-local; rotating 180 deg about local Z maps (x,y,z)->(-x,-y,z)
  float shift = 2f * new Vector2(hb.center.x, hb.center.y).magnitude;
  if (shift > 0.005f) f.Add("handle shift " + shift.ToString("F4"));
  float hz = root.InverseTransformPoint(handle.position).z;
  if (hz < 0.078f || hz > 0.095f) f.Add("handle z " + hz.ToString("F4"));

  Bounds ob, bodyB;
  BoundsIn(root, Filters(root.Find("Outlet"), null), out ob); BoundsIn(root, Filters(root.Find("Body"), null), out bodyB);
  if (ob.max.z < bodyB.max.z - 0.005f) f.Add("outlet max.z " + ob.max.z.ToString("F4") + " < body " + bodyB.max.z.ToString("F4"));
  if (ob.max.y > 0.07f) f.Add("outlet max.y " + ob.max.y.ToString("F4"));
  var lid = root.Find("Outlet/Lid");
  if (lid == null) f.Add("no child Outlet/Lid");
  else if (lid.GetComponent<MeshFilter>() == null) f.Add("Outlet/Lid has no MeshFilter");
  else {
    Bounds lb; BoundsIn(lid, new System.Collections.Generic.List<MeshFilter> { lid.GetComponent<MeshFilter>() }, out lb);
    if (Mathf.Abs(lb.max.y) > 0.002f) f.Add("Lid pivot not on top edge (local max.y " + lb.max.y.ToString("F4") + ")");
  }
}

static void CheckSharpener(GameObject go, System.Collections.Generic.List<string> f) {
  var root = go.transform;
  foreach (var part in new string[] { "ScoreSheet", "Body", "Crank", "Pencil", "Pencil/Tip" }) if (root.Find(part) == null) f.Add("no child " + part);
  if (f.Count > 0) return;
  Bounds all; BoundsIn(root, Filters(root, null), out all);
  if (all.size.y < 0.20f || all.size.y > 0.30f) f.Add("height " + all.size.y.ToString("F3"));
  var body = root.Find("Body"); Bounds bb; BoundsIn(root, Filters(body, null), out bb);
  if (bb.size.x < 0.11f || bb.size.x > 0.13f) f.Add("Body x " + bb.size.x.ToString("F4"));
  if (bb.size.z < 0.09f || bb.size.z > 0.11f) f.Add("Body z " + bb.size.z.ToString("F4"));
  if (bb.size.y < 0.09f || bb.size.y > 0.11f) f.Add("Body y " + bb.size.y.ToString("F4"));
  if (bb.min.y < 0.001f || bb.min.y > 0.004f) f.Add("Body min.y " + bb.min.y.ToString("F4"));

  Bounds sb; BoundsIn(root, Filters(root.Find("ScoreSheet"), null), out sb);
  if (Mathf.Abs(sb.size.x - 0.16f) > 0.03f || Mathf.Abs(sb.size.z - 0.225f) > 0.03f) f.Add("sheet " + sb.size.x.ToString("F4") + "x" + sb.size.z.ToString("F4"));
  if (sb.size.y > 0.004f) f.Add("sheet thickness " + sb.size.y.ToString("F4"));

  var crank = root.Find("Crank"); Vector3 cp = root.InverseTransformPoint(crank.position);
  if (cp.x < bb.max.x - 0.002f || cp.x > bb.max.x + 0.01f) f.Add("crank x " + cp.x.ToString("F4") + " vs body max.x " + bb.max.x.ToString("F4"));
  if (cp.y < bb.min.y || cp.y > bb.max.y || cp.z < bb.min.z || cp.z > bb.max.z) f.Add("crank y/z " + cp.ToString("F4"));

  var pencil = root.Find("Pencil"); Bounds pb; BoundsIn(pencil, Filters(pencil, null), out pb);
  float dia = Mathf.Max(pb.size.x, pb.size.z);
  if (pb.size.y < 5f * dia) f.Add("pencil aspect " + pb.size.y.ToString("F4") + "/" + dia.ToString("F4"));
  if (Mathf.Abs(pb.center.x) > 0.002f || Mathf.Abs(pb.center.z) > 0.002f) f.Add("pencil center " + pb.center.ToString("F4"));
  if (pb.size.y < 0.15f || pb.size.y > 0.19f) f.Add("pencil length " + pb.size.y.ToString("F4"));

  Bounds pr; BoundsIn(root, Filters(pencil, null), out pr);
  float depth = bb.max.y - pr.min.y;
  if (depth < 0.015f || depth > 0.03f) f.Add("insert depth " + depth.ToString("F4"));
  var p0 = pencil.localPosition; pencil.localPosition = p0 + new Vector3(0f, -0.05f, 0f);
  Bounds pd; BoundsIn(root, Filters(pencil, null), out pd);
  pencil.localPosition = p0;
  if (pd.min.y <= bb.min.y + 0.02f) f.Add("descent clearance " + (pd.min.y - bb.min.y).ToString("F4"));
}

static void CheckPrinter(GameObject go, System.Collections.Generic.List<string> f) {
  var root = go.transform;
  foreach (var part in new string[] { "Body", "PaperStrip", "PaperStrip/Seg0", "PaperStrip/Seg0/Seg1", "PaperStrip/Seg0/Seg1/Seg2" }) if (root.Find(part) == null) f.Add("no child " + part);
  if (f.Count > 0) return;
  var strip = root.Find("PaperStrip");
  var segs = new Transform[] { root.Find("PaperStrip/Seg0"), root.Find("PaperStrip/Seg0/Seg1"), root.Find("PaperStrip/Seg0/Seg1/Seg2") };
  int stickers = 0;
  foreach (var t in strip.GetComponentsInChildren<Transform>(true)) {
    if (!t.name.StartsWith("Sticker_")) continue;
    stickers++;
    if (System.Array.IndexOf(segs, t.parent) < 0) f.Add(t.name + " parent " + (t.parent != null ? t.parent.name : "null") + " is not a Seg");
  }
  if (stickers != 3) f.Add("sticker count " + stickers);

  var body = root.Find("Body"); Bounds bb; BoundsIn(root, Filters(body, null), out bb);
  if (bb.size.x < 0.11f || bb.size.x > 0.13f) f.Add("Body x " + bb.size.x.ToString("F4"));
  if (bb.size.z < 0.09f || bb.size.z > 0.11f) f.Add("Body z " + bb.size.z.ToString("F4"));
  if (bb.size.y < 0.07f || bb.size.y > 0.09f) f.Add("Body y " + bb.size.y.ToString("F4"));
  float sz = root.InverseTransformPoint(strip.position).z;
  if (sz < bb.max.z - 0.002f) f.Add("PaperStrip z " + sz.ToString("F4") + " < Body max.z " + bb.max.z.ToString("F4"));

  float total = 0f; bool anyW = false; Bounds wb = new Bounds();
  for (int i = 0; i < 3; i++) {
    var mf = segs[i].GetComponent<MeshFilter>();
    if (mf == null) { f.Add(segs[i].name + " has no MeshFilter"); continue; }
    var own = new System.Collections.Generic.List<MeshFilter> { mf };
    Bounds lb; BoundsIn(segs[i], own, out lb);
    if (lb.min.z < -0.002f || lb.min.z > 0.002f) f.Add(segs[i].name + " local min.z " + lb.min.z.ToString("F4"));
    if (lb.size.z <= lb.size.x) f.Add(segs[i].name + " z " + lb.size.z.ToString("F4") + " <= x " + lb.size.x.ToString("F4"));
    total += lb.size.z;
    Bounds sb; BoundsIn(strip, own, out sb);
    if (!anyW) { wb = sb; anyW = true; } else wb.Encapsulate(sb);
    if (i == 2) { Bounds rb; BoundsIn(root, own, out rb); if (rb.min.y < -0.001f || rb.min.y > 0.004f) f.Add("Seg2 min.y " + rb.min.y.ToString("F4")); }
  }
  if (total < 0.15f || total > 0.21f) f.Add("strip length " + total.ToString("F4"));
  if (wb.size.x < 0.045f || wb.size.x > 0.055f) f.Add("strip width " + wb.size.x.ToString("F4"));
