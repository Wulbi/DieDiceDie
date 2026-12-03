// Face-coverage check for the dealer's CENSORED box against the REAL face mesh (run with tools/cs.py via MCP
// execute_code, codedom / C# 6).
//
// Why: CensorBoxAim.CoversFaceFor tests CensorBoxSolver.FacePoints, a generic face laid out around
// CensorBoxAim.FaceOrigin (head bone + faceOffsetMeters). If faceOffsetMeters is wrong for an avatar, those points
// move together with the box and CoversFaceFor still says true while the real eyes show (Task 6: Seed-san's low view
// showed the eyes; this check reported 414 uncovered vertices, CoversFaceFor said true). Re-run this whenever the
// avatar or faceOffsetMeters / distanceMeters / boxSizeMeters / the box prefab changes.
//
// How to run:
//   1. Open the scene with the dealer (Assets/Scenes/CasinoBackdrop.unity), enter play mode (manage_editor play).
//   2. Optionally edit the parameters below (HeadYawDeg = 40 / -40 to test a turned head).
//   3. python tools/cs.py docs/superpowers/plans/null-scripts/verify_face_coverage.cs   -> returns "started ..."
//      The check then runs over the next frames (it needs >= 3 frames per viewpoint for the box and the one-frame-late
//      hand IK to settle). Keep the editor ticking (any MCP call, e.g. read_console, does).
//   4. Read the result: console lines starting with "FACECOV" (read_console filter_text FACECOV), or
//      Temp/face_coverage.json. Last line: "FACECOV RESULT PASS" or "FACECOV RESULT FAIL".
//   5. Exit play mode. (The script removes its camera, PlayerLoop hook and NullCameraTarget.Override itself.)
//
// What it prints per viewpoint (JSON): view, headYaw, covers (= CoversFaceFor), facePts (real face vertices tested),
// uncovered (vertices whose camera ray misses the box rectangle), gripDistM (|RightHand bone - Grip| in meters),
// front (camera in the head's front hemisphere), camAngle (deg between head forward and camera).
// PASS criterion: for every viewpoint uncovered == 0 and covers == true; additionally gripDistM <= 0.03 whenever
// front == true (the hand must hold the box when it can be seen).
//
// Face vertices are found generically (no mesh/material names): every SkinnedMeshRenderer under the dealer's Animator,
// vertices whose skin weight on the Head (or Jaw/LeftEye/RightEye) bone is >= 0.5, then the front of the face in
// head-local meters: forward within FaceDepthMeters of the frontmost such vertex, |right| <= FaceHalfWidthMeters, and
// up between NoseTip-FaceBelowNoseMeters and NoseTip+FaceAboveNoseMeters, where NoseTip is the frontmost vertex near
// the centre line. The region is derived from the mesh only, never from faceOffsetMeters, so a wrong offset shows up.
// Defaults fit a VRoid-style head (Seed-san: nose tip ~0.04 m above the head bone, brows ~0.12, chin ~-0.03).

// ---- parameters ----
const string DealerName = "Dealer_Null";
const string PresentationCameraName = "Presentation Camera";   // skipped if absent
const float HeadYawDeg = 0f;           // turn the head bone around the body's up axis (+ = toward the dealer's right)
const float ViewDistanceMeters = 1f;   // camera distance from the face centre (spec: close-up 1 m)
const float HighAzimuthDeg = -70f;     // high view: 45 deg up, rotated toward her left (straight-on high sits inside
                                       // the YachtArea PendantLamp shade in CasinoBackdrop)
const float FaceDepthMeters = 0.07f;
const float FaceHalfWidthMeters = 0.08f;
const float FaceAboveNoseMeters = 0.10f;
const float FaceBelowNoseMeters = 0.08f;
// ---------------------

