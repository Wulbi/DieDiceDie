// execute_code body (MCP for Unity). Creates/updates PlayArea/PostFX_Local: a box-shaped local Volume that turns
// Bloom off inside the play area only. The global Casino_PostFX (shared with the casino background) is untouched.
// Why: bloom (threshold 0.9) + postExposure +1 made the white dice and gold tray rails bleed light (2026-12-04).
var area = GameObject.Find("PlayArea");
if (area == null) return "no PlayArea";
const string path = "Assets/Art/Casino/PlayArea_PostFX.asset";
var profile = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(path);
if (profile == null) {
    profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
    UnityEditor.AssetDatabase.CreateAsset(profile, path);
}
UnityEngine.Rendering.Universal.Bloom bloom;
if (!profile.TryGet(out bloom)) {
    bloom = profile.Add<UnityEngine.Rendering.Universal.Bloom>(false);
    UnityEditor.AssetDatabase.AddObjectToAsset(bloom, profile);
}
bloom.active = true;
bloom.intensity.overrideState = true; bloom.intensity.value = 0f;
UnityEditor.EditorUtility.SetDirty(bloom); UnityEditor.EditorUtility.SetDirty(profile);
UnityEditor.AssetDatabase.SaveAssets();

var t = area.transform.Find("PostFX_Local");
GameObject go = t != null ? t.gameObject : new GameObject("PostFX_Local");
go.transform.SetParent(area.transform, false);
go.transform.localPosition = new Vector3(0f, 10f, 0f);
var box = go.GetComponent<BoxCollider>(); if (box == null) box = go.AddComponent<BoxCollider>(); // no ?? on Unity objects
box.isTrigger = true; box.size = new Vector3(60f, 40f, 60f);
var vol = go.GetComponent<UnityEngine.Rendering.Volume>(); if (vol == null) vol = go.AddComponent<UnityEngine.Rendering.Volume>();
vol.isGlobal = false; vol.blendDistance = 0f; vol.weight = 1f; vol.priority = 10f; vol.sharedProfile = profile;

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "local volume set: bloom intensity 0 inside PlayArea";
