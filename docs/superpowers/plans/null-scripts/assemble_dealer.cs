// Assembles the dealer Null (Tripo-generated Null.fbx; the Seed-san stand-in before that) in
// Assets/Scenes/CasinoBackdrop.unity. To assemble another avatar change AvatarPath, ToonDir and FaceOffset.
// Run via the MCP for Unity `execute_code` tool (action execute, compiler codedom) — the body is a method body;
// static helpers after the closing brace.
// Re-runnable: replaces Dealer_Null, rebuilds the right-arm clip/mask/controller, skips steps already done.
//  1. Casino_Environment.prefab: drop the DealerArmchair instance (the Casino_Armchair prop prefab stays;
//     bake_props.cs no longer places it, so a re-bake keeps the same result).
//  2. (CensorBox.prefab is built by make_censor_box.cs, Grip included; run that first.)
//  3. Null_RightArm_HoldBox.anim (Humanoid muscle curves, right arm raised to face height, fingers lightly curled
//     over the front of the board, thumb opposed behind it),
//     Null_RightArm.mask (right arm + right fingers), Null_Base_TPose.anim (the avatar's rest T-pose as
//     Humanoid curves incl. RootT/RootQ; rebuilt from AvatarPath on every run), Null.controller (Base: default state "TPose" playing that clip;
//     RightArm: override layer, weight 1, mask, plays HoldBox).
//     Why not an empty base state: a Humanoid state with no motion writes body position 0, so the hips drop to
//     the root and the dealer sinks ~0.9 m into the floor. Task 7 replaces TPose with Mixamo Idle as default; a
//     re-run only rewrites the base default state while it is still "TPose" (or has no motion).
//  4. Scene: Dealer_Null (world (10.1, -22.01, 21.0), Y 180, scale 28)
//       Model      AvatarPath instance: Animator (Null.controller) + RigBuilder, materials -> DieDiceDie/Toon
//         Rig      Rig: RightArmIK (TwoBoneIK, weight 1), LeftArmIK (weight 0), IKTarget, IKHint, IKTarget_L, IKHint_L
//       CensorBox  CensorBox.prefab instance (moved every LateUpdate by CensorBoxAim)
//     CensorBoxAim on Dealer_Null. Animation Rigging needs RigBuilder on the Animator object and the Rig inside it.
// Requires: active scene not dirty (it switches to CasinoBackdrop and saves it; reopen Game.unity afterwards).
const string ScenePath = "Assets/Scenes/CasinoBackdrop.unity";
const string AvatarPath = "Assets/Art/Characters/Null/Model/Null.fbx";
const string BoxPath = "Assets/Art/Characters/Null/Props/CensorBox.prefab";
const string EnvPath = "Assets/Art/Casino/Prefabs/Casino_Environment.prefab";
const string NullDir = "Assets/Art/Characters/Null";
const string AnimDir = "Assets/Art/Characters/Null/Animations";
const string ToonDir = "Assets/Art/Characters/Null/ToonMaterials";
// Head bone -> face origin for this avatar (CensorBoxAim.faceOffsetMeters): the middle of the features, on the face's
// surface; the box is aimed along the line from this point to the camera. Null.fbx at 1.65 m, head-bone relative:
// brows +0.08 up, eyes +0.04..+0.06, nose tip +0.02 up / 0.12 forward, mouth -0.005, chin -0.035, cheeks ~0.09-0.10
// forward, fringe overhanging to 0.145 forward. The origin is the middle of the feature region (-0.02..+0.085 up,
// 0.06..0.135 forward): from the front the 12 cm board spans -0.0275..+0.0925, hiding eyes, brows, nose and mouth and
// leaving the chin and the top of the head showing (user decision 2026-12-04). The other CensorBoxAim values
// (distances, board size, feature region, hand anchor, finger tilt) are the component defaults, tuned on this avatar.
var FaceOffset = new Vector3(0f, 0.0325f, 0.0975f);
// Right-hand finger muscles for the hold (see step 3).
const float FingerCurl1 = 0.5f, FingerCurl2 = 0.5f, FingerCurl3 = 0.55f, FingerSpread = -0.6f;
const float Thumb1 = -1f, ThumbSpread = -1f, Thumb2 = -0.5f, Thumb3 = -0.5f;
var log = new System.Text.StringBuilder();