if (!EditorApplication.isPlaying) return "enter play mode first";
var dealer = GameObject.Find(DealerName);
if (dealer == null) return DealerName + " not found";
var aim = dealer.GetComponent<DieDiceDie.Characters.CensorBoxAim>();
if (aim == null || aim.animator == null || aim.box == null) return "CensorBoxAim missing or not wired";
FaceCov.Start(dealer, aim, PresentationCameraName, HeadYawDeg, ViewDistanceMeters, HighAzimuthDeg,
  new Vector4(FaceDepthMeters, FaceHalfWidthMeters, FaceAboveNoseMeters, FaceBelowNoseMeters));
return "started: " + FaceCov.Views.Length + " viewpoints, head yaw " + HeadYawDeg + ". Read console 'FACECOV' or Temp/face_coverage.json";
}

public static class FaceCov {
  public static readonly string[] Views = { "presentation", "front", "left45", "right45", "high", "low" };
  static GameObject dealer; static DieDiceDie.Characters.CensorBoxAim aim; static Transform head, hand, grip, body;
  static string presName; static float yaw, dist, highAz; static Vector4 region;
  static int index, readyFrame; static Camera cam, presCam; static Vector3 faceCentre;
  static System.Collections.Generic.List<string> rows = new System.Collections.Generic.List<string>();
  static bool allPass;
  static UnityEngine.LowLevel.PlayerLoopSystem savedLoop; static bool hooked;
  static Quaternion lastSet, baseRot; static bool hasYaw;

