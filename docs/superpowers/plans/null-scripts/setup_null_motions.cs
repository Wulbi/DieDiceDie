// Imports Assets/Art/Characters/Null/Animations/Null_Motions.fbx (Tripo motion presets baked onto the Null rig) as
// Humanoid clips and wires them into Null.controller.
// Run via the MCP for Unity `execute_code` tool (action execute, compiler codedom) — the body is a method body.
// Re-runnable: every pass sets the same importer values and rebuilds the same states and transitions.
// Does not touch any scene.
//  1. Importer: Humanoid, avatar copied from Null.fbx, same globalScale, no materials. Only the clips are used.
//  2. The FBX takes, in file order (= the order the retargets were passed to the export), become
//     Null_Idle, Null_Bow, Null_Talking_A, Null_Talking_B, Null_Thinking. Idle and Talking loop.
//     Root rotation and height are baked into the pose. Horizontal root motion is NOT baked: the dealer's Animator
//     has applyRootMotion off, so it is dropped and she stays behind the table. Baked, the presets carried her
//     hips up to 0.27 m sideways (idle) and 0.27 m toward the table (complain_01); unbaked, idle stays within 0.03 m.
//     If the FBX does not hold exactly 5 takes the script stops and reports what it found.
//  3. Null.controller base layer: default state Idle; triggers Talk / Bow / Think, int TalkVariant (0 = A, 1 = B);
//     Idle -> Talking_A | Talking_B | Bow | Thinking, each back to Idle at its end (0.25 s blend).
//     The old TPose state stays (unused). Layer 1 (RightArm / HoldBox) is not touched.
const string ModelPath = "Assets/Art/Characters/Null/Model/Null.fbx";
const string MotionsPath = "Assets/Art/Characters/Null/Animations/Null_Motions.fbx";
const string CtrlPath = "Assets/Art/Characters/Null/Null.controller";
const float Blend = 0.25f;
var clipNames = new[] { "Null_Idle", "Null_Bow", "Null_Talking_A", "Null_Talking_B", "Null_Thinking" };
var stateNames = new[] { "Idle", "Bow", "Talking_A", "Talking_B", "Thinking" };
var loops = new[] { true, false, true, true, false };
var log = new System.Text.StringBuilder();

// 1. importer
var modelImporter = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
if (modelImporter == null || modelPrefab == null) return "missing " + ModelPath;
var avatar = modelPrefab.GetComponent<Animator>().avatar;
var importer = AssetImporter.GetAtPath(MotionsPath) as ModelImporter;
if (importer == null) return "no ModelImporter at " + MotionsPath;
importer.globalScale = modelImporter.globalScale;
importer.animationType = ModelImporterAnimationType.Human;
importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
importer.sourceAvatar = avatar;
importer.importAnimation = true;
importer.importBlendShapes = false;
importer.importCameras = false;
importer.importLights = false;
importer.materialImportMode = ModelImporterMaterialImportMode.None;
importer.clipAnimations = new ModelImporterClipAnimation[0];   // back to the takes as the file defines them
importer.SaveAndReimport();

// 2. clips
importer = AssetImporter.GetAtPath(MotionsPath) as ModelImporter;
var takes = importer.defaultClipAnimations;
var found = new System.Text.StringBuilder();
foreach (var t in takes) found.Append(t.takeName + " [" + t.firstFrame.ToString("F0") + ".." + t.lastFrame.ToString("F0") + "] ");
if (takes.Length != clipNames.Length) return "expected " + clipNames.Length + " takes, found " + takes.Length + ": " + found;
for (int i = 0; i < takes.Length; i++)
{
    log.AppendLine(clipNames[i] + " <- take '" + takes[i].takeName + "' frames " + takes[i].firstFrame.ToString("F0") + ".." + takes[i].lastFrame.ToString("F0"));
    takes[i].name = clipNames[i];
    takes[i].loopTime = loops[i];
    takes[i].lockRootRotation = true;
    takes[i].lockRootHeightY = true;
    takes[i].lockRootPositionXZ = false;   // see 2. above
    takes[i].keepOriginalOrientation = true;
    takes[i].keepOriginalPositionY = true;
    takes[i].keepOriginalPositionXZ = true;
}
importer.clipAnimations = takes;
importer.SaveAndReimport();
AssetDatabase.Refresh();

var clips = new System.Collections.Generic.Dictionary<string, AnimationClip>();
foreach (var o in AssetDatabase.LoadAllAssetsAtPath(MotionsPath))
{
    var c = o as AnimationClip;
    if (c != null && !c.name.StartsWith("__preview__")) clips[c.name] = c;
}
foreach (var n in clipNames)
{
    if (!clips.ContainsKey(n)) return "clip not imported: " + n + "\n" + log;
    log.AppendLine(n + " length " + clips[n].length.ToString("F2") + " s, human " + clips[n].isHumanMotion + ", loop " + clips[n].isLooping);
}

// 3. controller
var ctrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(CtrlPath);
if (ctrl == null) return "no controller at " + CtrlPath + " (run assemble_dealer.cs first)\n" + log;
EnsureParam(ctrl, "Talk", AnimatorControllerParameterType.Trigger);
EnsureParam(ctrl, "Bow", AnimatorControllerParameterType.Trigger);
EnsureParam(ctrl, "Think", AnimatorControllerParameterType.Trigger);
EnsureParam(ctrl, "TalkVariant", AnimatorControllerParameterType.Int);

var sm = ctrl.layers[0].stateMachine;
var states = new UnityEditor.Animations.AnimatorState[stateNames.Length];
for (int i = 0; i < stateNames.Length; i++)
{
    UnityEditor.Animations.AnimatorState s = null;
    foreach (var cs in sm.states) if (cs.state.name == stateNames[i]) s = cs.state;
    if (s == null) s = sm.AddState(stateNames[i]);
    s.motion = clips[clipNames[i]];
    foreach (var old in s.transitions) s.RemoveTransition(old);
    states[i] = s;
}
var idle = states[0];
sm.defaultState = idle;
for (int i = 1; i < states.Length; i++)
{
    var go = idle.AddTransition(states[i]);
    go.hasExitTime = false;
    go.hasFixedDuration = true;
    go.duration = Blend;
    if (stateNames[i] == "Bow") go.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Bow");
    else if (stateNames[i] == "Thinking") go.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Think");
    else
    {
        go.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Talk");
        go.AddCondition(UnityEditor.Animations.AnimatorConditionMode.Equals, stateNames[i] == "Talking_A" ? 0f : 1f, "TalkVariant");
    }
    var back = states[i].AddTransition(idle);
    back.hasExitTime = true;
    back.hasFixedDuration = true;
    back.duration = Blend;
    back.exitTime = Mathf.Max(0f, 1f - Blend / Mathf.Max(clips[clipNames[i]].length, Blend));
}
EditorUtility.SetDirty(ctrl);
AssetDatabase.SaveAssets();

var stateList = new System.Text.StringBuilder();
foreach (var cs in ctrl.layers[0].stateMachine.states) stateList.Append(cs.state.name + (cs.state == sm.defaultState ? "*" : "") + " ");
log.AppendLine("base layer states: " + stateList + "| layer 1: " + ctrl.layers[1].name + " default " + ctrl.layers[1].stateMachine.defaultState.name);
return log.ToString();
}

static void EnsureParam(UnityEditor.Animations.AnimatorController ctrl, string name, AnimatorControllerParameterType type)
{
    foreach (var p in ctrl.parameters)
        if (p.name == name)
        {
            if (p.type == type) return;
            ctrl.RemoveParameter(p);
            break;
        }
    ctrl.AddParameter(name, type);