var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (active.path != ScenePath && active.isDirty) return "active scene is dirty: " + active.path;

// 1. Environment prefab: remove DealerArmchair.
var env = PrefabUtility.LoadPrefabContents(EnvPath);
var chair = FindDeep(env.transform, "DealerArmchair");
if (chair != null) { UnityEngine.Object.DestroyImmediate(chair.gameObject); PrefabUtility.SaveAsPrefabAsset(env, EnvPath); log.Append("removed DealerArmchair; "); }
PrefabUtility.UnloadPrefabContents(env);

// 3. Clip, mask, controller.
if (!AssetDatabase.IsValidFolder(AnimDir)) AssetDatabase.CreateFolder(NullDir, "Animations");
var clipPath = AnimDir + "/Null_RightArm_HoldBox.anim";
var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
if (clip == null) { clip = new AnimationClip(); clip.name = "Null_RightArm_HoldBox"; AssetDatabase.CreateAsset(clip, clipPath); }
clip.ClearCurves();
var muscles = new System.Collections.Generic.Dictionary<string, float>();
muscles["Right Shoulder Down-Up"] = 0.3f;     // shrug up a little
muscles["Right Shoulder Front-Back"] = 0.5f;
muscles["Right Arm Down-Up"] = 0.25f;         // upper arm forward-down, elbow below the hand
muscles["Right Arm Front-Back"] = 0.7f;
muscles["Right Arm Twist In-Out"] = 0f;
muscles["Right Forearm Stretch"] = -0.35f;    // elbow bent ~110 deg -> hand at face height
muscles["Right Forearm Twist In-Out"] = 0f;
muscles["Right Hand Down-Up"] = 0f;
muscles["Right Hand In-Out"] = 0f;
string[] fingers = { "Index", "Middle", "Ring", "Little" };
// The fingers lie on the front of the board, lightly curled so the pads press on it (rest T-pose is 0.67/0.81 =
// straight; negative values curl toward the palm, i.e. into the board). The thumb opposes them behind the board.
foreach (var f in fingers) {
  muscles["RightHand." + f + ".1 Stretched"] = FingerCurl1;
  muscles["RightHand." + f + ".2 Stretched"] = FingerCurl2;
  muscles["RightHand." + f + ".3 Stretched"] = FingerCurl3;
  muscles["RightHand." + f + ".Spread"] = FingerSpread;
}
muscles["RightHand.Thumb.1 Stretched"] = Thumb1;
muscles["RightHand.Thumb.Spread"] = ThumbSpread;
muscles["RightHand.Thumb.2 Stretched"] = Thumb2;
muscles["RightHand.Thumb.3 Stretched"] = Thumb3;
foreach (var kv in muscles) SetConst(clip, kv.Key, kv.Value);
var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
clipSettings.loopTime = true;
AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
EditorUtility.SetDirty(clip);

var maskPath = AnimDir + "/Null_RightArm.mask";
var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
if (mask == null) { mask = new AvatarMask(); mask.name = "Null_RightArm"; AssetDatabase.CreateAsset(mask, maskPath); }
for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
mask.transformCount = 0;
EditorUtility.SetDirty(mask);

var tposePath = AnimDir + "/Null_Base_TPose.anim";
var tpose = AssetDatabase.LoadAssetAtPath<AnimationClip>(tposePath);
if (tpose == null) { tpose = new AnimationClip(); tpose.name = "Null_Base_TPose"; AssetDatabase.CreateAsset(tpose, tposePath); }
tpose.ClearCurves();
{
  var tmp = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(AvatarPath));
  var hp = new HumanPoseHandler(tmp.GetComponent<Animator>().avatar, tmp.transform);
  var hpose = new HumanPose();
  hp.GetHumanPose(ref hpose);
  hp.Dispose();
  UnityEngine.Object.DestroyImmediate(tmp);
  SetConst(tpose, "RootT.x", hpose.bodyPosition.x); SetConst(tpose, "RootT.y", hpose.bodyPosition.y); SetConst(tpose, "RootT.z", hpose.bodyPosition.z);
  SetConst(tpose, "RootQ.x", hpose.bodyRotation.x); SetConst(tpose, "RootQ.y", hpose.bodyRotation.y);
  SetConst(tpose, "RootQ.z", hpose.bodyRotation.z); SetConst(tpose, "RootQ.w", hpose.bodyRotation.w);
  for (int i = 0; i < HumanTrait.MuscleCount; i++) SetConst(tpose, CurveName(HumanTrait.MuscleName[i]), hpose.muscles[i]);
  log.Append("tpose bodyPos=" + hpose.bodyPosition.ToString("F3") + "; ");
}
var tposeSettings = AnimationUtility.GetAnimationClipSettings(tpose);
tposeSettings.loopTime = true;
AnimationUtility.SetAnimationClipSettings(tpose, tposeSettings);
EditorUtility.SetDirty(tpose);

