// Sets up Assets/Art/Characters/Null/Model/Null.fbx (Tripo rig, Unity spec) as a Humanoid model 1.65 m tall.
// Run via the MCP for Unity `execute_code` tool (action execute, compiler codedom) — the body is a method body.
// Re-runnable: every pass sets the same importer values; the scale is measured from a scale-1 import each time.
// Does not touch any scene.
//  1. Import at globalScale 1 as Generic and measure the vertex height of an instance (baked skinned mesh:
//     SkinnedMeshRenderer.bounds is a padded bone-space box, ~8% too tall on this model).
//  2. globalScale = 1.65 / height, so the Model object can stay at scale 1 (CensorBoxAim reads lossyScale).
//  3. Humanoid (avatar created from this model), no animation import, textures extracted to Model/Textures.
//  4. Log the Humanoid mapping: missing required bones, finger bones found (of 30), height, facing.
const string ModelPath = "Assets/Art/Characters/Null/Model/Null.fbx";
const string TexDir = "Assets/Art/Characters/Null/Model/Textures";
const float TargetHeight = 1.65f;
var log = new System.Text.StringBuilder();

var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
if (importer == null) return "no ModelImporter at " + ModelPath;

// 1. measure at scale 1
importer.globalScale = 1f;
importer.animationType = ModelImporterAnimationType.Generic;
importer.importAnimation = false;
importer.SaveAndReimport();
float rawHeight = MeasureHeight(ModelPath);
if (rawHeight <= 0f) return "could not measure the model (no meshes)";
log.AppendLine("raw height at globalScale 1: " + rawHeight.ToString("F4"));

// 2 + 3. final settings
importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
importer.globalScale = TargetHeight / rawHeight;
importer.animationType = ModelImporterAnimationType.Human;
importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
importer.importAnimation = false;
importer.importBlendShapes = false;
importer.importCameras = false;
importer.importLights = false;
importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
if (!AssetDatabase.IsValidFolder(TexDir)) AssetDatabase.CreateFolder("Assets/Art/Characters/Null/Model", "Textures");
bool extracted = importer.ExtractTextures(TexDir);
importer.SaveAndReimport();
AssetDatabase.Refresh();
log.AppendLine("globalScale " + importer.globalScale.ToString("F5") + ", textures extracted: " + extracted);

// 4. report
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
var instance = (GameObject)UnityEngine.Object.Instantiate(prefab);
instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
try
{
    var animator = instance.GetComponent<Animator>();
    var avatar = animator != null ? animator.avatar : null;
    log.AppendLine("avatar: " + (avatar == null ? "none" : "valid=" + avatar.isValid + " human=" + avatar.isHuman));
    var b = VertexBounds(instance);
    log.AppendLine("vertex bounds min " + b.min.ToString("F3") + " size " + b.size.ToString("F3"));
    long tris = 0;
    foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
        if (smr.sharedMesh != null) tris += smr.sharedMesh.triangles.Length / 3;
    foreach (var mf in instance.GetComponentsInChildren<MeshFilter>())
        if (mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
    log.AppendLine("triangles " + tris);
    if (avatar != null && avatar.isHuman)
    {
        var missing = new System.Collections.Generic.List<string>();
        int fingers = 0;
        for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
        {
            var bone = (HumanBodyBones)i;
            bool mapped = animator.GetBoneTransform(bone) != null;
            bool isFinger = i >= (int)HumanBodyBones.LeftThumbProximal && i <= (int)HumanBodyBones.RightLittleDistal;
            if (isFinger && mapped) fingers++;
            if (!mapped && HumanTrait.RequiredBone(i)) missing.Add(bone.ToString());
        }
        log.AppendLine("finger bones mapped: " + fingers + " / 30; missing required bones: " + (missing.Count == 0 ? "none" : string.Join(", ", missing.ToArray())));
        var rh = animator.GetBoneTransform(HumanBodyBones.RightHand);
        var lh = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        if (rh != null && lh != null) log.AppendLine("right hand x " + rh.position.x.ToString("F3") + ", left hand x " + lh.position.x.ToString("F3") + " (right > left means facing +Z)");
    }
    var bones = new System.Text.StringBuilder();
    foreach (var t in instance.GetComponentsInChildren<Transform>()) bones.Append(t.name).Append(' ');
    log.AppendLine("transforms: " + bones);
}
finally { UnityEngine.Object.DestroyImmediate(instance); }
return log.ToString();
}

static float MeasureHeight(string path)
{
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    if (prefab == null) return 0f;
    var go = (GameObject)UnityEngine.Object.Instantiate(prefab);
    try
    {
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        return VertexBounds(go).size.y;
    }
    finally { UnityEngine.Object.DestroyImmediate(go); }
}

// World-space bounds of the actual vertices (skinned meshes baked in their current pose).
static Bounds VertexBounds(GameObject go)
{
    bool any = false;
    var min = Vector3.zero; var max = Vector3.zero;
    foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
    {
        if (smr.sharedMesh == null) continue;
        var baked = new Mesh();
        smr.BakeMesh(baked, true);
        Grow(baked.vertices, smr.transform.localToWorldMatrix, ref any, ref min, ref max);
        UnityEngine.Object.DestroyImmediate(baked);
    }
    foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        if (mf.sharedMesh != null) Grow(mf.sharedMesh.vertices, mf.transform.localToWorldMatrix, ref any, ref min, ref max);
    var b = new Bounds();
    if (any) b.SetMinMax(min, max);
    return b;
}

static void Grow(Vector3[] vertices, Matrix4x4 localToWorld, ref bool any, ref Vector3 min, ref Vector3 max)
{
    foreach (var v in vertices)
    {
        var w = localToWorld.MultiplyPoint3x4(v);
        if (!any) { min = w; max = w; any = true; }
        else { min = Vector3.Min(min, w); max = Vector3.Max(max, w); }
    }
