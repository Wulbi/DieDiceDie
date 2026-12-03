// Face-coverage check for the dealer's CENSORED box against the REAL face mesh.
// Run via the MCP for Unity `execute_code` tool (action execute, compiler codedom, C# 6) — the body is a method body;
// static helpers after the closing brace.
//
// Why: CensorBoxAim.CoversFaceFor tests CensorBoxSolver.FacePoints, a generic face laid out around
// CensorBoxAim.FaceOrigin (head bone + faceOffsetMeters). If faceOffsetMeters is wrong for an avatar, those points
// move together with the box and CoversFaceFor still says true while the real eyes show (Task 6: Seed-san's low view
// showed the eyes; this check reported 414 uncovered vertices, CoversFaceFor said true). Re-run this whenever the
// avatar or faceOffsetMeters / distanceMeters / boxSizeMeters / the box prefab changes.
//
// How to run:
//   1. Open the scene with the dealer (Assets/Scenes/CasinoBackdrop.unity), enter play mode (manage_editor play).
//      The Game view must be rendering: every row is measured inside that camera's own render.
//   2. Optionally edit the parameters below (HeadYawDeg = 40 / -40 to test a turned head).
//   3. Run this file with execute_code -> returns "started ...". The check then runs over the next frames (>= 3
//      frames per viewpoint for the box and the one-frame-late hand IK to settle). Keep the editor ticking (any MCP
//      call, e.g. read_console, does).
//   4. Read the result: console lines starting with "FACECOV" (read_console filter_text FACECOV), or
//      Temp/face_coverage.json. Last line: "FACECOV RESULT PASS" or "FACECOV RESULT FAIL".
//   5. Exit play mode. (The script removes its cameras, PlayerLoop hooks, render callback and
//      NullCameraTarget.Override itself, and re-enables any lamp renderer it hid.)
//
// Viewpoints (camera ViewDistanceMeters from the real face centre, aimed at it; directions from the unturned body):
//   presentation  the scene's Presentation Camera (skipped if absent)
//   front         straight ahead
//   left45/right45  45 deg toward the dealer's left/right
//   high          45 deg up, HighAzimuthDeg toward her left (high side view)
//   highFront     45 deg up, straight ahead. In CasinoBackdrop this camera sits inside the YachtArea PendantLamp
//                 shade, so renderers under an object named LampNameContains that contain the camera or block the
//                 line to the face are disabled for this row only (re-enabled right after; play-mode only, never saved)
//   low           35 deg down
//   cut           camera cut AFTER LateUpdate (like a Cinemachine brain): the camera sits at right45 for 3 frames,
//                 then a PlayerLoop hook at the start of PostLateUpdate (after every LateUpdate, before rendering)
//                 teleports it to left45, and the row is measured in that same frame's render of that camera.
//   secondCam     a second camera (not MainCamera, not NullCameraTarget.Override) renders from low-left while the
//                 Presentation Camera stays the Override; measured in the second camera's render.
// Every row is measured in RenderPipelineManager.endCameraRendering of the row's camera, i.e. with the box pose that
// camera actually rendered (CensorBoxAim re-aims the box per rendering camera).
//
// What it prints per viewpoint (JSON): view, headYaw, frame, covers (= CoversFaceFor), facePts (real face vertices
// tested), uncovered (vertices whose camera ray misses the box rectangle), gripDistM (|RightHand bone - Grip| in
// meters), gripRequired, front (camera in the head's front hemisphere), camAngle (deg between head forward and
// camera), hiddenLamps, and when uncovered > 0 uncoveredMin/uncoveredMax (head-local right/up/forward bounds, meters,
// of the uncovered vertices).
// PASS criterion: for every viewpoint uncovered == 0 and covers == true; additionally gripDistM <= 0.03 whenever
// front == true and gripRequired (the hand must hold the box when it can be seen). gripRequired is false for "cut"
// (the hand IK follows one frame late, accepted) and "secondCam" (the hand follows NullCameraTarget.Current only).
// "cut" also fails if it was not measured in the very frame of the cut.
//
// Face vertices are found generically (no mesh/material names): every SkinnedMeshRenderer under the dealer's Animator,
// vertices whose skin weight on the Head (or Jaw/LeftEye/RightEye) bone is >= 0.5, then the front of the face in
// head-local meters: forward within FaceDepthMeters of the frontmost such vertex, |right| <= FaceHalfWidthMeters, and
// up between NoseTip-FaceBelowNoseMeters and NoseTip+FaceAboveNoseMeters, where NoseTip is the frontmost vertex near
// the centre line. The region is derived from the mesh only, never from faceOffsetMeters, so a wrong offset shows up.
// Defaults fit a VRoid-style head (Seed-san: nose tip ~0.04 m above the head bone, brows ~0.12, chin ~-0.03).
// NoseUpMeters: on an avatar whose fringe overhangs the face (Null.fbx: the fringe is the frontmost centre-line
// geometry, 0.09 m above the head bone) the frontmost vertex is hair, not the nose. Give the nose tip's height above
// the head bone here (measured on the mesh) and the nose is searched within 2 cm of that height; the depth band then
// starts at that nose (hair in front of it still counts). float.NaN = frontmost centre-line vertex, as before.
// Null.fbx at 1.65 m (orthographic front render, head-bone relative): chin -0.035, mouth -0.005, nose tip +0.02,
// eyes +0.037..+0.06, brows +0.08, eye outer corners +-0.064.
// Since 2026-12-04 (user decision) the box hides the features only (eyes, brows, nose, mouth); the chin and the
// forehead/top of the head are meant to show around it. So the region runs from just under the mouth (nose tip
// -0.04 = -0.02) to just over the brows (nose tip +0.065 = +0.085), +-0.07 wide (eye outer corners +-0.064), and
// 0.06 deep (the cheeks under the eyes). NoseUpMeters 0.02. (Before: the whole face incl. chin, above/below 0.08,
// half width 0.08, depth 0.07. Seed-san: nose 0.04, brows 0.12, FaceAboveNoseMeters 0.10, NoseUpMeters NaN.)

