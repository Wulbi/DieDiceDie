// Task 4: temporary tone comparison of the three shop props next to casino props, plus an outline-break check.
// Opens DiceWorkshop additively, builds temp root __ShopCompare (x0,z30), renders 05/05b/06 PNGs, destroys everything,
// closes DiceWorkshop (never saved) and returns Game.unity as the active scene. Material assets are never modified:
// the outline check uses in-memory copies assigned only to the temporary instances.
if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "DiceWorkshop") return "ERROR: active scene is DiceWorkshop; make Game.unity active first (CloseScene on the active scene is not allowed)";
var sb = new System.Text.StringBuilder();
string outDir = "docs/thesis-screenshots/shops/";
var game = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
var ws = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/DiceWorkshop.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(ws);
GameObject root = null, camGo = null; Light lt = null;
var copies = new System.Collections.Generic.List<Material>();
try {
  root = new GameObject("__ShopCompare"); root.transform.position = new Vector3(0, 0, 30);
  Func<string, string> P = n => n.StartsWith("Shop") ? "Assets/Art/Shops/Prefabs/" + n + ".prefab" : "Assets/Art/Casino/Prefabs/Props/" + n + ".prefab";
  Func<string, Vector3, float, GameObject> Put = (n, lp, yaw) => {
    var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(P(n)), root.transform);
    g.transform.localPosition = lp; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); return g; };
  Put("Casino_YachtTable", Vector3.zero, 0);
  var gacha = Put("Shop_DiceGacha", new Vector3(-0.55f, 0.78f, 0.12f), 0);
  var sharp = Put("Shop_PencilSharpener", new Vector3(-0.2f, 0.78f, 0.12f), 0);
  var prn = Put("Shop_StickerPrinter", new Vector3(0.2f, 0.78f, 0.05f), 0);
  Put("Casino_ScorePad", new Vector3(-0.3f, 0.78f, -0.3f), 0);
  Put("Casino_DiceCup", new Vector3(0.45f, 0.78f, -0.15f), 0);
  sb.AppendLine("existing lights in scene: " + UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length);
  var lgo = new GameObject("__tmpLight"); lgo.transform.SetParent(root.transform);
  lgo.transform.rotation = Quaternion.Euler(50, -30, 0); lt = lgo.AddComponent<Light>(); lt.type = LightType.Directional; lt.intensity = 1f;
  camGo = new GameObject("__tmpCam"); camGo.transform.SetParent(root.transform);
  var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.35f, 0.38f, 0.42f);
  cam.nearClipPlane = 0.02f; cam.farClipPlane = 20f; cam.enabled = false;
  Action<string, Vector3, Vector3, float> Shot = (name, lpos, ltarget, fov) => {
    camGo.transform.position = root.transform.TransformPoint(lpos);
    camGo.transform.LookAt(root.transform.TransformPoint(ltarget)); cam.fieldOfView = fov;
    var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4; cam.targetTexture = rt; cam.Render();
    var prev = RenderTexture.active; RenderTexture.active = rt;
    var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
    RenderTexture.active = prev; cam.targetTexture = null;
    System.IO.File.WriteAllBytes(outDir + name, tex.EncodeToPNG());
    UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
    sb.AppendLine("saved " + name); };
  Shot("05_shops_on_table.png", new Vector3(0.9f, 1.15f, 1.15f), new Vector3(-0.05f, 0.86f, 0.0f), 32f);
  Shot("05b_gacha_dome_closeup.png", new Vector3(-0.1f, 1.0f, 0.55f), new Vector3(-0.55f, 1.0f, 0.12f), 28f);
  // Outline check: in-memory copies on the temporary shop instances only.
  foreach (var shop in new[] { gacha, sharp, prn }) {
    foreach (var r in shop.GetComponentsInChildren<MeshRenderer>(true)) {
      var mats = r.sharedMaterials; bool ch = false;
      for (int i = 0; i < mats.Length; i++) {
        if (mats[i] == null || !mats[i].HasProperty("_OutlineWidth")) continue;
        var c = new Material(mats[i]); c.name = mats[i].name + "(tmp)";
        c.SetFloat("_OutlineWidth", 8f); c.SetColor("_OutlineColor", new Color(0f, 1f, 0f, 1f));
        copies.Add(c); mats[i] = c; ch = true; }
      if (ch) r.sharedMaterials = mats; } }
  sb.AppendLine("outline copies: " + copies.Count);
  Shot("06_outline_check.png", new Vector3(0.45f, 1.0f, 0.95f), new Vector3(-0.15f, 0.85f, 0.1f), 30f);
} finally {
  if (root != null) UnityEngine.Object.DestroyImmediate(root);
  foreach (var c in copies) if (c != null) UnityEngine.Object.DestroyImmediate(c);
  ws.name.ToString();
  bool wsDirty = ws.isDirty;
  sb.AppendLine("DiceWorkshop dirty before close: " + wsDirty);
  UnityEngine.SceneManagement.SceneManager.SetActiveScene(game);
  UnityEditor.SceneManagement.EditorSceneManager.CloseScene(ws, true);
}
var a = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
sb.AppendLine("active=" + a.path + " dirty=" + a.isDirty + " sceneCount=" + UnityEngine.SceneManagement.SceneManager.sceneCount);
sb.AppendLine("leftover __ShopCompare: " + (GameObject.Find("__ShopCompare") != null));
return sb.ToString();
// (closing brace of the wrapper method is supplied by the execute_code wrapper)
