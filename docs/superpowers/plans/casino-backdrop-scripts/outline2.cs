int n = 0;
foreach (var g in AssetDatabase.FindAssets("t:Material", new string[]{"Assets/Art/Casino/Materials", "Assets/Art/Dice/Materials"})) {
  var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
  if (m.shader.name != "DieDiceDie/Toon") continue;
  if (m.GetFloat("_OutlineWidth") > 0f) { m.SetFloat("_OutlineWidth", 2.0f); EditorUtility.SetDirty(m); n++; }
}
AssetDatabase.SaveAssets();
// close-up camera for the thesis shot of the rounded table props
var cam = GameObject.Find("Presentation Camera").GetComponent<Camera>();
return "outlined=" + n + " cam=" + cam.transform.position + " rot=" + cam.transform.eulerAngles;