// ---- parameters ----
const string DealerName = "Dealer_Null";
const string PresentationCameraName = "Presentation Camera";   // skipped if absent
const float HeadYawDeg = 0f;           // turn the head bone around the body's up axis (+ = toward the dealer's right)
const float ViewDistanceMeters = 1f;   // camera distance from the face centre (spec: close-up 1 m)
const float HighAzimuthDeg = -70f;     // "high": 45 deg up, rotated toward her left
const string LampNameContains = "PendantLamp";   // hidden during "highFront" only (see header)
const float FaceDepthMeters = 0.06f;
const float FaceHalfWidthMeters = 0.07f;
const float FaceAboveNoseMeters = 0.065f; // Null.fbx, features only (Seed-san whole face: 0.10)
const float FaceBelowNoseMeters = 0.04f;  // just under the mouth: the chin shows
const float NoseUpMeters = 0.02f;      // Null.fbx; float.NaN for avatars without an overhanging fringe (Seed-san)
// ---------------------

if (!EditorApplication.isPlaying) return "enter play mode first";
var dealer = GameObject.Find(DealerName);
if (dealer == null) return DealerName + " not found";
var aim = dealer.GetComponent<DieDiceDie.Characters.CensorBoxAim>();
if (aim == null || aim.animator == null || aim.box == null) return "CensorBoxAim missing or not wired";
FaceCov.Start(dealer, aim, PresentationCameraName, HeadYawDeg, ViewDistanceMeters, HighAzimuthDeg, LampNameContains,
  new Vector4(FaceDepthMeters, FaceHalfWidthMeters, FaceAboveNoseMeters, FaceBelowNoseMeters), NoseUpMeters);
return "started: " + FaceCov.Views.Length + " viewpoints, head yaw " + HeadYawDeg + ". Read console 'FACECOV' or Temp/face_coverage.json";
}