var ctrlPath = NullDir + "/Null.controller";
var ctrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(ctrlPath);
if (ctrl == null) {
  ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
  var baseSm = ctrl.layers[0].stateMachine;
  baseSm.defaultState = baseSm.AddState("TPose");   // Task 7 adds the Mixamo states here
  ctrl.AddLayer("RightArm");
  var layers = ctrl.layers;
  layers[1].defaultWeight = 1f;
  layers[1].blendingMode = UnityEditor.Animations.AnimatorLayerBlendingMode.Override;
  layers[1].avatarMask = mask;
  ctrl.layers = layers;
  var armSm = ctrl.layers[1].stateMachine;
  var hold = armSm.AddState("HoldBox");
  hold.motion = clip;
  armSm.defaultState = hold;
  log.Append("controller created; ");
}
var baseDefault = ctrl.layers[0].stateMachine.defaultState;
if (baseDefault.name == "TPose" || baseDefault.motion == null) {
  baseDefault.name = "TPose";
  baseDefault.motion = tpose;
} else {
  log.Append("base default state '" + baseDefault.name + "' kept; ");   // Task 7's Idle: never rename it back
}
EditorUtility.SetDirty(ctrl);
AssetDatabase.SaveAssets();

// 4. Scene.
var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
foreach (var r in scene.GetRootGameObjects()) if (r.name == "Dealer_Null") UnityEngine.Object.DestroyImmediate(r);
var envInScene = FindDeepInScene(scene, "DealerArmchair");
if (envInScene != null) return "DealerArmchair still in scene after prefab edit";

var dealer = new GameObject("Dealer_Null");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(dealer, scene);
dealer.transform.position = new Vector3(10.1f, -22.01f, 21.0f);   // casino local (0, 0, 0.75)
dealer.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
dealer.transform.localScale = Vector3.one * 28f;

var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AvatarPath), scene);
model.name = "Model";
model.transform.SetParent(dealer.transform, false);
model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity; model.transform.localScale = Vector3.one;
int slots = DieDiceDie.Characters.Editor.VrmToonConverter.ConvertAll(model, ToonDir);
log.Append("converted slots=" + slots + "; ");

var animator = model.GetComponent<Animator>();
animator.runtimeAnimatorController = ctrl;
animator.applyRootMotion = false;
animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

var rigGo = new GameObject("Rig");
rigGo.transform.SetParent(model.transform, false);
var rig = rigGo.AddComponent<UnityEngine.Animations.Rigging.Rig>();
var target = NewChild(rigGo.transform, "IKTarget");
var hint = NewChild(rigGo.transform, "IKHint");
var targetL = NewChild(rigGo.transform, "IKTarget_L");
var hintL = NewChild(rigGo.transform, "IKHint_L");
var right = AddIK(rigGo.transform, "RightArmIK", animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, target, hint);
right.weight = 1f;
var left = AddIK(rigGo.transform, "LeftArmIK", animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, targetL, hintL);
left.weight = 0f;   // reserved for later hand/dice staging
var lh = animator.GetBoneTransform(HumanBodyBones.LeftHand);
targetL.SetPositionAndRotation(lh.position, lh.rotation);
hintL.position = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm).position + dealer.transform.rotation * new Vector3(0f, 0f, -0.3f * 28f);
var builder = model.AddComponent<UnityEngine.Animations.Rigging.RigBuilder>();
builder.layers.Clear();
builder.layers.Add(new UnityEngine.Animations.Rigging.RigLayer(rig, true));

var box = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BoxPath), scene);
box.name = "CensorBox";
box.transform.SetParent(dealer.transform, false);
box.transform.localScale = Vector3.one;