  public static void Start(GameObject d, DieDiceDie.Characters.CensorBoxAim a, string pres, float headYaw,
      float viewDist, float highAzimuth, Vector4 faceRegion) {
    Stop();
    dealer = d; aim = a; presName = pres; yaw = headYaw; dist = viewDist; highAz = highAzimuth; region = faceRegion;
    body = aim.animator.transform;
    head = aim.animator.GetBoneTransform(HumanBodyBones.Head);
    hand = aim.animator.GetBoneTransform(HumanBodyBones.RightHand);
    grip = aim.box.Find("Grip");
    presCam = null;
    foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c.name == pres) presCam = c;
    // fixed world viewpoints aim at the centre of the real face, measured before the head is turned
    var pts = FacePoints();
    Vector3 sum = Vector3.zero; foreach (var p in pts) sum += p;
    faceCentre = pts.Count > 0 ? sum / pts.Count : head.position;
    rows.Clear(); allPass = pts.Count > 0; index = -1;
    if (pts.Count == 0) Debug.LogWarning("FACECOV no face vertices found (Head-weighted SkinnedMeshRenderer vertices)");
    if (yaw != 0f) InstallYawHook();
    var go = new GameObject("FaceCovCam"); cam = go.AddComponent<Camera>(); cam.fieldOfView = 45f; cam.depth = 50f;
    NextView();
    EditorApplication.update += Tick;
  }

  static void NextView() {
    index++;
    if (index >= Views.Length) { Finish(); return; }
    string v = Views[index];
    if (v == "presentation" && presCam == null) { NextView(); return; }
    float s = dealer.transform.lossyScale.x;
    Vector3 fwd = body.forward, up = body.up;
    Vector3 dir = fwd;
    if (v == "left45") dir = Quaternion.AngleAxis(-45f, up) * fwd;     // dealer's left
    if (v == "right45") dir = Quaternion.AngleAxis(45f, up) * fwd;     // dealer's right
    if (v == "high") { dir = Quaternion.AngleAxis(highAz, up) * fwd; dir = Quaternion.AngleAxis(-45f, Vector3.Cross(up, dir)) * dir; }
    if (v == "low") dir = Quaternion.AngleAxis(35f, Vector3.Cross(up, fwd)) * fwd;
    if (v == "presentation") {
      cam.gameObject.SetActive(false);
      DieDiceDie.Characters.NullCameraTarget.Override = presCam;
    } else {
      cam.gameObject.SetActive(true);
      cam.transform.position = faceCentre + dir.normalized * dist * s;
      cam.transform.rotation = Quaternion.LookRotation(faceCentre - cam.transform.position, Vector3.up);
      DieDiceDie.Characters.NullCameraTarget.Override = cam;
    }
    readyFrame = Time.frameCount + 3;
  }

  static void Tick() {
    if (!EditorApplication.isPlaying || dealer == null) { Stop(); return; }
    if (Time.frameCount < readyFrame) return;
    Measure(Views[index]);
    NextView();
  }

  static void Measure(string v) {
    var c = DieDiceDie.Characters.NullCameraTarget.Current;
    float s = dealer.transform.lossyScale.x;
    var pts = FacePoints();
    var boxPose = new DieDiceDie.Characters.BoxPose(aim.box.position, aim.box.rotation);
    Vector2 size = aim.boxSizeMeters * s;
    int uncovered = 0;
    var one = new Vector3[1];
    foreach (var p in pts) { one[0] = p; if (!DieDiceDie.Characters.CensorBoxSolver.CoversFace(c.transform.position, one, boxPose, size)) uncovered++; }
    bool covers = aim.CoversFaceFor(c);
    Vector3 toCam = c.transform.position - head.position;
    bool front = Vector3.Dot(toCam, aim.HeadForward) > 0f;
    float gripDist = hand != null && grip != null ? Vector3.Distance(hand.position, grip.position) / s : -1f;
    bool pass = uncovered == 0 && covers && pts.Count > 0 && (!front || (gripDist >= 0f && gripDist <= 0.03f));
    allPass &= pass;
    string row = "{\"view\":\"" + v + "\",\"headYaw\":" + yaw.ToString("F1") + ",\"covers\":" + (covers ? "true" : "false")
      + ",\"facePts\":" + pts.Count + ",\"uncovered\":" + uncovered + ",\"gripDistM\":" + gripDist.ToString("F4")
      + ",\"front\":" + (front ? "true" : "false") + ",\"camAngle\":" + Vector3.Angle(aim.HeadForward, toCam).ToString("F1")
      + ",\"pass\":" + (pass ? "true" : "false") + "}";
    rows.Add(row);
    Debug.Log("FACECOV " + row);
  }

  // Real face vertices in world space (see header).
  static System.Collections.Generic.List<Vector3> FacePoints() {
    var result = new System.Collections.Generic.List<Vector3>();
    var a = aim.animator;
    var faceBones = new System.Collections.Generic.HashSet<Transform>();
    HumanBodyBones[] fb = { HumanBodyBones.Head, HumanBodyBones.Jaw, HumanBodyBones.LeftEye, HumanBodyBones.RightEye };
    foreach (var b in fb) { var t = a.GetBoneTransform(b); if (t != null) faceBones.Add(t); }
    float s = dealer.transform.lossyScale.x;
    Vector3 f = aim.HeadForward, u = aim.HeadUp, r = Vector3.Cross(u, f);
    var cand = new System.Collections.Generic.List<Vector3>();
    var candLocal = new System.Collections.Generic.List<Vector3>();
    foreach (var smr in a.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      var mesh = smr.sharedMesh; if (mesh == null) continue;
      var bones = smr.bones;
      var isFace = new bool[bones.Length]; bool any = false;
      for (int i = 0; i < bones.Length; i++) if (bones[i] != null && faceBones.Contains(bones[i])) { isFace[i] = true; any = true; }
      if (!any) continue;
      var bw = mesh.boneWeights;
      var bakedA = new Mesh(); smr.BakeMesh(bakedA, true);
      var bakedB = new Mesh(); smr.BakeMesh(bakedB, false);
      var va = bakedA.vertices; var vb = bakedB.vertices;
      var picked = new System.Collections.Generic.List<int>();
      for (int i = 0; i < bw.Length && i < va.Length; i++) {
        var w = bw[i]; float fw = 0f;
        if (isFace[w.boneIndex0]) fw += w.weight0; if (isFace[w.boneIndex1]) fw += w.weight1;
        if (isFace[w.boneIndex2]) fw += w.weight2; if (isFace[w.boneIndex3]) fw += w.weight3;
        if (fw >= 0.5f) picked.Add(i);
      }
      // BakeMesh's scale handling differs between versions: keep whichever mapping lands on the head.
      Vector3 ca = Vector3.zero, cb = Vector3.zero;
      foreach (var i in picked) { ca += smr.transform.TransformPoint(va[i]); cb += smr.transform.TransformPoint(vb[i]); }
      bool useA = picked.Count == 0 || (ca / picked.Count - head.position).sqrMagnitude <= (cb / picked.Count - head.position).sqrMagnitude;
      foreach (var i in picked) {
        Vector3 wp = smr.transform.TransformPoint(useA ? va[i] : vb[i]);
        Vector3 d = (wp - head.position) / s;
        cand.Add(wp); candLocal.Add(new Vector3(Vector3.Dot(d, r), Vector3.Dot(d, u), Vector3.Dot(d, f)));
      }
      UnityEngine.Object.Destroy(bakedA); UnityEngine.Object.Destroy(bakedB);
    }
    if (cand.Count == 0) return result;
    float zMax = float.MinValue, noseZ = float.MinValue, noseY = 0f;
    foreach (var l in candLocal) {
      if (l.z > zMax) zMax = l.z;
      if (Mathf.Abs(l.x) < 0.02f && l.z > noseZ) { noseZ = l.z; noseY = l.y; }
    }
    for (int i = 0; i < cand.Count; i++) {
      var l = candLocal[i];
      if (l.z >= zMax - region.x && Mathf.Abs(l.x) <= region.y && l.y <= noseY + region.z && l.y >= noseY - region.w)
        result.Add(cand[i]);
    }
    return result;
  }

  static void InstallYawHook() {
    var loop = UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();
    savedLoop = loop;
    var subs = loop.subSystemList;
    for (int i = 0; i < subs.Length; i++) {
      if (subs[i].type != typeof(UnityEngine.PlayerLoop.PreLateUpdate)) continue;
      var list = new System.Collections.Generic.List<UnityEngine.LowLevel.PlayerLoopSystem>(subs[i].subSystemList);
      int at = list.FindIndex(ps => ps.type == typeof(UnityEngine.PlayerLoop.PreLateUpdate.ScriptRunBehaviourLateUpdate));
      var sys = new UnityEngine.LowLevel.PlayerLoopSystem();
      sys.type = typeof(FaceCov); sys.updateDelegate = YawTick;   // after animation + rig, before LateUpdate
      list.Insert(at, sys);
      subs[i].subSystemList = list.ToArray();
    }
    loop.subSystemList = subs;
    UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop);
    hooked = true; hasYaw = false;
  }

  static void YawTick() {
    if (head == null || body == null) return;
    var cur = head.rotation;
    // the Animator rewrites the head every frame; if it did not, keep turning from the pre-yaw rotation
    if (!hasYaw || Quaternion.Angle(cur, lastSet) > 0.01f) baseRot = cur;
    lastSet = Quaternion.AngleAxis(yaw, body.up) * baseRot;
    head.rotation = lastSet; hasYaw = true;
  }

  static void Finish() {
    string json = "[\n" + string.Join(",\n", rows.ToArray()) + "\n]";
    System.IO.Directory.CreateDirectory("Temp");
    System.IO.File.WriteAllText("Temp/face_coverage.json", json);
    Debug.Log("FACECOV RESULT " + (allPass ? "PASS" : "FAIL") + " (" + rows.Count + " viewpoints, head yaw " + yaw + ")");
    Stop();
  }

  static void Stop() {
    EditorApplication.update -= Tick;
    if (hooked) { UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(savedLoop); hooked = false; }
    if (cam != null) UnityEngine.Object.Destroy(cam.gameObject);
    cam = null;
    DieDiceDie.Characters.NullCameraTarget.Override = null;
  }