public static class FaceCov {
  public static readonly string[] Views = { "presentation", "front", "left45", "right45", "high", "highFront", "low", "cut", "secondCam" };
  static GameObject dealer; static DieDiceDie.Characters.CensorBoxAim aim; static Transform head, hand, grip, body;
  static string lampName; static float yaw, dist, highAz, noseUp; static Vector4 region;
  static int index, readyFrame, deadlineFrame; static Camera cam, cam2, presCam, target; static Vector3 faceCentre;
  static bool pending, advance, gripRequired;
  static bool cutArmed; static int cutAtFrame, cutFrame = -1; static Vector3 cutToPos; static Quaternion cutToRot;
  static System.Collections.Generic.List<string> rows = new System.Collections.Generic.List<string>();
  static System.Collections.Generic.List<Renderer> hidden = new System.Collections.Generic.List<Renderer>();
  static bool allPass;
  static UnityEngine.LowLevel.PlayerLoopSystem savedLoop; static bool hooked, rendering;
  static Quaternion lastSet, baseRot; static bool hasYaw;

  public static void Start(GameObject d, DieDiceDie.Characters.CensorBoxAim a, string pres, float headYaw,
      float viewDist, float highAzimuth, string lamp, Vector4 faceRegion, float noseUpMeters) {
    Stop();
    dealer = d; aim = a; yaw = headYaw; dist = viewDist; highAz = highAzimuth; lampName = lamp; region = faceRegion;
    noseUp = noseUpMeters;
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
    InstallHooks();
    var go = new GameObject("FaceCovCam"); cam = go.AddComponent<Camera>(); cam.fieldOfView = 45f; cam.depth = 50f;
    var go2 = new GameObject("FaceCovSecondCam"); cam2 = go2.AddComponent<Camera>(); cam2.fieldOfView = 45f; cam2.depth = 60f;
    go2.SetActive(false);
    UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += OnEndCamera; rendering = true;
    NextView();
    EditorApplication.update += Tick;
  }

  static Vector3 Dir(string v) {
    Vector3 fwd = body.forward, up = body.up;
    Vector3 dir = fwd;
    if (v == "left45") dir = Quaternion.AngleAxis(-45f, up) * fwd;     // dealer's left
    if (v == "right45") dir = Quaternion.AngleAxis(45f, up) * fwd;     // dealer's right
    if (v == "high") dir = Quaternion.AngleAxis(highAz, up) * fwd;
    if (v == "lowLeft") dir = Quaternion.AngleAxis(-45f, up) * fwd;
    if (v == "high" || v == "highFront") dir = Quaternion.AngleAxis(-45f, Vector3.Cross(up, dir)) * dir;
    if (v == "low") dir = Quaternion.AngleAxis(35f, Vector3.Cross(up, fwd)) * fwd;
    if (v == "lowLeft") dir = Quaternion.AngleAxis(25f, Vector3.Cross(up, dir)) * dir;
    return dir.normalized;
  }

  static void PoseFor(string v, out Vector3 p, out Quaternion r) {
    float s = aim.animator.transform.lossyScale.x;
    p = faceCentre + Dir(v) * dist * s;
    r = Quaternion.LookRotation(faceCentre - p, Vector3.up);
  }

  static void Place(Camera c, string v) {
    Vector3 p; Quaternion r; PoseFor(v, out p, out r);
    c.transform.SetPositionAndRotation(p, r);
  }

  static void NextView() {
    RestoreLamps();
    index++;
    if (index >= Views.Length) { Finish(); return; }
    string v = Views[index];
    if (v == "presentation" && presCam == null) { NextView(); return; }
    cam.gameObject.SetActive(true); cam2.gameObject.SetActive(false);
    gripRequired = true; cutArmed = false; cutFrame = -1;
    readyFrame = Time.frameCount + 3;
    if (v == "presentation") {
      cam.gameObject.SetActive(false);
      target = presCam;
    } else if (v == "cut") {
      Place(cam, "right45"); target = cam; gripRequired = false;
      PoseFor("left45", out cutToPos, out cutToRot);
      cutAtFrame = Time.frameCount + 3; cutArmed = true; readyFrame = int.MaxValue;   // set by CutTick
    } else if (v == "secondCam") {
      if (presCam != null) cam.gameObject.SetActive(false); else Place(cam, "front");
      cam2.gameObject.SetActive(true); Place(cam2, "lowLeft"); target = cam2; gripRequired = false;
    } else {
      Place(cam, v); target = cam;
      if (v == "highFront") HideLamps(cam.transform.position);
    }
    DieDiceDie.Characters.NullCameraTarget.Override = v == "secondCam" ? (presCam != null ? presCam : cam) : target;
    deadlineFrame = Time.frameCount + 300;
    pending = true; advance = false;
  }