var aim = dealer.AddComponent<DieDiceDie.Characters.CensorBoxAim>();
aim.animator = animator; aim.box = box.transform; aim.ikTarget = target; aim.ikHint = hint;
aim.faceOffsetMeters = FaceOffset;

// Edit-time pose (LateUpdate does this every frame in play mode): box toward the Presentation Camera.
var head = animator.GetBoneTransform(HumanBodyBones.Head);
Camera pres = null;
foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (c.name == "Presentation Camera") pres = c;
aim.Calibrate();
aim.AimFor(pres);
var grip = box.transform.Find("Grip");
target.SetPositionAndRotation(grip.position, grip.rotation * aim.GripToHand);
hint.position = grip.position + dealer.transform.rotation * (aim.hintOffsetMeters * 28f);

string headInfo = "head=" + head.position.ToString("F2") + " pres=" + (pres != null);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
AssetDatabase.SaveAssets();

// Bone transform overrides on the Model instance: after VrmToonConverter.ConvertAll (assigning sharedMaterials on the
// SkinnedMeshRenderers) the saved instance carries value-identical m_LocalPosition/m_LocalRotation overrides on ~15
// bones (they only show up once the scene is saved and reloaded). Revert them so the scene holds exactly the prefab's
// rest pose. CensorBoxAim calibrates from Avatar.humanDescription anyway, so this is hygiene, not a dependency.
// (Do not use PrefabUtility.SetPropertyModifications for this: it dropped the m_Controller/material overrides.)
scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
var savedModel = GameObject.Find("Dealer_Null").transform.Find("Model").gameObject;
int reverted = 0;
foreach (var ov in PrefabUtility.GetObjectOverrides(savedModel, false)) {
  var ot = ov.instanceObject as Transform;
  if (ot == null || ot == savedModel.transform) continue;   // keep the instance root's placement
  ov.Revert(InteractionMode.AutomatedAction); reverted++;
}
log.Append("reverted bone overrides=" + reverted + "; ");
if (reverted > 0) {
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
}
return log.ToString() + "scene saved; " + headInfo;
}

static Transform FindDeep(Transform t, string name) {
  if (t.name == name) return t;
  foreach (Transform c in t) { var f = FindDeep(c, name); if (f != null) return f; }
  return null;
}

static Transform FindDeepInScene(UnityEngine.SceneManagement.Scene s, string name) {
  foreach (var r in s.GetRootGameObjects()) { var f = FindDeep(r.transform, name); if (f != null) return f; }
  return null;
}

static void SetConst(AnimationClip c, string property, float v) {
  AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve("", typeof(Animator), property),
    new AnimationCurve(new Keyframe(0f, v), new Keyframe(1f, v)));
}

// HumanTrait muscle name -> clip curve name ("Left Index 1 Stretched" -> "LeftHand.Index.1 Stretched").
static string CurveName(string muscle) {
  string[] fingers = { "Thumb", "Index", "Middle", "Ring", "Little" };
  foreach (var side in new[] { "Left", "Right" })
    foreach (var f in fingers) {
      string pre = side + " " + f + " ";
      if (muscle.StartsWith(pre)) {
        string rest = muscle.Substring(pre.Length);           // "1 Stretched" or "Spread"
        return side + "Hand." + f + "." + rest;
      }
    }
  return muscle;
}

static Transform NewChild(Transform parent, string name) {
  var go = new GameObject(name);
  go.transform.SetParent(parent, false);
  return go.transform;
}

static UnityEngine.Animations.Rigging.TwoBoneIKConstraint AddIK(Transform parent, string name, Animator a,
    HumanBodyBones root, HumanBodyBones mid, HumanBodyBones tip, Transform target, Transform hint) {
  var go = new GameObject(name);
  go.transform.SetParent(parent, false);
  var ik = go.AddComponent<UnityEngine.Animations.Rigging.TwoBoneIKConstraint>();
  var d = ik.data;
  d.root = a.GetBoneTransform(root); d.mid = a.GetBoneTransform(mid); d.tip = a.GetBoneTransform(tip);
  d.target = target; d.hint = hint;
  d.targetPositionWeight = 1f; d.targetRotationWeight = 1f; d.hintWeight = 1f;
  d.maintainTargetPositionOffset = false; d.maintainTargetRotationOffset = false;
  ik.data = d;
  return ik;