  static void Tick() {
    if (!EditorApplication.isPlaying || dealer == null) { Stop(); return; }
    if (advance) { NextView(); return; }
    if (pending && Time.frameCount > deadlineFrame) {
      pending = false; allPass = false;
      string row = "{\"view\":\"" + Views[index] + "\",\"headYaw\":" + yaw.ToString("F1") + ",\"error\":\"camera never rendered\",\"pass\":false}";
      rows.Add(row); Debug.Log("FACECOV " + row);
      NextView();
    }
  }

  static void OnEndCamera(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera c) {
    if (!pending || c != target || Time.frameCount < readyFrame) return;
    pending = false;
    bool sameFrame = Views[index] != "cut" || Time.frameCount == cutFrame;
    Measure(Views[index], c, sameFrame);
    advance = true;   // switch cameras from EditorApplication.update, not inside the render callback
  }

  static void Measure(string v, Camera c, bool sameFrame) {
    float s = aim.animator.transform.lossyScale.x;
    var pts = FacePoints();
    var boxPose = new DieDiceDie.Characters.BoxPose(aim.box.position, aim.box.rotation);
    Vector2 size = aim.boxSizeMeters * aim.box.lossyScale.x;   // the box's real size, as in CoversFaceFor
    int uncovered = 0;
    var one = new Vector3[1];
    // head-local (right, up, forward) meters of the uncovered vertices: tells which way the box falls short
    Vector3 hf = aim.HeadForward, hu = aim.HeadUp, hr = Vector3.Cross(hu, hf);
    Vector3 umin = Vector3.one * 9f, umax = Vector3.one * -9f;
    foreach (var p in pts) {
      one[0] = p;
      if (DieDiceDie.Characters.CensorBoxSolver.CoversFace(c.transform.position, one, boxPose, size)) continue;
      uncovered++;
      Vector3 d = (p - head.position) / s; var l = new Vector3(Vector3.Dot(d, hr), Vector3.Dot(d, hu), Vector3.Dot(d, hf));
      umin = Vector3.Min(umin, l); umax = Vector3.Max(umax, l);
    }
    bool covers = aim.CoversFaceFor(c);
    Vector3 toCam = c.transform.position - head.position;
    bool front = Vector3.Dot(toCam, aim.HeadForward) > 0f;
    float gripDist = hand != null && grip != null ? Vector3.Distance(hand.position, grip.position) / s : -1f;
    bool gripOk = !gripRequired || !front || (gripDist >= 0f && gripDist <= 0.03f);
    bool pass = uncovered == 0 && covers && pts.Count > 0 && sameFrame && gripOk;
    allPass &= pass;
    string row = "{\"view\":\"" + v + "\",\"headYaw\":" + yaw.ToString("F1") + ",\"frame\":" + Time.frameCount
      + (v == "cut" ? ",\"cutFrame\":" + cutFrame : "")
      + ",\"covers\":" + (covers ? "true" : "false")
      + ",\"facePts\":" + pts.Count + ",\"uncovered\":" + uncovered + ",\"gripDistM\":" + gripDist.ToString("F4")
      + ",\"gripRequired\":" + (gripRequired ? "true" : "false")
      + ",\"front\":" + (front ? "true" : "false") + ",\"camAngle\":" + Vector3.Angle(aim.HeadForward, toCam).ToString("F1")
      + ",\"hiddenLamps\":" + hidden.Count
      + (uncovered > 0 ? ",\"uncoveredMin\":\"" + umin.ToString("F3") + "\",\"uncoveredMax\":\"" + umax.ToString("F3") + "\"" : "")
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
    float s = a.transform.lossyScale.x;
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
      if (Mathf.Abs(l.x) < 0.02f && (float.IsNaN(noseUp) || Mathf.Abs(l.y - noseUp) <= 0.02f) && l.z > noseZ) { noseZ = l.z; noseY = l.y; }
    }
    if (noseZ == float.MinValue) return result;                 // no centre-line vertex at the given nose height
    float zRef = float.IsNaN(noseUp) ? zMax : noseZ;
    for (int i = 0; i < cand.Count; i++) {
      var l = candLocal[i];
      if (l.z >= zRef - region.x && Mathf.Abs(l.x) <= region.y && l.y <= noseY + region.z && l.y >= noseY - region.w)
        result.Add(cand[i]);
    }
    return result;
  }

  static bool UnderNamed(Transform t, string part) {
    for (var c = t; c != null; c = c.parent) if (c.name.Contains(part)) return true;
    return false;
  }

  static void HideLamps(Vector3 camPos) {
    Vector3 toFace = faceCentre - camPos;
    var ray = new Ray(camPos, toFace);
    foreach (var rr in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
      if (!rr.enabled || !UnderNamed(rr.transform, lampName)) continue;
      float hit;
      if (rr.bounds.Contains(camPos) || (rr.bounds.IntersectRay(ray, out hit) && hit <= toFace.magnitude)) {
        rr.enabled = false; hidden.Add(rr);
      }
    }
  }

  static void RestoreLamps() {
    foreach (var rr in hidden) if (rr != null) rr.enabled = true;
    hidden.Clear();
  }

  // PreLateUpdate (before ScriptRunBehaviourLateUpdate): head yaw, after animation + rig, before CensorBoxAim.
  // PostLateUpdate (first): the "cut" teleport, after every LateUpdate and before rendering.
  static void InstallHooks() {
    var loop = UnityEngine.LowLevel.PlayerLoop.GetCurrentPlayerLoop();
    savedLoop = loop;
    // Copy the array: subSystemList is shared with savedLoop, and editing it in place made Stop()'s restore a no-op
    // (hooks from earlier runs stayed installed, e.g. a +40 yaw hook cancelled the next run's -40).
    var subs = (UnityEngine.LowLevel.PlayerLoopSystem[])loop.subSystemList.Clone();
    for (int i = 0; i < subs.Length; i++) {
      if (subs[i].type == typeof(UnityEngine.PlayerLoop.PreLateUpdate) && yaw != 0f) {
        var list = new System.Collections.Generic.List<UnityEngine.LowLevel.PlayerLoopSystem>(subs[i].subSystemList);
        int at = list.FindIndex(ps => ps.type == typeof(UnityEngine.PlayerLoop.PreLateUpdate.ScriptRunBehaviourLateUpdate));
        var sys = new UnityEngine.LowLevel.PlayerLoopSystem();
        sys.type = typeof(FaceCov); sys.updateDelegate = YawTick;
        list.Insert(at, sys);
        subs[i].subSystemList = list.ToArray();
      }
      if (subs[i].type == typeof(UnityEngine.PlayerLoop.PostLateUpdate)) {
        var list = new System.Collections.Generic.List<UnityEngine.LowLevel.PlayerLoopSystem>(subs[i].subSystemList);
        var sys = new UnityEngine.LowLevel.PlayerLoopSystem();
        sys.type = typeof(CutMarker); sys.updateDelegate = CutTick;
        list.Insert(0, sys);
        subs[i].subSystemList = list.ToArray();
      }
    }
    loop.subSystemList = subs;
    UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(loop);
    hooked = true; hasYaw = false;
  }

  public class CutMarker { }

  static void CutTick() {
    if (!cutArmed || cam == null || Time.frameCount < cutAtFrame) return;
    cam.transform.SetPositionAndRotation(cutToPos, cutToRot);
    cutArmed = false; cutFrame = Time.frameCount; readyFrame = Time.frameCount;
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
    if (rendering) { UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= OnEndCamera; rendering = false; }
    RestoreLamps();
    if (hooked) { UnityEngine.LowLevel.PlayerLoop.SetPlayerLoop(savedLoop); hooked = false; }
    cutArmed = false; pending = false; advance = false;
    if (cam != null) UnityEngine.Object.Destroy(cam.gameObject);
    if (cam2 != null) UnityEngine.Object.Destroy(cam2.gameObject);
    cam = null; cam2 = null;
    DieDiceDie.Characters.NullCameraTarget.Override = null;
  }
